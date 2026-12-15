using CinetCore.Infrastructure;
using CinetCore.Utils;
using CinetCore.Data;
using CinetCore.Models;
using CinetCore.Services.Usuarios;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CinetCore.Forms.Usuarios
{
    public partial class FormConexionRemota : Form
    {
        public FormConexionRemota()
        {
            InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);
        }
        private void btnConectar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtIp.Text))
            {
                CinetCore.Utils.Alert.Show("Ingrese una IP");
                return;
            }

            if (!ServidorHelper.TryArmarDataSource(txtIp.Text, txtPuerto.Text, out string servidor, out string error))
            {
                CinetCore.Utils.Alert.Show(error);
                return;
            }

            var dataAccess = CinetCore.Infrastructure.AppDI.GetService<CinetCore.Data.DataAccess>();
            string? password = dataAccess.GetSetting("BackOfficePassword");
            if (string.IsNullOrWhiteSpace(password))
            {
                CinetCore.Utils.Alert.Show("No se encontró la configuración 'BackOfficePassword' en dbconfig.ini.");
                return;
            }

            var config = new ConexionBackOffice
            {
                Servidor = servidor,
                Database = "BackOffice",
                Usuario = "sa",
                Password = password
            };

            var service = new BackOfficeService(dataAccess);

            try
            {
                var resultados = service.EjecutarConsultaUsuarios(config);

                var frm = new FormResultadosBackOffice(resultados);
                frm.Show();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                CinetCore.Utils.Alert.Show(
                    UserMessageHelper.GetFriendlyMessage("al conectarse al Backoffice remoto o ejecutar la consulta de usuarios", ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
    }
}
