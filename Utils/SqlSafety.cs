using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace CinetCore.Utils
{
    /// <summary>
    /// Validaciones para valores que, por limitación de SQL Server, no pueden ir como
    /// parámetro y terminan concatenados en el texto de la consulta (nombres de linked
    /// server, bases de datos, tablas). Todo valor de ese tipo DEBE pasar por acá.
    /// </summary>
    public static class SqlSafety
    {
        // Hostname NetBIOS/DNS o IPv4. Sin espacios, comillas, corchetes ni punto y coma.
        private static readonly Regex HostnameRegex =
            new Regex(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,127}$", RegexOptions.Compiled);

        public static readonly string[] BasesPdvPermitidas = { "cinet_pdv", "cinet_pdv_auto", "cinet_pdv_totem" };

        public static bool EsHostnameValido(string? host) =>
            !string.IsNullOrWhiteSpace(host) && HostnameRegex.IsMatch(host);

        /// <summary>Devuelve el hostname validado o lanza ArgumentException.</summary>
        public static string ValidarHostname(string? host)
        {
            string limpio = host?.Trim() ?? "";
            if (!EsHostnameValido(limpio))
                throw new ArgumentException($"El nombre de equipo '{host}' contiene caracteres no permitidos.");
            return limpio;
        }

        /// <summary>Solo se aceptan las bases PDV conocidas.</summary>
        public static string ValidarBasePdv(string? dbName)
        {
            string limpio = dbName?.Trim() ?? "";
            string? match = BasesPdvPermitidas.FirstOrDefault(b => b.Equals(limpio, StringComparison.OrdinalIgnoreCase));
            if (match == null)
                throw new ArgumentException($"La base de datos '{dbName}' no está permitida.");
            return match;
        }
    }
}
