using System;
using System.Reflection;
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
    public static void LimpiarRestos() =>
        _ = new ServicioActualizacion(Opciones()).LimpiarAsync();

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
