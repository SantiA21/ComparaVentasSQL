using System.Drawing;
using System.Windows.Forms;

namespace Cinet.Actualizador
{
    /// <summary>Muestra las novedades y lleva adelante la descarga.</summary>
    public sealed class FormActualizacion : Form
    {
        private readonly ServicioActualizacion _servicio;
        private readonly Manifiesto _manifiesto;
        private readonly OpcionesActualizador _op;
        private readonly CancellationTokenSource _cts = new();
        private readonly Label _estado;
        private readonly ProgressBar _barra;
        private readonly Button _actualizar;
        private readonly Button _despues;
        private bool _ocupado;
        private bool _aplicando;

        private FormActualizacion(ServicioActualizacion servicio, Manifiesto manifiesto, OpcionesActualizador op)
        {
            _servicio = servicio;
            _manifiesto = manifiesto;
            _op = op;

            Text = $"Actualización de {op.NombreApp}";
            Font = new Font("Segoe UI", 9F);
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(460, 340);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = MinimizeBox = false;
            BackColor = Color.FromArgb(244, 246, 249);

            var celeste = Color.FromArgb(0, 162, 232);
            var titulo = new Label
            {
                Text = $"Hay una versión nueva: {manifiesto.Version}",
                Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
                ForeColor = celeste,
                Location = new Point(18, 14),
                AutoSize = true
            };
            var actual = new Label { Text = $"Versión instalada: {op.VersionActual.ToString(3)}", Location = new Point(20, 44), AutoSize = true, ForeColor = Color.Gray };
            var novedades = new TextBox
            {
                Text = manifiesto.Novedades.ReplaceLineEndings(Environment.NewLine),
                Location = new Point(20, 70),
                Size = new Size(420, 170),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                TabStop = false
            };
            _estado = new Label
            {
                Text = manifiesto.Obligatoria ? "Esta actualización es obligatoria." : "",
                Location = new Point(20, 248),
                Size = new Size(420, 18)
            };
            _barra = new ProgressBar { Location = new Point(20, 268), Size = new Size(420, 14), Visible = false };
            _actualizar = new Button
            {
                Text = "Actualizar ahora",
                Location = new Point(300, 294),
                Size = new Size(140, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = celeste,
                ForeColor = Color.White
            };
            _actualizar.FlatAppearance.BorderSize = 0;
            _actualizar.Click += async (_, _) => await ActualizarAsync();
            _despues = new Button { Text = "Más tarde", Location = new Point(190, 294), Size = new Size(100, 32), Visible = !manifiesto.Obligatoria };
            _despues.Click += (_, _) => Close();

            Controls.AddRange(new Control[] { titulo, actual, novedades, _estado, _barra, _despues, _actualizar });
            AcceptButton = _actualizar;
        }

        /// <summary>
        /// Busca una versión nueva y, si hay, la ofrece. Si se actualiza, este proceso termina y no vuelve.
        /// </summary>
        public static async Task VerificarAsync(IWin32Window? owner, OpcionesActualizador op)
        {
            if (!ServicioActualizacion.EsEjecutableUnico) return;

            var servicio = new ServicioActualizacion(op);
            Manifiesto? m = await servicio.BuscarAsync();
            if (m == null) return;

            op.Log($"[UPDATE] Versión nueva disponible: {m.Version} (instalada: {op.VersionActual.ToString(3)}).");
            using var form = new FormActualizacion(servicio, m, op);
            form.ShowDialog(owner);
        }

        private async Task ActualizarAsync()
        {
            _ocupado = true;
            _actualizar.Enabled = false;
            _despues.Text = "Cancelar";
            _despues.Visible = true;
            _barra.Style = ProgressBarStyle.Continuous;
            _barra.Value = 0;
            _barra.Visible = true;
            _estado.ForeColor = SystemColors.ControlText;
            try
            {
                var progreso = new Progress<int>(p => { _barra.Value = p; _estado.Text = $"Descargando... {p}%"; });
                await _servicio.DescargarAsync(_manifiesto, progreso, _cts.Token);

                // Windows puede tardar bastante en abrir un .exe recién bajado (el antivirus lo revisa entero):
                // se hace en segundo plano para que esta ventana no quede "No responde".
                _aplicando = true;
                _despues.Enabled = false;
                _barra.Style = ProgressBarStyle.Marquee;
                _estado.Text = "Abriendo la versión nueva. Puede tardar unos segundos...";
                await Task.Run(_servicio.Aplicar);
                Environment.Exit(0);
            }
            catch (OperationCanceledException)
            {
                _ocupado = false;
                Close();
            }
            catch (ActualizacionException ex)
            {
                // Aun si es obligatoria se deja seguir: una actualización fallida no debe impedir trabajar.
                _ocupado = _aplicando = false;
                try { _op.AlFallar?.Invoke(ex); }
                catch (Exception error) { _op.Log($"[UPDATE] Falló el aviso de actualización fallida: {error.Message}"); }
                _barra.Style = ProgressBarStyle.Continuous;
                _barra.Visible = false;
                _estado.Text = "No se pudo actualizar.";
                _estado.ForeColor = Color.Firebrick;
                _actualizar.Text = "Reintentar";
                _actualizar.Enabled = _despues.Enabled = true;
                _despues.Text = "Seguir así";
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_aplicando)
            {
                // El .exe ya se está reemplazando: no se puede interrumpir.
                e.Cancel = true;
            }
            else if (_ocupado)
            {
                // Durante la descarga, cerrar equivale a cancelar; el form se cierra cuando termina de limpiar.
                _cts.Cancel();
                e.Cancel = true;
            }
            base.OnFormClosing(e);
        }
    }
}
