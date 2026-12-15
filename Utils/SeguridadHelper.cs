using CinetCore.Infrastructure;
using CinetCore.Forms.Comunes;
using System;
using System.Security.Cryptography;
using System.Text;

namespace CinetCore.Utils
{
    public static class SeguridadHelper
    {
        /// <summary>
        /// Clave en dbconfig.ini: hash SHA-256 (hex) de la clave de operaciones protegidas.
        /// Generarlo con: CinetCore.exe --hash-clave "LaClave"
        /// La clave en texto plano YA NO vive en el código fuente (el repo es público).
        /// </summary>
        public const string ConfigKeyHash = "ClaveOperacionesHash";

        private const int MaxIntentosFallidos = 3;
        private static int _intentosFallidos;
        private static DateTime _bloqueadoHasta = DateTime.MinValue;

        public static bool ValidarClave()
        {
            if (DateTime.Now < _bloqueadoHasta)
            {
                Logger.LogInfo("[SEGURIDAD] Intento de operación protegida durante bloqueo por intentos fallidos.");
                Alert.Show($"Demasiados intentos fallidos. Reintente a las {_bloqueadoHasta:HH:mm:ss}.",
                    "Acceso bloqueado", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Warning);
                return false;
            }

            var dataAccess = AppDI.GetService<CinetCore.Data.DataAccess>();
            string? hashEsperado = dataAccess.GetSetting(ConfigKeyHash);
            if (string.IsNullOrWhiteSpace(hashEsperado))
            {
                Logger.LogInfo($"[SEGURIDAD] Falta '{ConfigKeyHash}' en dbconfig.ini. Operación protegida denegada.");
                Alert.Show($"No está configurada la clave de operaciones ('{ConfigKeyHash}' en dbconfig.ini).\nContacte al administrador.",
                    "Configuración incompleta", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
                return false;
            }

            using (var frm = new FrmClave())
            {
                if (frm.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                {
                    Logger.LogInfo("Validación de clave cancelada por el usuario");
                    return false;
                }

                if (!HashCoincide(frm.ClaveIngresada ?? "", hashEsperado))
                {
                    _intentosFallidos++;
                    Logger.LogInfo($"[SEGURIDAD] Clave incorrecta ingresada (intento {_intentosFallidos}). Usuario Windows: {Environment.UserName}");
                    if (_intentosFallidos >= MaxIntentosFallidos)
                    {
                        _bloqueadoHasta = DateTime.Now.AddMinutes(5);
                        _intentosFallidos = 0;
                    }
                    return false;
                }

                _intentosFallidos = 0;
                Logger.LogInfo($"[SEGURIDAD] Validación de clave exitosa para operación protegida. Usuario Windows: {Environment.UserName}");
                return true;
            }
        }

        public static string CalcularHash(string clave)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(clave));
            return Convert.ToHexString(hash);
        }

        private static bool HashCoincide(string claveIngresada, string hashEsperadoHex)
        {
            byte[] calculado = SHA256.HashData(Encoding.UTF8.GetBytes(claveIngresada));
            byte[] esperado;
            try
            {
                esperado = Convert.FromHexString(hashEsperadoHex.Trim());
            }
            catch (FormatException)
            {
                Logger.LogInfo($"[SEGURIDAD] '{ConfigKeyHash}' en dbconfig.ini no es un hex válido.");
                return false;
            }
            return CryptographicOperations.FixedTimeEquals(calculado, esperado);
        }
    }
}
