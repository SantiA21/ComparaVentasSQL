using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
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
    /// - Manda la clave de la API (ApiKey en dbconfig.ini) en el header X-Api-Key.
    /// </summary>
    public static class ApiClient
    {
        private const string DefaultBaseUrl = "http://localhost:5000";
        private const string ApiKeyHeader = "X-Api-Key";
        // 60 s: "Ver sucursales" de MOSTAZA tarda unos 2 s, pero si el índice por fecha de GMG
        // desaparece la consulta vuelve a tardar 20-60 s (la API la deja correr hasta 120 s).
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        private static string? Setting(string key)
        {
            try { return AppDI.GetService<CinetCore.Data.DataAccess>().GetSetting(key); }
            catch (InvalidOperationException) { return null; /* DI no inicializada (diseñador) */ }
        }

        private static string BaseUrl
        {
            get
            {
                string? configured = Setting("ApiBaseUrl");
                return (string.IsNullOrWhiteSpace(configured) ? DefaultBaseUrl : configured).TrimEnd('/');
            }
        }

        public static Task<PagedResponse<T>?> GetPagedAsync<T>(string path, IDictionary<string, string?> query, CancellationToken ct = default)
            => GetAsync<PagedResponse<T>>(path, query, ct);

        public static async Task<T?> GetAsync<T>(string path, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        {
            string qs = query == null ? "" : string.Join("&", query
                .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
                .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}"));
            string url = $"{BaseUrl}/{path.TrimStart('/')}" + (qs.Length > 0 ? "?" + qs : "");

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            string? apiKey = Setting("ApiKey");
            if (!string.IsNullOrWhiteSpace(apiKey))
                request.Headers.Add(ApiKeyHeader, apiKey);

            using var response = await Http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                Logger.LogInfo($"[API] Error HTTP en {url}: {(int)response.StatusCode} {response.ReasonPhrase}");
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    throw new HttpRequestException(
                        "La API rechazó la clave: falta ApiKey en dbconfig.ini o no coincide con la de la API.");
                throw new HttpRequestException($"La API respondió {(int)response.StatusCode} {response.ReasonPhrase}.");
            }

            string json = await response.Content.ReadAsStringAsync(ct);
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
    }
}
