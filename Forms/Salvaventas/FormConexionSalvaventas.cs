using CinetCore.Utils;
using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using CinetCore.Infrastructure;
using CinetCore.Services.Salvaventas;

namespace CinetCore.Forms.Salvaventas
{
    public partial class FormConexionSalvaventas : Form
    {
        private static string _savedPassword = "";
        private static bool _remember = false;

        private TextBox txtIp;
        private TextBox txtPuerto;
        private TextBox txtPassword;
        private CheckBox chkRecordar;
        private Button btnConectar;
        private Label lblStatus;
        private Label lblIp;
        private Label lblPuerto;
        private Label lblPassword;
        private Label lblVersion;
        private List<VentaRescueRequest> _ventasParaRescatar;

        public FormConexionSalvaventas(List<VentaRescueRequest> ventasParaRescatar = null)
        {
            _ventasParaRescatar = ventasParaRescatar;
            InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);
            lblVersion.Visible = false;
            
            if (_remember)
            {
                txtPassword.Text = _savedPassword;
                chkRecordar.Checked = true;
            }

            if (_ventasParaRescatar != null && _ventasParaRescatar.Count > 0)
            {
                this.Text = $"Conexión - Local {_ventasParaRescatar[0].Local} ({_ventasParaRescatar.Count} ventas)";
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Conexión a Base de Datos - Salvaventas";
            this.Size = new Size(420, 360);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            var lblTitle = new Label() { Text = "Iniciar Sesión", Location = new Point(50, 20), AutoSize = true, Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold), ForeColor = Color.FromArgb(64, 64, 64) };

            lblIp = new Label() { Text = "Dirección IP:", Location = new Point(50, 70), AutoSize = true, ForeColor = Color.Gray };
            txtIp = new TextBox() { Location = new Point(50, 95), Width = 215, Font = new Font("Segoe UI", 10F) };

            lblPuerto = new Label() { Text = "Puerto:", Location = new Point(275, 70), AutoSize = true, ForeColor = Color.Gray };
            txtPuerto = new TextBox() { Text = ServidorHelper.PuertoPorDefecto.ToString(), Location = new Point(275, 95), Width = 75, MaxLength = 5, Font = new Font("Segoe UI", 10F) };
            
            lblPassword = new Label() { Text = "Contraseña:", Location = new Point(50, 135), AutoSize = true, ForeColor = Color.Gray };
            txtPassword = new TextBox() { Location = new Point(50, 160), Width = 300, PasswordChar = '•', Font = new Font("Segoe UI", 10F) };
            
            chkRecordar = new CheckBox() { Text = "Recordar Contraseña", Location = new Point(50, 195), AutoSize = true, ForeColor = Color.FromArgb(64, 64, 64) };
            
            btnConectar = new Button() { Text = "CONECTAR", Location = new Point(50, 235), Width = 300, Height = 40, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(0, 122, 204), ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold), Cursor = Cursors.Hand };
            btnConectar.FlatAppearance.BorderSize = 0;
            btnConectar.Click += async (s, e) => await BtnConectar_Click(s, e);

            lblStatus = new Label() { Text = "", Location = new Point(50, 285), Width = 300, TextAlign = ContentAlignment.MiddleCenter };
            lblVersion = new Label() { Text = "", Location = new Point(360, 295), AutoSize = true, ForeColor = Color.LightGray };

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblIp);
            this.Controls.Add(txtIp);
            this.Controls.Add(lblPuerto);
            this.Controls.Add(txtPuerto);
            this.Controls.Add(lblPassword);
            this.Controls.Add(txtPassword);
            this.Controls.Add(chkRecordar);
            this.Controls.Add(btnConectar);
            this.Controls.Add(lblStatus);
            this.Controls.Add(lblVersion);
        }

        private async Task BtnConectar_Click(object sender, EventArgs e)
        {
            string ip = txtIp.Text.Trim();
            string password = txtPassword.Text;

            if (chkRecordar.Checked)
            {
                _savedPassword = password;
                _remember = true;
            }
            else
            {
                _savedPassword = "";
                _remember = false;
            }

            if (string.IsNullOrEmpty(ip) || string.IsNullOrEmpty(password))
            {
                CinetCore.Utils.Alert.Show("Por favor, ingrese la IP y la contraseña.", "Error de Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!ServidorHelper.TryArmarDataSource(ip, txtPuerto.Text, out string servidor, out string error))
            {
                CinetCore.Utils.Alert.Show(error, "Error de Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetLoading(true, "Conectando al servidor central...");

            try
            {
                string connectionString = CinetCore.Data.DataAccess.BuildConnectionString(servidor, "backoffice", "sa", password, connectTimeoutSeconds: 15);
                
                // Probar conexión
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                Logger.Info($"Conexión exitosa a: {servidor}");

                string codLocal = "Desconocido";
                try
                {
                    using var command = new SqlCommand("SELECT para_valor FROM parametros WHERE para_codigo = 'NOMLOCAL'", connection);
                    var result = await command.ExecuteScalarAsync();
                    if (result != null)
                    {
                        codLocal = result.ToString();
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error("Error al obtener NOMLOCAL", ex);
                }

                try 
                {
                    bool modoLote = false;
                    if (_ventasParaRescatar != null && _ventasParaRescatar.Count > 0)
                    {
                        modoLote = true;
                    }
                    else
                    {
                        var respuesta = MessageBox.Show(
                            "¿Desea realizar el salvataje de múltiples ventas en lote (Lista)?\n\n• Sí: Modo Lote / Múltiples Ventas.\n• No: Modo Individual (1 venta).",
                            "Modo de Salvataje",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question);
                        modoLote = (respuesta == DialogResult.Yes);
                    }

                    FormMainSalvaventas mainWindow = new FormMainSalvaventas(servidor, password, codLocal, _ventasParaRescatar, modoLote);
                    mainWindow.Show();
                    this.Close();
                }
                catch (Exception winEx)
                {
                    Logger.Error("Error al abrir la ventana principal", winEx);
                    CinetCore.Utils.Alert.Show($"Error interno al cargar la ventana principal:\n{winEx.Message}", "Error Fatal", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Error al intentar conectar con {servidor}", ex);
                lblStatus.Text = "Error de conexión.";
                lblStatus.ForeColor = Color.Red;
                CinetCore.Utils.Alert.Show($"No se pudo conectar a la base de datos.\n\nDetalles:\n{ex.Message}", "Error de Conexión", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetLoading(false, "");
            }
        }

        private void SetLoading(bool isLoading, string statusText)
        {
            btnConectar.Enabled = !isLoading;
            txtIp.Enabled = !isLoading;
            txtPuerto.Enabled = !isLoading;
            txtPassword.Enabled = !isLoading;
            chkRecordar.Enabled = !isLoading;
            lblStatus.Text = statusText;
            lblStatus.ForeColor = Color.Gray;
        }
    }
}
