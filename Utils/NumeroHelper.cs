using System.Globalization;

namespace CinetCore.Utils
{
    public static class NumeroHelper
    {
        /// <summary>
        /// Parsea un importe aceptando "1234.56", "1234,56", "1.234,56" y "1,234.56"
        /// sin depender de la configuración regional de la PC (antes "1234.50" en una PC
        /// en inglés se interpretaba como 123450).
        /// Regla: el último separador ('.' o ',') es el decimal; los anteriores son de miles.
        /// </summary>
        public static bool TryParseImporte(string? texto, out decimal valor)
        {
            valor = 0m;
            if (string.IsNullOrWhiteSpace(texto))
                return false;

            string s = texto.Trim().Replace("$", "").Replace(" ", "");
            int ultimoPunto = s.LastIndexOf('.');
            int ultimaComa = s.LastIndexOf(',');
            int posDecimal = System.Math.Max(ultimoPunto, ultimaComa);

            string normalizado;
            if (posDecimal < 0)
            {
                normalizado = s;
            }
            else
            {
                string entera = s.Substring(0, posDecimal).Replace(".", "").Replace(",", "");
                string decimales = s.Substring(posDecimal + 1);

                // "1.234" o "1,234" con exactamente 3 dígitos y un único separador es ambiguo:
                // en este dominio (importes AR) se interpreta como separador de miles.
                bool unicoSeparador = s.IndexOf('.') == ultimoPunto && s.IndexOf(',') == ultimaComa
                                      && (ultimoPunto < 0 || ultimaComa < 0);
                if (unicoSeparador && decimales.Length == 3 && entera.Length > 0)
                    normalizado = entera + decimales;
                else
                    normalizado = entera + "." + decimales;
            }

            return decimal.TryParse(normalizado, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                                    CultureInfo.InvariantCulture, out valor);
        }

        /// <summary>
        /// Desglosa un total CON IVA incluido (consumidor final / factura A) en neto e IVA.
        /// neto = total / (1 + tasa); iva = total - neto. Así neto + iva == total exacto.
        /// </summary>
        public static (decimal Neto, decimal Iva) DesglosarIva(decimal totalConIva, decimal tasa = 0.21m)
        {
            decimal neto = System.Math.Round(totalConIva / (1 + tasa), 2, System.MidpointRounding.AwayFromZero);
            decimal iva = totalConIva - neto;
            return (neto, iva);
        }
    }
}
