using CinetCore.Data;
using CinetCore.Infrastructure;
using CinetCore.Services.Usuarios;
using CinetCore.Utils;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CinetCore
{
    public partial class FormUsuariosGmgERP : Form
    {

        private int currentPage = 1;
        private int pageSize = 50;
        private int totalRecords = 0;

        private System.Windows.Forms.Timer searchTimer;

        public FormUsuariosGmgERP()
        {
            InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);

            searchTimer = new System.Windows.Forms.Timer();
            searchTimer.Interval = 500; // medio segundo
            searchTimer.Tick += async (s, e) =>
            {
                searchTimer.Stop();
                currentPage = 1;
                await CargarUsuarios();
            };

            nudPagina.Minimum = 1;
            nudPagina.Value = 1;
            nudPagina.Maximum = 1; // después lo actualizamos dinámicamente
        }

        private async void FormUsuariosGmgERP_Load(object sender, EventArgs e)
        {
            Version version = Assembly.GetExecutingAssembly().GetName().Version;
            lblVersion.Visible = false;

            await CargarUsuarios();
        }

        private void btnRefrescar_Click(object sender, EventArgs e)
        {
            _ = CargarUsuarios();
        }

        private Task<PagedResponse<Usuario>?> ObtenerUsuariosAsync(string? buscar = null)
        {
            return ApiClient.GetPagedAsync<Usuario>("api/usuarios/gmg", new Dictionary<string, string?>
            {
                ["page"] = currentPage.ToString(),
                ["pageSize"] = pageSize.ToString(),
                ["buscar"] = buscar
            });
        }

        private async Task CargarUsuarios()
        {
            try
            {
                var resultado = await ObtenerUsuariosAsync(txtBuscar.Text);

                if (resultado == null) return;

                totalRecords = resultado.Total;

                int totalPaginas = (int)Math.Ceiling((double)totalRecords / pageSize);

                nudPagina.Maximum = totalPaginas == 0 ? 1 : totalPaginas;
                nudPagina.Value = currentPage;

                dgvUsuarios.DataSource = resultado.Data;

                lblPagina.Text = $"Página {currentPage}";
            }
            catch (Exception ex)
            {
                CinetCore.Utils.Alert.Show(ex.Message);
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            searchTimer.Stop();
            searchTimer.Start();
        }

        private async void nudPagina_ValueChanged(object sender, EventArgs e)
        {
            if (currentPage == (int)nudPagina.Value)
                return;

            currentPage = (int)nudPagina.Value;
            await CargarUsuarios();
        }

        private void btnVolver_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
