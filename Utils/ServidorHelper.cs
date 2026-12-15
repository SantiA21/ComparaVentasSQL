using System;
using System.Globalization;

namespace CinetCore.Utils
{
    /// <summary>
    /// Arma el DataSource de SQL Server ("host,puerto") a partir de lo que ingresa el usuario.
    /// </summary>
    public static class ServidorHelper
    {
        public const int PuertoPorDefecto = 1433;

        /// <summary>Vacío equivale al puerto por defecto.</summary>
        public static bool TryParsePuerto(string? texto, out int puerto)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                puerto = PuertoPorDefecto;
                return true;
            }

            return int.TryParse(texto.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out puerto)
                && puerto >= 1 && puerto <= 65535;
        }

        /// <summary>
        /// Se sigue aceptando "ip,puerto" en el campo de IP. Una instancia con nombre
        /// ("HOST\INSTANCIA") con el puerto por defecto se deja sin puerto, porque si se
        /// especifica uno SQL Client ignora el nombre de la instancia.
        /// </summary>
        public static bool TryArmarDataSource(string? host, string? puertoTexto, out string dataSource, out string error)
        {
            dataSource = "";
            error = "";
            host = host?.Trim() ?? "";

            if (!TryParsePuerto(puertoTexto, out int puerto))
            {
                error = "El puerto debe ser un número entre 1 y 65535.";
                return false;
            }

            int coma = host.IndexOf(',');
            if (coma >= 0)
            {
                string puertoEnHost = host.Substring(coma + 1);
                host = host.Substring(0, coma).Trim();

                if (string.IsNullOrWhiteSpace(puertoEnHost) || !TryParsePuerto(puertoEnHost, out int otroPuerto))
                {
                    error = "El puerto indicado junto a la IP no es válido.";
                    return false;
                }
                if (puerto != PuertoPorDefecto && puerto != otroPuerto)
                {
                    error = "El puerto indicado junto a la IP no coincide con el del campo Puerto.";
                    return false;
                }
                puerto = otroPuerto;
            }

            if (host.Length == 0)
            {
                error = "Ingrese la IP del servidor.";
                return false;
            }

            dataSource = host.Contains('\\') && puerto == PuertoPorDefecto ? host : $"{host},{puerto}";
            return true;
        }
    }
}
