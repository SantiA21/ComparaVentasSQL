using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CinetCore.Infrastructure
{
    /// <summary>
    /// Cliente HTTP único para la API interna (precios / usuarios).
    /// - URL base configurable (ApiBaseUrl en dbconfig.ini) en vez de "localhost:5000" hardcodeado en 4 forms.
    /// - Timeout explícito (antes: 100 s por defecto, la UI quedaba colgada).
    /// - Parámetros siempre escapados (antes "buscar" iba sin escapar en la URL).
    /// </summary>
    public static class ApiClient
    {
        private const string DefaultBaseUrl = "http://localhost:5000";
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        private static string BaseUrl
        {
            get
            {
                string? configured = null;
                try { configured = AppDI.GetService<CinetCore.Data.DataAccess>().GetSetting("ApiBaseUrl"); }
                catch (InvalidOperationException) { /* DI no inicializada (diseñador) */ }
                return (string.IsNullOrWhiteSpace(configured) ? DefaultBaseUrl : configured).TrimEnd('/');
            }
        }

        public static async Task<PagedResponse<T>?> GetPagedAsync<T>(string path, IDictionary<string, string?> query, CancellationToken ct = default)
        {
            string qs = string.Join("&", query
                .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
                .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}"));
            string url = $"{BaseUrl}/{path.TrimStart('/')}" + (qs.Length > 0 ? "?" + qs : "");

            using var response = await Http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                Logger.LogInfo($"[API] Error HTTP en {url}: {(int)response.StatusCode} {response.ReasonPhrase}");
                throw new HttpRequestException($"La API respondió {(int)response.StatusCode} {response.ReasonPhrase}.");
            }

            string json = await response.Content.ReadAsStringAsync(ct);
            return JsonSerializer.Deserialize<PagedResponse<T>>(json, JsonOptions);
        }
    }
}
