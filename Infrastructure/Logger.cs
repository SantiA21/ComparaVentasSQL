using System;
using System.IO;

namespace CinetCore.Infrastructure
{
    /// <summary>
    /// Logger de archivos diario. Thread-safe (antes varias tareas async podían escribir
    /// a la vez y perder líneas por IOException) y registra la excepción completa,
    /// incluyendo InnerException (antes solo Message + StackTrace del nivel superior).
    /// </summary>
    public static class Logger
    {
        private static readonly object _lock = new object();
        private static readonly string logDir =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");

        static Logger()
        {
            try
            {
                Directory.CreateDirectory(logDir);
            }
            catch { /* sin permisos de escritura: Escribir() cae al archivo de emergencia */ }
        }

        public static void LogError(Exception ex) =>
            Escribir("error", $"ERROR: {ex.Message}\n{ex}");

        public static void LogQuery(string query) =>
            Escribir("query", $"QUERY REALIZADA (usuario {Environment.UserName}):\n{query}");

        public static void LogInfo(string message) =>
            Escribir("info", $"INFO: {message}");

        // Alias usados por el módulo Salvaventas
        public static void Info(string message) => LogInfo(message);

        public static void Error(string message) =>
            Escribir("error", $"ERROR: {message}");

        public static void Error(string message, Exception ex) =>
            Escribir("error", $"ERROR: {message}\nEXCEPTION: {ex}");

        private static void Escribir(string tipo, string contenido)
        {
            string msg = $"--------------------\n[{DateTime.Now:HH:mm:ss}] {contenido}\n";
            try
            {
                string file = Path.Combine(logDir, $"{tipo}_{DateTime.Now:yyyy-MM-dd}.txt");
                lock (_lock)
                {
                    File.AppendAllText(file, msg);
                }
            }
            catch (Exception logEx)
            {
                try
                {
                    string emergencyFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logger_error.txt");
                    lock (_lock)
                    {
                        File.AppendAllText(emergencyFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Error al escribir log de {tipo}: {logEx.Message}\n");
                    }
                }
                catch { /* último recurso: no romper la app por el logging */ }
            }
        }
    }
}
