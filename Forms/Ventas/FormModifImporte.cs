using CinetCore.Data;
using CinetCore.Infrastructure;
using CinetCore.Models;
using CinetCore.Utils;
using CinetCore.Services.Importes;
using System;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;

namespace CinetCore
{
    public partial class FormModifImporte : Form
    {
        private readonly DataAccess dataAccess;
        private string selectedDbKey;

        public FormModifImporte()
        {
            InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);
            dataAccess = CinetCore.Infrastructure.AppDI.GetService<CinetCore.Data.DataAccess>();
            InicializarBases();
        }

        private void InicializarBases()
        {
            cbBaseDatos.Items.AddRange(dataAccess.GetKeys());
            if (cbBaseDatos.Items.Count == 0)
                return; // Sin dbconfig.ini: antes lanzaba ArgumentOutOfRangeException al abrir el form.
            cbBaseDatos.SelectedIndex = 0;
            selectedDbKey = cbBaseDatos.SelectedItem.ToString();
            cbBaseDatos.SelectedIndexChanged += (_, __) =>
                selectedDbKey = cbBaseDatos.SelectedItem.ToString();
        }

        private void FormModifImporte_Load(object sender, EventArgs e)
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            lblVersion.Visible = false;
        }

        private void btnModificar_Click(object sender, EventArgs e)
        {
            if (!ValidarEntrada())
                return;

            var preview = ConstruirRequest();
            if (CinetCore.Utils.Alert.Show(
                    $"Se modificará el comprobante {preview.Sucursal}-{preview.Comprobante} ({preview.TipoComprobante}) en {selectedDbKey}:\n\n" +
                    $"Total: {preview.Total:N2}\nNeto: {preview.Neto:N2}\nIVA 21%: {preview.Iva:N2}\n\n¿Confirma?",
                    "Confirmar modificación", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (!SeguridadHelper.ValidarClave())
            {
                Logger.LogInfo("Clave incorrecta al intentar modificar importe");

                CinetCore.Utils.Alert.Show(
                    "La contraseña ingresada es incorrecta.",
                    "Acceso denegado",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );

                return;
            }


            try
            {
                btnModificar.Enabled = false;

                var request = ConstruirRequest();
                var service = new ModificacionImporteService(dataAccess);

                service.ModificarImporte(selectedDbKey, request);

                Logger.LogInfo($"[AUDITORÍA UI] Modificación de importe completada para el comprobante {request.Sucursal}-{request.Comprobante} ({selectedDbKey}).");
                CinetCore.Utils.Alert.Show("Modificación realizada correctamente.", "Éxito");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                CinetCore.Utils.Alert.Show(
                    UserMessageHelper.GetFriendlyMessage("al modificar el importe del comprobante", ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            finally
            {
                btnModificar.Enabled = true;
            }
        }

        private bool ValidarEntrada()
        {
            if (string.IsNullOrWhiteSpace(txtSucursal.Text) ||
                string.IsNullOrWhiteSpace(txtComprobante.Text) ||
                string.IsNullOrWhiteSpace(txtImporte.Text) ||
                cbTipo.SelectedIndex == -1)
            {
                CinetCore.Utils.Alert.Show("Debe completar todos los datos.");
                return false;
            }

            if (!int.TryParse(txtSucursal.Text, out _) ||
                !int.TryParse(txtComprobante.Text, out _))
            {
                CinetCore.Utils.Alert.Show("Sucursal y Comprobante deben ser numéricos.");
                return false;
            }

            if (!NumeroHelper.TryParseImporte(txtImporte.Text, out decimal importe) || importe <= 0)
            {
                CinetCore.Utils.Alert.Show("Importe inválido.");
                return false;
            }

            return true;
        }

        private ModificacionImporteRequest ConstruirRequest()
        {
            string suc = txtSucursal.Text.PadLeft(4, '0');
            string comp = txtComprobante.Text.PadLeft(8, '0');

            NumeroHelper.TryParseImporte(txtImporte.Text, out decimal total);

            // El total incluye IVA. Antes se calculaba iva = total * 0,21 (incorrecto:
            // para $121 daba IVA 25,41 / neto 95,59 en vez de 21 / 100).
            var (neto, iva) = NumeroHelper.DesglosarIva(total);

            return new ModificacionImporteRequest
            {
                Sucursal = suc,
                Comprobante = comp,
                TipoComprobante = cbTipo.SelectedItem.ToString(),
                Total = total,
                Iva = iva,
                Neto = neto
            };
        }

        private void btnVolver_Click(object sender, EventArgs e) => Close();
    }
}
