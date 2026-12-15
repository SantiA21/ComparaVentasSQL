using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using CinetCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CinetCore
{
    static class Program
    {
        public static bool ArrancoDesdeUpdater = false;

        [STAThread]
        static void Main(string[] args)
        {
            // Utilidad de administración: genera el hash para ClaveOperacionesHash en dbconfig.ini.
            if (args.Length == 2 && args[0] == "--hash-clave")
            {
                Clipboard.SetText(CinetCore.Utils.SeguridadHelper.CalcularHash(args[1]));
                MessageBox.Show("Hash copiado al portapapeles. Péguelo en dbconfig.ini como:\nClaveOperacionesHash=<hash>",
                    "CinetCore", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (args.Length > 0 && args[0] == "--updated")
            {
                ArrancoDesdeUpdater = true;
            }

            // Red de seguridad: cualquier excepción no controlada queda logueada en lugar de cerrar la app en silencio.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ManejarExcepcionNoControlada(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception ex) Logger.LogError(ex);
            };
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                Logger.LogError(e.Exception);
                e.SetObserved();
            };

            ApplicationConfiguration.Initialize();

            var services = new ServiceCollection();
            services.AddSingleton<CinetCore.Data.DataAccess>();

            var provider = services.BuildServiceProvider();
            AppDI.Configure(provider);

            Application.Run(new FormInicio());
        }

        private static void ManejarExcepcionNoControlada(Exception ex)
        {
            Logger.LogError(ex);
            CinetCore.Utils.Alert.Show(
                "Ocurrió un error inesperado. El detalle quedó registrado en el visor de logs.\n\n" + ex.Message,
                "Error inesperado", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
