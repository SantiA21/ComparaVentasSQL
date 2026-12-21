using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cinet.Actualizador;
using CinetCore.Data;
using CinetCore.Infrastructure;

public static class UpdateChecker
{
    // "latest" ignora los pre-release: sirven para probar una versión sin que le llegue a todos.
    private const string UrlPorDefecto =
        "https://github.com/SantiA21/cinetcore-releases/releases/latest/download/version.json";

    /// <summary>Si hay una versión nueva la ofrece. La URL se puede cambiar con UrlActualizaciones en dbconfig.ini.</summary>
    public static Task VerificarAsync(IWin32Window owner) =>
        FormActualizacion.VerificarAsync(owner, Opciones());

    /// <summary>Borra lo que quedó de la versión anterior. Sigue en segundo plano unos segundos; no hace falta esperarla.</summary>
    public static void LimpiarRestos()
    {
        _ = new ServicioActualizacion(Opciones()).LimpiarAsync();
        _ = Task.Run(BorrarIntentosDelUpdaterDeOctubre);
    }

    // El Updater.exe compilado el 27/10/2026 tomaba el número de proceso que le pasaba CinetCore (hasta la 1.26.0)
    // como nombre del .exe: cada intento dejaba la versión nueva (78 MB) en un archivo llamado como ese número,
    // o a medio bajar como <número>_new.exe.
    private static readonly Regex IntentoDelUpdaterDeOctubre =
        new(@"^\d+(_new\.exe)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static void BorrarIntentosDelUpdaterDeOctubre()
    {
        if (!ServicioActualizacion.EsEjecutableUnico) return; // desde Visual Studio no hay nada que limpiar
        try
        {
            foreach (FileInfo archivo in new DirectoryInfo(AppContext.BaseDirectory).EnumerateFiles())
            {
                if (!IntentoDelUpdaterDeOctubre.IsMatch(archivo.Name)) continue;
                // Sin extensión, solo si es un ejecutable: nada más de la carpeta se llama solo con números,
                // pero así es imposible borrar otra cosa.
                if (archivo.Extension.Length == 0 && !EsEjecutable(archivo)) continue;
                try
                {
                    long megas = archivo.Length / (1024 * 1024);
                    archivo.Delete();
                    Logger.LogInfo($"[UPDATE] Se borró {archivo.Name} ({megas} MB), que dejó un intento fallido del Updater viejo.");
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Logger.LogInfo($"[UPDATE] No se pudo borrar {archivo.Name}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogInfo($"[UPDATE] No se pudieron revisar los archivos del Updater viejo: {ex.Message}");
        }
    }

    private static bool EsEjecutable(FileInfo archivo)
    {
        try
        {
            using FileStream f = archivo.OpenRead();
            return f.ReadByte() == 'M' && f.ReadByte() == 'Z';
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static OpcionesActualizador Opciones()
    {
        string url = AppDI.GetService<DataAccess>().GetSetting("UrlActualizaciones");

        return new OpcionesActualizador
        {
            NombreApp = "CinetCore",
            UrlManifiesto = string.IsNullOrWhiteSpace(url) ? UrlPorDefecto : url,
            VersionActual = Assembly.GetExecutingAssembly().GetName().Version!,
            // El actualizador externo que se usaba hasta la 1.26: ya no hace falta.
            ArchivosObsoletos = new[] { "Updater.exe" },
            Log = Logger.LogInfo,
            AlFallar = ReporteEquipo.Fallo
        };
    }
}
