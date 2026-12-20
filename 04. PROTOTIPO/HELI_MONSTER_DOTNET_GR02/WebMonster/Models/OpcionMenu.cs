namespace WebMonster.Models
{
    /// <summary>Opción del Menú Dinámico (XEOPC_OPCIO).</summary>
    public class OpcionMenu
    {
        public string CodOpcion { get; private set; }
        public string CodSistema { get; private set; }
        public string NombreOpcion { get; private set; }

        /// <summary>¿Está asignada al perfil que se está administrando?</summary>
        public bool Asignado { get; set; }

        /// <summary>Ruta interna del aplicativo, o null si es módulo futuro.</summary>
        public string Enlace { get; set; }

        /// <summary>Sección dentro de la pestaña (tablas básicas, procesos, reportes).</summary>
        public string SeccionTexto { get; set; }

        public OpcionMenu(string codOpcion, string codSistema, string nombreOpcion)
        {
            CodOpcion = codOpcion;
            CodSistema = codSistema;
            NombreOpcion = nombreOpcion;
        }

        public bool TieneEnlace()
        {
            return !string.IsNullOrEmpty(Enlace);
        }
    }
}
