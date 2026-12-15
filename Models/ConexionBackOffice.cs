namespace CinetCore.Models
{
    public class ConexionBackOffice
    {
        /// <summary>DataSource completo: "host,puerto".</summary>
        public string Servidor { get; set; }
        public string Database { get; set; }
        public string Usuario { get; set; }
        public string Password { get; set; }
    }
}
