namespace CinetCore.Forms.Usuarios
{
    partial class FormConexionRemota
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormConexionRemota));
            txtIp = new TextBox();
            txtPuerto = new TextBox();
            lblIp = new Label();
            lblPuerto = new Label();
            btnConectar = new Button();
            SuspendLayout();
            // 
            // txtIp
            // 
            txtIp.Location = new Point(40, 92);
            txtIp.Name = "txtIp";
            txtIp.Size = new Size(130, 23);
            txtIp.TabIndex = 0;
            // 
            // txtPuerto
            // 
            txtPuerto.Location = new Point(176, 92);
            txtPuerto.MaxLength = 5;
            txtPuerto.Name = "txtPuerto";
            txtPuerto.Size = new Size(56, 23);
            txtPuerto.TabIndex = 1;
            txtPuerto.Text = "1433";
            // 
            // lblIp
            // 
            lblIp.AutoSize = true;
            lblIp.Location = new Point(40, 74);
            lblIp.Name = "lblIp";
            lblIp.Size = new Size(42, 15);
            lblIp.TabIndex = 3;
            lblIp.Text = "IP";
            // 
            // lblPuerto
            // 
            lblPuerto.AutoSize = true;
            lblPuerto.Location = new Point(176, 74);
            lblPuerto.Name = "lblPuerto";
            lblPuerto.Size = new Size(42, 15);
            lblPuerto.TabIndex = 4;
            lblPuerto.Text = "Puerto";
            // 
            // btnConectar
            // 
            btnConectar.Location = new Point(96, 121);
            btnConectar.Name = "btnConectar";
            btnConectar.Size = new Size(75, 23);
            btnConectar.TabIndex = 2;
            btnConectar.Text = "Conectar";
            btnConectar.UseVisualStyleBackColor = true;
            btnConectar.Click += btnConectar_Click;
            // 
            // FormConexionRemota
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = SystemColors.ActiveCaption;
            ClientSize = new Size(272, 277);
            Controls.Add(btnConectar);
            Controls.Add(lblPuerto);
            Controls.Add(lblIp);
            Controls.Add(txtPuerto);
            Controls.Add(txtIp);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "FormConexionRemota";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Conexion a BackOffice";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TextBox txtIp;
        private TextBox txtPuerto;
        private Label lblIp;
        private Label lblPuerto;
        private Button btnConectar;
    }
}