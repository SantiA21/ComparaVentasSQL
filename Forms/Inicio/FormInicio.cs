using CinetCore;
using CinetCore.Forms.Comunes;
using CinetCore.Forms.Precios;
using CinetCore.Forms.Sucursales;
using CinetCore.Forms.Usuarios;
using CinetCore.Utils;
using CinetCore.Infrastructure;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CinetCore
{
    public partial class FormInicio : Form
    {
        public FormInicio()
        {
            InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);
        }


        private void LanzarUpdater()
        {
            string updaterPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Updater.exe"
            );

            if (!File.Exists(updaterPath))
            {
                Logger.LogInfo($"[UPDATE] No se encontró {updaterPath}. Se continúa con la versión actual.");
                CinetCore.Utils.Alert.Show("No se encontró Updater.exe junto a la aplicación. Se continúa con la versión actual.",
                    "Actualización", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Process.Start(updaterPath, Environment.ProcessId.ToString());
            Application.Exit();
        }

        private void MostrarVersion()
        {
            string v = AppInfo.Version;
            lblVersion.Visible = false;
            this.Text = $"CinetCore (v{v})";
        }

        private bool VengoDeActualizar()
        {
            string flagPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "updated.flag"
            );

            if (File.Exists(flagPath))
            {
                File.Delete(flagPath);
                return true;
            }

            return false;
        }

        private void MostrarChangelog()
        {
            using (var frm = new FormChangelog())
            {
                frm.ShowDialog();
            }
        }


        private async void FormInicio_Load(object sender, EventArgs e)
        {
            MostrarVersion();

            // 1️⃣ Si vengo de una actualización → mostrar changelog
            if (VengoDeActualizar())
            {
                MostrarChangelog();
                return;
            }

            // 2️⃣ Si NO vengo del updater → chequear si hay update
            if (!Program.ArrancoDesdeUpdater)
            {
                Version? versionNueva = await UpdateChecker.ObtenerVersionNuevaAsync();
                if (versionNueva != null)
                {

                    CinetCore.Utils.Alert.Show(
                "Hay una nueva versión disponible.\nLa aplicación se actualizará automáticamente.",
                "Actualización",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
                    Logger.LogInfo($"[UPDATE] Nueva versión detectada ({versionNueva}). Iniciando actualización automática.");
                    LanzarUpdater();
                }
            }
        }

        private void importarExcelToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var form = Application.OpenForms.OfType<FormComparaExcel>().FirstOrDefault();
            if (form != null)
            {
                form.BringToFront();
                if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            }
            else
            {
                FormComparaExcel newForm = new FormComparaExcel();
                newForm.Show();
            }
        }

        private void consultarVentaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormConsultaVenta mainForm = new FormConsultaVenta())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void ventasConCAEAToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormLinkedServer mainForm = new FormLinkedServer())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void modificarImporteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormModifImporte mainForm = new FormModifImporte())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void salvaVentasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var mainForm = Application.OpenForms.OfType<CinetCore.Forms.Salvaventas.FormMainSalvaventas>().FirstOrDefault();
            if (mainForm != null)
            {
                mainForm.BringToFront();
                if (mainForm.WindowState == FormWindowState.Minimized) mainForm.WindowState = FormWindowState.Normal;
                return;
            }

            var loginForm = Application.OpenForms.OfType<CinetCore.Forms.Salvaventas.FormConexionSalvaventas>().FirstOrDefault();
            if (loginForm != null)
            {
                loginForm.BringToFront();
                if (loginForm.WindowState == FormWindowState.Minimized) loginForm.WindowState = FormWindowState.Normal;
                return;
            }

            var newForm = new CinetCore.Forms.Salvaventas.FormConexionSalvaventas();
            newForm.Show();
        }

        private void verSucursalesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormVerSucursales mainForm = new FormVerSucursales())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void usuariosMOSTAZAERPToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormUsuariosMostazaERP mainForm = new FormUsuariosMostazaERP())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void usuariosGMGERPToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormUsuariosGmgERP mainForm = new FormUsuariosGmgERP())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void usuariosBackofficeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormConexionRemota mainForm = new FormConexionRemota())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void insertarSucursalToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormInsertarSucursalFE mainForm = new FormInsertarSucursalFE())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void preciosToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void PreciosMostazaERPToolStripMenuItem(object sender, EventArgs e)
        {
            this.Hide();
            using (FormPreciosMostaza_ERP mainForm = new FormPreciosMostaza_ERP())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void preciosGmgERPToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormPreciosGmg_ERP mainForm = new FormPreciosGmg_ERP())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void preciosMostazaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormPreciosMostaza_ERP mainForm = new FormPreciosMostaza_ERP())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void preciosGmgToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Hide();
            using (FormPreciosGmg_ERP mainForm = new FormPreciosGmg_ERP())
            {
                mainForm.ShowDialog();
            }
            this.Show();
        }

        private void visorLogsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var frm = new FormVisorLogs())
            {
                frm.ShowDialog(this);
            }
        }

        private void healthCheckToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var frm = new FormHealthCheck())
            {
                frm.ShowDialog(this);
            }
        }

        private void changelogToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var frm = new FormChangelog())
            {
                frm.ShowDialog(this);
            }
        }
    }
}
