namespace CinetCore.Models
{
    /// <summary>Una fila de GET api/sucursales/{empresa} de la API CinetCore.</summary>
    public class SucursalDto
    {
        public string? Caja { get; set; }
        public string Sucursal { get; set; } = string.Empty;
        public string Local { get; set; } = string.Empty;
    }
}
