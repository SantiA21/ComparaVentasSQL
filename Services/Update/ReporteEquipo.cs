using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Cinet.Actualizador;
using CinetCore.Data;
using CinetCore.Infrastructure;

/// <summary>
/// Avisa al panel de equipos (Worker de Cloudflare, carpeta panel-equipos/) en qué PC y con qué versión se abre
/// CinetCore, y cuándo falla una actualización. Corre en segundo plano y nunca muestra errores: sin internet solo
/// queda en el log. UrlReporteEquipos en dbconfig.ini cambia la dirección, o lo apaga con "no".
/// </summary>
public static class ReporteEquipo
{
    // Worker publicado desde panel-equipos/ (ver su README.md).
    private const string UrlPorDefecto = "https://cinetcore-equipos.nahuelcavs21.workers.dev/api/reporte";

    // No es secreta: viaja dentro del .exe, que es público. Solo evita que cualquiera llene el panel de basura.
    private const string Clave = "596c33a5a2e3e8d719e60d89884dc59b";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    /// <summary>
    /// Avisa que se abrió la app. Llamarla antes de UpdateChecker.LimpiarRestos, para anotar el Updater.exe viejo
    /// antes de que se borre: su tamaño y fecha dicen qué versión del Updater tenía la PC.
    /// </summary>
    public static void Inicio(bool recienActualizada)
    {
        if (!ServicioActualizacion.EsEjecutableUnico) return; // ejecutando desde Visual Studio no se reporta
        Enviar(new
        {
            tipo = "inicio",
            equipo = Environment.MachineName,
            carpeta = AppContext.BaseDirectory,
            usuario = Usuario(),
            version = Version(),
            windows = RuntimeInformation.OSDescription,
            recienActualizada,
            updaterViejo = DescribirUpdaterViejo()
        });
    }

    /// <summary>Avisa que falló una actualización, con el detalle técnico.</summary>
    public static void Fallo(Exception ex)
    {
        if (!ServicioActualizacion.EsEjecutableUnico) return;
        Enviar(new
        {
            tipo = "fallo",
            equipo = Environment.MachineName,
            carpeta = AppContext.BaseDirectory,
            usuario = Usuario(),
            version = Version(),
            detalle = ex.InnerException == null ? ex.Message : $"{ex.Message} | {ex.InnerException.Message}"
        });
    }

    private static void Enviar(object reporte)
    {
        string? url = Url();
        if (url == null) return;

        _ = Task.Run(async () =>
        {
            try
            {
                // StringContent manda Content-Length, que el panel exige.
                using var pedido = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(JsonSerializer.Serialize(reporte), Encoding.UTF8, "application/json")
                };
                pedido.Headers.Add("X-Cinet-Clave", Clave);
                using HttpResponseMessage respuesta = await Http.SendAsync(pedido);
                if (!respuesta.IsSuccessStatusCode)
                    Logger.LogInfo($"[EQUIPOS] El panel de equipos respondió {(int)respuesta.StatusCode} al reporte.");
            }
            catch (Exception ex)
            {
                Logger.LogInfo($"[EQUIPOS] No se pudo avisar al panel de equipos: {ex.Message}");
            }
        });
    }

    private static string? Url()
    {
        string? configurada = null;
        try { configurada = AppDI.GetService<DataAccess>().GetSetting("UrlReporteEquipos")?.Trim(); }
        catch (InvalidOperationException) { /* DI sin inicializar */ }

        if (string.Equals(configurada, "no", StringComparison.OrdinalIgnoreCase)) return null;
        string url = string.IsNullOrEmpty(configurada) ? UrlPorDefecto : configurada;
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.IsLoopback)
            ? url
            : null;
    }

    private static string Usuario() => $"{Environment.UserDomainName}\\{Environment.UserName}";

    private static string Version() => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "?";

    private static string? DescribirUpdaterViejo()
    {
        try
        {
            var archivo = new FileInfo(Path.Combine(AppContext.BaseDirectory, "Updater.exe"));
            return archivo.Exists ? $"{archivo.Length:N0} bytes, {archivo.LastWriteTime:dd/MM/yyyy}" : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
