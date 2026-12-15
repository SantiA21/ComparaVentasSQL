using System;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using CinetCore.Infrastructure;

public static class UpdateChecker
{
    private static readonly string versionUrl =
        "https://raw.githubusercontent.com/SantiA21/ComparaVentasSQL/refs/heads/main/version.txt";

    // Timeout corto: antes se usaba el default de 100 s y la llamada era sincrónica en el
    // hilo de UI, dejando la app congelada al iniciar sin internet.
    private static readonly HttpClient httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };

    public static async Task<Version?> ObtenerVersionNuevaAsync()
    {
        try
        {
            string texto = (await httpClient.GetStringAsync(versionUrl)).Trim();
            var versionRemota = new Version(texto);
            Version? versionLocal = Assembly.GetExecutingAssembly().GetName().Version;

            return versionLocal != null && versionRemota > versionLocal ? versionRemota : null;
        }
        catch (Exception ex)
        {
            Logger.LogInfo($"[UPDATE] No se pudo verificar actualización remota: {ex.Message}");
            return null;
        }
    }
}
