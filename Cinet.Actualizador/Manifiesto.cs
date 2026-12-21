namespace Cinet.Actualizador
{
    /// <summary>Contenido de version.json, publicado junto al .exe en cada release.</summary>
    public sealed class Manifiesto
    {
        public string Version { get; set; } = "";
        /// <summary>URL del .exe, absoluta o relativa a la de version.json.</summary>
        public string Url { get; set; } = "";
        public string Sha256 { get; set; } = "";
        /// <summary>Si es true no se ofrece "Más tarde".</summary>
        public bool Obligatoria { get; set; }
        public string Novedades { get; set; } = "";
    }

    public sealed class OpcionesActualizador
    {
        public required string NombreApp { get; init; }
        public required string UrlManifiesto { get; init; }
        public required Version VersionActual { get; init; }
        /// <summary>Argumento con el que se inicia la versión nueva.</summary>
        public string ArgumentoReinicio { get; init; } = "--updated";
        /// <summary>Archivos de un sistema de actualización anterior que se borran al iniciar, relativos a la carpeta del .exe.</summary>
        public IReadOnlyList<string> ArchivosObsoletos { get; init; } = Array.Empty<string>();
        public Action<string> Log { get; init; } = _ => { };
        /// <summary>Se llama cuando una actualización falla (además de avisarle al usuario), por ejemplo para reportarlo.</summary>
        public Action<ActualizacionException>? AlFallar { get; init; }
    }

    /// <summary>Error con un mensaje apto para mostrarle al usuario.</summary>
    public sealed class ActualizacionException : Exception
    {
        public ActualizacionException(string mensaje, Exception? inner = null) : base(mensaje, inner) { }
    }
}
