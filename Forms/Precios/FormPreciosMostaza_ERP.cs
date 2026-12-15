using CinetCore.Utils;
using CinetCore.Infrastructure;
using CinetCore.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CinetCore.Forms.Precios
{
    public partial class FormPreciosMostaza_ERP : Form
    {
        private int currentPage = 1;
        private int pageSize = 100;
        private int totalRecords = 0;
        private bool primeraCarga = true;
        private int _versionConsulta;
        private bool _actualizandoPagina;
        private System.Windows.Forms.Timer searchTimer;
        public FormPreciosMostaza_ERP()
        {
            InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);
            searchTimer = new System.Windows.Forms.Timer();
            searchTimer.Interval = 500;
            searchTimer.Tick += async (s, e) =>
            {
                searchTimer.Stop();
                currentPage = 1;
                await CargarPrecios();
            };

            nudPagina.Minimum = 1;
            nudPagina.Value = 1;
            nudPagina.Maximum = 1;
        }

        private void MostrarLoading()
        {
            pnlLoading.Visible = true;
            pnlLoading.BringToFront();
            this.UseWaitCursor = true;
        }

        private void OcultarLoading()
        {
            pnlLoading.Visible = false;
            this.UseWaitCursor = false;
        }
        private async Task CargarPrecios()
        {
            // Descarta respuestas viejas si el usuario siguió escribiendo (evita condiciones de carrera).
            int version = ++_versionConsulta;
            try
            {
                if (primeraCarga)
                    MostrarLoading();

                var resultado = await ObtenerPreciosAsync(
                    txtLista.Text.Trim(),
                    txtArticulo.Text.Trim());

                if (version != _versionConsulta || resultado == null) return;

                totalRecords = resultado.Total;

                dgvPrecios.DataSource = resultado.Data;

                int totalPaginas = (int)Math.Ceiling((double)totalRecords / pageSize);
                _actualizandoPagina = true;
                nudPagina.Maximum = totalPaginas == 0 ? 1 : totalPaginas;
                nudPagina.Value = Math.Min(currentPage, (int)nudPagina.Maximum);
                _actualizandoPagina = false;

                primeraCarga = false;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                CinetCore.Utils.Alert.Show(UserMessageHelper.GetFriendlyMessage("al consultar la lista de precios", ex));
            }
            finally
            {
                // Antes, si la primera carga fallaba, el panel de "cargando" no se ocultaba nunca.
                if (version == _versionConsulta)
                    OcultarLoading();
            }
        }

        private Task<PagedResponse<PrecioDto>?> ObtenerPreciosAsync(string lista, string articulo)
        {
            return ApiClient.GetPagedAsync<PrecioDto>("api/precios/mostaza", new Dictionary<string, string?>
            {
                ["page"] = currentPage.ToString(),
                ["pageSize"] = pageSize.ToString(),
                ["lista"] = lista,
                ["articulo"] = articulo
            });
        }

        private async void btnBuscar_Click(object sender, EventArgs e)
        {
            btnBuscar.Enabled = false;
            try
            {
                // Antes se asignaba el objeto PagedResponse completo como DataSource (grilla vacía/rota).
                currentPage = 1;
                await CargarPrecios();
            }
            finally
            {
                btnBuscar.Enabled = true;
            }
        }

        private async void FormPrecios_Load(object sender, EventArgs e)
        {
            Version version = Assembly.GetExecutingAssembly().GetName().Version;
            lblVersion.Visible = false;

            lblLoading.Left = (pnlLoading.Width - lblLoading.Width) / 2;
            lblLoading.Top = (pnlLoading.Height / 2) - 30;

            progressBarLoading.Left = (pnlLoading.Width - progressBarLoading.Width) / 2;
            progressBarLoading.Top = lblLoading.Bottom + 10;

            await CargarPrecios();
        }

        private void btnVolver_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private async void nudPagina_ValueChanged(object sender, EventArgs e)
        {
            if (_actualizandoPagina || currentPage == (int)nudPagina.Value)
                return;
            currentPage = (int)nudPagina.Value;
            await CargarPrecios();
        }

        private void txtFiltros_TextChanged(object sender, EventArgs e)
        {
            // Debounce: antes se disparaba una consulta HTTP por cada tecla (el timer existía pero no se usaba).
            searchTimer.Stop();
            searchTimer.Start();
        }
    }
}
