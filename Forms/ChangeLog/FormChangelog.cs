using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;


namespace CinetCore
{
    public partial class FormChangelog : Form
    {
        // repo\changelog.txt va embebido en el .exe (ver CinetCore.csproj). Antes se bajaba del repo
        // viejo por internet: sin conexión no se veía nada y podía no coincidir con la versión instalada.
        private const string Recurso = "CinetCore.changelog.txt";

        public FormChangelog()
        {
            InitializeComponent();
            CinetCore.Utils.UIHelper.ApplyModernTheme(this);
            txtChangelog.Text = LeerChangelog();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Al recibir el foco el TextBox selecciona todo el texto: se deja el cursor al principio.
            txtChangelog.Select(0, 0);
            txtChangelog.ScrollToCaret();
        }

        private static string LeerChangelog()
        {
            using Stream? recurso = Assembly.GetExecutingAssembly().GetManifestResourceStream(Recurso);
            if (recurso == null)
                return "No hay novedades para mostrar.";

            using var lector = new StreamReader(recurso);
            string contenido = lector.ReadToEnd().Trim();
            return contenido.Length == 0
                ? "No hay novedades para mostrar."
                : contenido.ReplaceLineEndings(Environment.NewLine);
        }
    }

}
