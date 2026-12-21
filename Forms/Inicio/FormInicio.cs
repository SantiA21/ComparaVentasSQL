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

            // El actualizador inicia la versión nueva con --updated; updated.flag lo dejaba el Updater.exe viejo
            // (llega así la versión puente). VengoDeActualizar() va primero para que el flag se borre siempre.
            bool recienActualizada = VengoDeActualizar() || Program.ArrancoDesdeUpdater;

            // Antes de LimpiarRestos: el reporte anota el Updater.exe viejo antes de que se borre.
            ReporteEquipo.Inicio(recienActualizada);
            UpdateChecker.LimpiarRestos();

            // 1️⃣ Si recién se actualizó → mostrar las novedades
            if (recienActualizada)
            {
                MostrarChangelog();
                return;
            }

            // 2️⃣ Si no → buscar una versión nueva
            await UpdateChecker.VerificarAsync(this);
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
