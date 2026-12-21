using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

namespace Cinet.Actualizador
{
    /// <summary>
    /// Busca, descarga, verifica y aplica una versión nueva de una app distribuida como un único .exe.
    /// Windows no permite sobrescribir un .exe en uso, pero sí renombrarlo.
    /// </summary>
    public sealed class ServicioActualizacion
    {
        private static readonly HttpClient Http = CrearHttp();
        private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
        private static readonly TimeSpan TimeoutManifiesto = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan TimeoutSinDatos = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan EsperaArranqueMax = TimeSpan.FromSeconds(30);
        private const int IntentosLimpieza = 30;
        private static readonly TimeSpan EsperaLimpieza = TimeSpan.FromSeconds(1);

        private readonly OpcionesActualizador _op;
        private readonly string _exe;
        private readonly string _nuevo;
        private readonly string _anterior;

        public ServicioActualizacion(OpcionesActualizador opciones)
        {
            _op = opciones;
            _exe = Environment.ProcessPath ?? throw new InvalidOperationException("No se pudo determinar la ruta del ejecutable.");
            string baseSinExtension = Path.Combine(Path.GetDirectoryName(_exe)!, Path.GetFileNameWithoutExtension(_exe));
            _nuevo = baseSinExtension + "_new.exe";
            _anterior = baseSinExtension + "_old.exe";
        }

        /// <summary>False al ejecutar desde Visual Studio: ahí no hay un .exe único para reemplazar.</summary>
#pragma warning disable IL3000
        public static bool EsEjecutableUnico => string.IsNullOrEmpty(typeof(ServicioActualizacion).Assembly.Location);
#pragma warning restore IL3000

        /// <summary>Devuelve el manifiesto si hay una versión más nueva. Nunca lanza: sin red se sigue normalmente.</summary>
        public async Task<Manifiesto?> BuscarAsync()
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeoutManifiesto);
                string json = await Http.GetStringAsync(ValidarUrl(new Uri(_op.UrlManifiesto)), cts.Token);
                Manifiesto m = JsonSerializer.Deserialize<Manifiesto>(json, Json) ?? throw new FormatException("version.json vacío.");

                if (Normalizar(Version.Parse(m.Version)) <= Normalizar(_op.VersionActual))
                    return null;
                if (m.Sha256.Length != 64 || !m.Sha256.All(Uri.IsHexDigit))
                    throw new FormatException("version.json no tiene un SHA-256 válido.");
                UrlDescarga(m);
                return m;
            }
            catch (OperationCanceledException)
            {
                _op.Log($"[UPDATE] No se pudo verificar si hay actualizaciones: el servidor no respondió en {TimeoutManifiesto.TotalSeconds:0} s.");
                return null;
            }
            catch (Exception ex)
            {
                _op.Log($"[UPDATE] No se pudo verificar si hay actualizaciones: {ex.Message}");
                return null;
            }
        }

        /// <summary>Descarga a *_new.exe y verifica el hash. Si algo falla no queda nada a medio bajar.</summary>
        public async Task DescargarAsync(Manifiesto m, IProgress<int> progreso, CancellationToken ct)
        {
            ExigirInstanciaUnica();
            try
            {
                string hash;
                await using (var destino = new FileStream(_nuevo, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 17, useAsync: true))
                using (var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                using (var sinDatos = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    sinDatos.CancelAfter(TimeoutSinDatos);
                    using var respuesta = await Http.GetAsync(UrlDescarga(m), HttpCompletionOption.ResponseHeadersRead, sinDatos.Token);
                    respuesta.EnsureSuccessStatusCode();
                    long? total = respuesta.Content.Headers.ContentLength;
                    await using var origen = await respuesta.Content.ReadAsStreamAsync(sinDatos.Token);

                    var buffer = new byte[1 << 17];
                    long bajados = 0;
                    int leidos, ultimo = -1;
                    while ((leidos = await origen.ReadAsync(buffer, sinDatos.Token)) > 0)
                    {
                        sinDatos.CancelAfter(TimeoutSinDatos);
                        sha.AppendData(buffer, 0, leidos);
                        await destino.WriteAsync(buffer.AsMemory(0, leidos), sinDatos.Token);
                        bajados += leidos;
                        int porcentaje = total > 0 ? (int)Math.Min(100, bajados * 100 / total.Value) : 0;
                        if (porcentaje != ultimo) progreso.Report(ultimo = porcentaje);
                    }
                    hash = Convert.ToHexString(sha.GetHashAndReset());
                }

                if (!hash.Equals(m.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new ActualizacionException("La descarga está incompleta o dañada. No se modificó nada.");
            }
            catch (Exception ex)
            {
                BorrarSiExiste(_nuevo);
                if (ct.IsCancellationRequested) throw new OperationCanceledException(ct);
                _op.Log($"[UPDATE] Falló la descarga: {ex.Message}");
                // Los mensajes de HttpClient vienen en inglés y son técnicos: el detalle queda en el log.
                throw ex switch
                {
                    ActualizacionException => ex,
                    OperationCanceledException => new ActualizacionException("La descarga se detuvo por falta de respuesta. Revise la conexión.", ex),
                    UnauthorizedAccessException => new ActualizacionException("No hay permisos para escribir en la carpeta de la aplicación.", ex),
                    HttpRequestException { StatusCode: { } codigo } => new ActualizacionException(
                        $"El servidor de actualizaciones respondió con un error ({(int)codigo}). Intente más tarde.", ex),
                    HttpRequestException or HttpIOException => new ActualizacionException(
                        "Se perdió la conexión durante la descarga. Revise la conexión y vuelva a intentar.", ex),
                    _ => new ActualizacionException("No se pudo descargar la actualización: " + ex.Message, ex)
                };
            }
        }

        /// <summary>
        /// Reemplaza el .exe e inicia la versión nueva. Si vuelve, esta versión debe cerrarse enseguida:
        /// un .exe único lee sus partes desde su propia ruta, que ahora es la de la versión nueva.
        /// Si la nueva no arranca, restaura la actual y lanza ActualizacionException.
        /// Puede tardar (Windows revisa el .exe nuevo antes de abrirlo): no llamarla desde el hilo de la interfaz.
        /// </summary>
        public void Aplicar()
        {
            bool apartado = false;
            Process? proceso = null;
            try
            {
                ExigirInstanciaUnica(); // pudo abrirse otra durante la descarga
                BorrarSiExiste(_anterior, obligatorio: true);
                File.Move(_exe, _anterior);
                apartado = true;
                File.Move(_nuevo, _exe);

                var reloj = Stopwatch.StartNew();
                proceso = Process.Start(new ProcessStartInfo(_exe, _op.ArgumentoReinicio)
                {
                    WorkingDirectory = Path.GetDirectoryName(_exe)!,
                    UseShellExecute = false
                });
                if (proceso != null) EsperarArranque(proceso);
                _op.Log($"[UPDATE] Se abrió la versión nueva en {reloj.Elapsed.TotalSeconds:N1} s.");
            }
            catch (Exception ex)
            {
                if (apartado) Restaurar();
                BorrarSiExiste(_nuevo);
                _op.Log($"[UPDATE] No se aplicó la actualización: {ex}");
                throw new ActualizacionException("No se pudo aplicar la actualización. Se sigue usando la versión actual.\n\n" + ex.Message, ex);
            }
            finally
            {
                proceso?.Dispose();
            }
        }

        /// <summary>
        /// Borra el .exe que apartó la última actualización y los ArchivosObsoletos. Llamarla en cada inicio; nunca lanza.
        /// Reintenta un rato: después de iniciar la versión nueva, la anterior sigue abierta unos segundos
        /// (espera a ver si la nueva arranca bien) y mientras corre su .exe no se puede borrar.
        /// </summary>
        public async Task LimpiarAsync()
        {
            if (!EsEjecutableUnico) return;
            try
            {
                string carpeta = Path.GetDirectoryName(_exe)!;
                List<string> pendientes = _op.ArchivosObsoletos
                    .Select(archivo => Path.Combine(carpeta, archivo))
                    .Append(_anterior)
                    .Where(File.Exists)
                    .ToList();

                for (int intento = 1; pendientes.Count > 0; intento++)
                {
                    if (intento > 1) await Task.Delay(EsperaLimpieza).ConfigureAwait(false);
                    bool ultimo = intento == IntentosLimpieza;
                    pendientes.RemoveAll(ruta => Borrar(ruta, ultimo));
                }
            }
            catch (Exception ex)
            {
                _op.Log($"[UPDATE] No se pudieron borrar los archivos de la versión anterior: {ex.Message}");
            }

            // Devuelve true si ya no hay que reintentar.
            bool Borrar(string ruta, bool ultimo)
            {
                try
                {
                    File.Delete(ruta);
                    _op.Log($"[UPDATE] Se borró {Path.GetFileName(ruta)}, que quedó de una versión anterior.");
                    return true;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    if (ultimo) _op.Log($"[UPDATE] No se pudo borrar {ruta}: {ex.Message}");
                    return ultimo;
                }
            }
        }

        /// <summary>
        /// Vuelve cuando la versión nueva ya muestra una ventana. Si antes termina con error, lanza para volver
        /// a la anterior. Si no hace ninguna de las dos cosas en EsperaArranqueMax, se la da por iniciada.
        /// </summary>
        private static void EsperarArranque(Process proceso)
        {
            var reloj = Stopwatch.StartNew();
            while (reloj.Elapsed < EsperaArranqueMax)
            {
                if (proceso.WaitForExit(250))
                {
                    if (proceso.ExitCode != 0)
                        throw new InvalidOperationException($"La versión nueva terminó con el código {proceso.ExitCode}.");
                    return;
                }
                proceso.Refresh();
                if (proceso.MainWindowHandle != IntPtr.Zero) return;
            }
        }

        private void Restaurar()
        {
            // El .exe que acaba de cerrarse puede quedar tomado un instante (antivirus).
            for (int intento = 1; ; intento++)
            {
                try
                {
                    File.Move(_anterior, _exe, overwrite: true);
                    return;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    if (intento == 10)
                        throw new ActualizacionException(
                            $"No se pudo restaurar la versión anterior. Renombre a mano:\n{_anterior}\ncomo\n{_exe}", ex);
                    Thread.Sleep(500);
                }
            }
        }

        private void ExigirInstanciaUnica()
        {
            if (HayOtraInstancia())
                throw new ActualizacionException($"Hay otra ventana de {_op.NombreApp} abierta. Ciérrela y vuelva a intentar.");
        }

        private bool HayOtraInstancia()
        {
            foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(_exe)))
            {
                using (p)
                {
                    if (p.Id == Environment.ProcessId) continue;
                    try
                    {
                        if (string.Equals(p.MainModule?.FileName, _exe, StringComparison.OrdinalIgnoreCase)) return true;
                    }
                    catch (InvalidOperationException) { /* ya se cerró */ }
                    catch (System.ComponentModel.Win32Exception) { return true; /* de otro usuario: no se puede saber */ }
                }
            }
            return false;
        }

        private Uri UrlDescarga(Manifiesto m) => ValidarUrl(new Uri(new Uri(_op.UrlManifiesto), m.Url));

        private static Uri ValidarUrl(Uri url) =>
            url.Scheme == Uri.UriSchemeHttps || (url.Scheme == Uri.UriSchemeHttp && url.IsLoopback)
                ? url
                : throw new FormatException("La URL de actualización debe ser https.");

        // "1.27.0" y 1.27.0.0 son la misma versión, pero Version las compara distinto.
        private static Version Normalizar(Version v) =>
            new(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));

        private static void BorrarSiExiste(string ruta, bool obligatorio = false)
        {
            try { File.Delete(ruta); }
            catch (Exception ex) when (!obligatorio && (ex is IOException or UnauthorizedAccessException)) { }
        }

        private static HttpClient CrearHttp()
        {
            var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Cinet.Actualizador/1.0");
            http.DefaultRequestHeaders.CacheControl = new() { NoCache = true };
            return http;
        }
    }
}
