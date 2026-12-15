using CinetCore.Data;
using CinetCore.Infrastructure;
using CinetCore.Utils;
using ClosedXML.Excel;
using CinetCore.Services.ComparacionExcel;
using CinetCore.Services.Salvaventas;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;


namespace CinetCore;

public partial class FormComparaExcel : Form
{
    private DataAccess dataAccess;
    private DataTable dtOriginal;
    private string selectedDbKey;

    public FormComparaExcel()
    {
        InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);

        dataAccess = CinetCore.Infrastructure.AppDI.GetService<CinetCore.Data.DataAccess>();
        dgvResultados.RowHeadersVisible = false;
        dgvResultados.AllowUserToAddRows = false;
        ActualizarContador();

        cbBaseDatos.SelectedIndexChanged += CbBaseDatos_SelectedIndexChanged;

        var keys = dataAccess.GetKeys();
        cbBaseDatos.Items.AddRange(keys);

        if (cbBaseDatos.Items.Count > 0)
        {
            cbBaseDatos.SelectedIndex = 0;
            selectedDbKey = cbBaseDatos.SelectedItem.ToString();
        }
    }

    private void CbBaseDatos_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (cbBaseDatos.SelectedItem != null)
            selectedDbKey = cbBaseDatos.SelectedItem.ToString();
    }

    private void btnExaminar_Click(object sender, EventArgs e)
    {
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Filter = "Archivos Excel (*.xlsx)|*.xlsx";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                txtArchivo.Text = ofd.FileName;
            }
        }
    }

    private DataTable CrearTablaResultados()
    {
        DataTable dt = new DataTable();

        dt.Columns.Add("ID Unico");
        dt.Columns.Add("Local");
        dt.Columns.Add("Sucursal");
        dt.Columns.Add("Comprobante");
        dt.Columns.Add("Tipo");
        dt.Columns.Add("Importe");
        dt.Columns.Add("Fecha");
        dt.Columns.Add("CAE");
        dt.Columns.Add("Resultado");

        return dt;
    }

    private async void btnProcesar_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtArchivo.Text))
        {
            CinetCore.Utils.Alert.Show("Seleccione un archivo Excel primero.");
            return;
        }

        if (string.IsNullOrWhiteSpace(selectedDbKey))
        {
            CinetCore.Utils.Alert.Show("No hay bases de datos configuradas en dbconfig.ini.");
            return;
        }

        string archivo = txtArchivo.Text;
        string dbKey = selectedDbKey;

        try
        {
            btnProcesar.Enabled = false;
            UseWaitCursor = true;
            lblEstado.Text = "⏳ Procesando...";

            // El procesamiento (1 consulta por fila) corre fuera del hilo de UI:
            // antes la ventana quedaba "No responde" con planillas grandes.
            DataTable dt = await Task.Run(() =>
            {
                var excelService = new ExcelComparacionService();
                var ventasService = new VentasERPService(dataAccess);
                DataTable tabla = CrearTablaResultados();

                using var sharedConn = dataAccess.GetConnection(dbKey);
                sharedConn.Open();

                foreach (var fila in excelService.LeerExcel(archivo))
                {
                    if (!IdUnicoParser.TryParse(fila.IdUnico, out string sucursal, out string comprobante, out string tipo))
                        continue;

                    var resultado = ventasService.ObtenerLocalYExistencia(dbKey, sucursal, comprobante, tipo, sharedConn);

                    tabla.Rows.Add(fila.IdUnico, resultado.Local, sucursal, comprobante, tipo,
                                   fila.Importe, fila.Fecha, fila.CAE, resultado.Existe);
                }
                return tabla;
            });

            dtOriginal = dt;
            dgvResultados.DataSource = dt;

            AgregarColumnaCheck();
            CargarComboDesdeTabla(dtOriginal, cbSucursal, "Sucursal");
            CargarComboDesdeTabla(dtOriginal, cbLocal, "Local");

            lblEstado.Text = "✅ Proceso finalizado";
            Logger.LogInfo($"[COMPARACIÓN EXCEL] Proceso finalizado. Archivo: {archivo}, Base de datos: {dbKey}, Filas comparadas: {dt.Rows.Count}");
            ActualizarContador();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex);
            lblEstado.Text = "❌ Error en el proceso";
            CinetCore.Utils.Alert.Show(
                UserMessageHelper.GetFriendlyMessage("al comparar las ventas con la base de datos", ex),
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
        finally
        {
            btnProcesar.Enabled = true;
            UseWaitCursor = false;
        }
    }



    private void AgregarColumnaCheck()
    {

        if (dgvResultados.Columns.Contains("Seleccionado"))
            return;

        DataGridViewCheckBoxColumn chk = new DataGridViewCheckBoxColumn();
        chk.Name = "Seleccionado";
        chk.HeaderText = "";
        chk.Width = 40;
        chk.ReadOnly = false; 
        chk.FalseValue = false;
        chk.TrueValue = true;



        dgvResultados.Columns.Insert(0, chk);

    }

    private void dgvResultados_CellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0)
            return;

        if (dgvResultados.Columns[e.ColumnIndex].Name == "Seleccionado")
        {
            dgvResultados.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }
    }



    private void ComboFiltro_Changed(object sender, EventArgs e)
    {
        AplicarFiltros();
    }

    private void AplicarFiltros()
    {
        if (dtOriginal == null) return;

        DataView dv = dtOriginal.DefaultView;
        string filtro = "";


        if (cbSucursal.SelectedItem != null && cbSucursal.Text != "Todos")
            filtro += $"Sucursal = '{cbSucursal.Text.Replace("'", "''")}'";


        if (cbLocal.SelectedItem != null && cbLocal.Text != "Todos")
        {
            if (filtro != "") filtro += " AND ";
            filtro += $"Local = '{cbLocal.Text.Replace("'", "''")}'";
        }


        if (chkSoloExistentes.Checked)
        {
            if (filtro != "") filtro += " AND ";
            filtro += "[Resultado] = '✅ Existe'";
        }


        if (chkSoloNoExistentes.Checked)
        {
            if (filtro != "") filtro += " AND ";
            filtro += "[Resultado] = '❌ No existe'";
        }

        dv.RowFilter = filtro;
        dgvResultados.DataSource = dv;

        CargarComboDesdeVista(dv, cbSucursal, "Sucursal");
        CargarComboDesdeVista(dv, cbLocal, "Local");
        ActualizarContador();
    }

    private void CargarComboDesdeTabla(DataTable tabla, ComboBox combo, string columna)
    {
        if (tabla == null || !tabla.Columns.Contains(columna))
            return;

        var valores = tabla.AsEnumerable()
            .Select(r => r[columna]?.ToString())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .OrderBy(s => s)
            .ToArray();

        combo.SelectedIndexChanged -= ComboFiltro_Changed;

        combo.Items.Clear();
        combo.Items.Add("Todos");
        combo.Items.AddRange(valores);
        combo.SelectedIndex = 0;

        combo.SelectedIndexChanged += ComboFiltro_Changed;
    }

    private void CargarComboDesdeVista(DataView vista, ComboBox combo, string columna)
    {
        if (vista == null || !vista.Table.Columns.Contains(columna))
            return;


        string valorSeleccionado = combo.SelectedItem?.ToString();

        var valores = vista.ToTable()
            .AsEnumerable()
            .Select(r => r[columna]?.ToString())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .OrderBy(s => s)
            .ToList();

        combo.SelectedIndexChanged -= ComboFiltro_Changed;

        combo.Items.Clear();
        combo.Items.Add("Todos");
        combo.Items.AddRange(valores.ToArray());

        if (!string.IsNullOrWhiteSpace(valorSeleccionado) &&
            combo.Items.Contains(valorSeleccionado))
        {
            combo.SelectedItem = valorSeleccionado;
        }
        else
        {
            combo.SelectedIndex = 0;
        }

        combo.SelectedIndexChanged += ComboFiltro_Changed;
    }



    private void btnExportar_Click(object sender, EventArgs e)
    {
        if (dgvResultados.DataSource == null)
        {
            CinetCore.Utils.Alert.Show("No hay datos para exportar.");
            return;
        }

        try
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Archivos Excel (*.xlsx)|*.xlsx";
                sfd.FileName = "Resultado_Comparacion.xlsx";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    using (var wb = new XLWorkbook())
                    {
                        // DataSource puede ser DataTable (sin filtros) o DataView (con filtros):
                        // antes el cast directo a DataView fallaba al exportar sin filtrar.
                        DataTable dt = dgvResultados.DataSource switch
                        {
                            DataView dv => dv.ToTable(),
                            DataTable tabla => tabla.Copy(),
                            _ => throw new InvalidOperationException("No hay datos para exportar.")
                        };
                        if (dt.Columns.Contains("Seleccionado")) dt.Columns.Remove("Seleccionado");
                        wb.Worksheets.Add(dt, "Resultados");
                        wb.SaveAs(sfd.FileName);
                    }

                    CinetCore.Utils.Alert.Show("Exportado correctamente.");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex);
            CinetCore.Utils.Alert.Show("Error al exportar: " + ex.Message);
        }
    }

    private void btnSalvarSeleccionadas_Click(object sender, EventArgs e)
    {
        if (dgvResultados.Rows.Count == 0)
        {
            CinetCore.Utils.Alert.Show("No hay filas en la grilla.");
            return;
        }

        var seleccionadas = new List<DataGridViewRow>();
        foreach (DataGridViewRow row in dgvResultados.Rows)
        {
            if (row.Cells["Seleccionado"].Value != null && 
                Convert.ToBoolean(row.Cells["Seleccionado"].Value) == true)
            {
                seleccionadas.Add(row);
            }
        }

        if (seleccionadas.Count == 0)
        {
            CinetCore.Utils.Alert.Show("Seleccione al menos una venta marcando la casilla de la columna.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var locales = seleccionadas
            .Select(r => r.Cells["Local"].Value?.ToString())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Distinct()
            .ToList();

        if (locales.Count > 1)
        {
            CinetCore.Utils.Alert.Show(
                $"Has seleccionado ventas pertenecientes a múltiples locales ({string.Join(", ", locales)}).\n" +
                "Salvaventas se conecta por IP a un solo local a la vez. Por favor, filtra por un Local o marca únicamente ventas del mismo local.",
                "Conflicto de Locales", 
                MessageBoxButtons.OK, 
                MessageBoxIcon.Warning);
            return;
        }

        string codLocal = locales.FirstOrDefault() ?? "Desconocido";

        var listaRescate = new List<VentaRescueRequest>();
        foreach (var r in seleccionadas)
        {
            decimal? importeVal = null;
            if (NumeroHelper.TryParseImporte(r.Cells["Importe"].Value?.ToString(), out decimal imp))
                importeVal = imp;

            DateTime? fechaVal = null;
            if (DateTime.TryParse(r.Cells["Fecha"].Value?.ToString(), out DateTime fec))
                fechaVal = fec;

            string caeVal = r.Cells["CAE"].Value?.ToString();

            listaRescate.Add(new VentaRescueRequest
            {
                SucCodigo = r.Cells["Sucursal"].Value?.ToString(),
                VeneNumero = r.Cells["Comprobante"].Value?.ToString(),
                CbteeCodigo = r.Cells["Tipo"].Value?.ToString() ?? "FAB",
                Local = codLocal,
                Importe = importeVal,
                Fecha = fechaVal,
                CAE = caeVal
            });
        }

        var loginForm = new CinetCore.Forms.Salvaventas.FormConexionSalvaventas(listaRescate);
        loginForm.Show();
    }

    private void chkMostrarTodos_CheckedChanged(object sender, EventArgs e)
    {
        if (chkMostrarTodos.Checked)
        {
            chkSoloExistentes.Checked = false;
            chkSoloNoExistentes.Checked = false;
            AplicarFiltros();
        }
    }

    private void chkSoloExistentes_CheckedChanged(object sender, EventArgs e)
    {
        if (chkSoloExistentes.Checked)
        {
            chkMostrarTodos.Checked = false;
            chkSoloNoExistentes.Checked = false;
            AplicarFiltros();
        }
    }

    private void chkSoloNoExistentes_CheckedChanged(object sender, EventArgs e)
    {
        if (chkSoloNoExistentes.Checked)
        {
            chkMostrarTodos.Checked = false;
            chkSoloExistentes.Checked = false;
            AplicarFiltros();
        }
    }

    private void Form1_Load(object sender, EventArgs e)
    {
        Version version = Assembly.GetExecutingAssembly().GetName().Version;
        lblVersion.Visible = false;
    }

    private void btnVolver_Click(object sender, EventArgs e)
    {
        this.Close();
    }

    private void LimpiarFiltros()
    {

        if (cbSucursal.Items.Count > 0) cbSucursal.SelectedIndex = 0;
        if (cbLocal.Items.Count > 0) cbLocal.SelectedIndex = 0;


        chkMostrarTodos.Checked = true;
        chkSoloExistentes.Checked = false;
        chkSoloNoExistentes.Checked = false;


        if (dtOriginal != null)
        {
            dgvResultados.DataSource = dtOriginal;


            CargarComboDesdeTabla(dtOriginal, cbSucursal, "Sucursal");
            CargarComboDesdeTabla(dtOriginal, cbLocal, "Local");
        }

        lblEstado.Text = "Filtros limpiados.";
        ActualizarContador();
    }


    private void ActualizarContador()
    {
        int cantidad = 0;
        if (dgvResultados.DataSource is DataView dv)
        {
            cantidad = dv.Count;
        }
        else if (dgvResultados.DataSource is DataTable dt)
        {
            cantidad = dt.Rows.Count;
        }
        else if (dgvResultados.Rows.Count > 0)
        {
            cantidad = dgvResultados.Rows.Count;
            if (dgvResultados.AllowUserToAddRows && cantidad > 0)
                cantidad--;
        }

        lblContador.Text = $"Registros: {cantidad}";
    }


    private void btnLimpiarFiltros_Click(object sender, EventArgs e)
    {
        LimpiarFiltros();
    }

    private void lblVersion_Click(object sender, EventArgs e)
    {

    }
}
