using CinetCore.Infrastructure;
using CinetCore.Models;
using CinetCore.Utils;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CinetCore
{
    public partial class FormVerSucursales : Form
    {
        // Base que muestra el combo y su {empresa} en la API CinetCore (GET api/sucursales/{empresa}).
        private static readonly (string Base, string Empresa)[] Bases =
        {
            ("MOSTAZA_ERP", "mostaza"),
            ("GMG_ERP", "gmg")
        };

        private DataTable? dtSucursales;

        public FormVerSucursales()
        {
            InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);

            InicializarComboBases();
            InicializarEventos();
        }

        private async void FormVerSucursales_Load(object sender, EventArgs e)
        {
            MostrarVersion();
            await CargarSucursalesAsync();
        }

        private void InicializarComboBases()
        {
            foreach (var b in Bases)
                cbBaseDatos.Items.Add(b.Base);
            cbBaseDatos.SelectedIndex = 0;
        }

        private void InicializarEventos()
        {
            cbBaseDatos.SelectedIndexChanged += async (s, e) => await CargarSucursalesAsync();
            txtBuscar.TextChanged += (s, e) => AplicarFiltro();
        }

        private async Task CargarSucursalesAsync()
        {
            if (cbBaseDatos.SelectedIndex < 0) return;
            string empresa = Bases[cbBaseDatos.SelectedIndex].Empresa;

            // Mientras carga no se puede cambiar de base: así no se pisan dos respuestas.
            cbBaseDatos.Enabled = false;
            UseWaitCursor = true;
            try
            {
                var sucursales = await ApiClient.GetAsync<List<SucursalDto>>($"api/sucursales/{empresa}");
                if (IsDisposed) return;

                dtSucursales = ATabla(sucursales ?? new List<SucursalDto>());
                dgvSucursales.DataSource = dtSucursales;

                ConfigurarGrid();
                AplicarFiltro();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                if (IsDisposed) return;
                CinetCore.Utils.Alert.Show(
                    UserMessageHelper.GetFriendlyMessage("al cargar las sucursales", ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            finally
            {
                if (!IsDisposed)
                {
                    cbBaseDatos.Enabled = true;
                    UseWaitCursor = false;
                }
            }
        }

        // DataTable y no la lista directa: el buscador filtra con DataView.RowFilter.
        private static DataTable ATabla(List<SucursalDto> sucursales)
        {
            var dt = new DataTable();
            dt.Columns.Add("Caja", typeof(string));
            dt.Columns.Add("Sucursal", typeof(string));
            dt.Columns.Add("Local", typeof(string));
            foreach (var s in sucursales)
                dt.Rows.Add(s.Caja, s.Sucursal, s.Local);
            return dt;
        }

        private void ConfigurarGrid()
        {
            dgvSucursales.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvSucursales.AllowUserToAddRows = false;
            dgvSucursales.ReadOnly = true;
            dgvSucursales.RowHeadersVisible = false;
        }

        private void AplicarFiltro()
        {
            if (dtSucursales == null) return;

            string filtro = txtBuscar.Text.Trim().Replace("'", "''");

            var vista = dtSucursales.DefaultView;

            vista.RowFilter = string.IsNullOrEmpty(filtro)
                ? ""
                : $"Convert(Sucursal, 'System.String') LIKE '%{filtro}%' " +
                  $"OR Convert(Local, 'System.String') LIKE '%{filtro}%'";
        }

        private void MostrarVersion()
        {
            lblVersion.Visible = false;
        }

        private void btnVolver_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
