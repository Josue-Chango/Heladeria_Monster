namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Modelo de una OPCION del menú dinámico (tabla XEOPC_OPCIO).
    ///
    /// Es el port del OpcionMenu.java del módulo de Menú Dinámico en Java:
    /// la bandera «Asignado» indica si el perfil (o el usuario en sesión)
    /// tiene la opción activa, y «Enlace» es la ruta del aplicativo a la que
    /// lleva la opción cuando se dibuja en la barra de menú.
    /// </summary>
    public class OpcionMenu
    {
        public string CodOpcion { get; set; }
        public string CodSistema { get; set; }
        public string NombreOpcion { get; set; }

        /** Sección de la pestaña (Ej.: «Procesos»); vacía si va suelta. */
        public string Seccion { get; set; }

        /// <summary>true si el perfil consultado tiene la opción asignada y vigente.</summary>
        public bool Asignado { get; set; }

        /// <summary>Ruta interna del aplicativo; null cuando la opción no tiene módulo.</summary>
        public string Enlace { get; set; }

        public OpcionMenu()
        {
            Seccion = "";
        }

        public OpcionMenu(string codOpcion, string codSistema, string nombreOpcion) : this()
        {
            CodOpcion = codOpcion;
            CodSistema = codSistema;
            NombreOpcion = nombreOpcion;
        }

        public string SeccionTexto
        {
            get { return Seccion ?? ""; }
        }

        /// <summary>Indica si la opción lleva a un módulo real del aplicativo.</summary>
        public bool TieneEnlace()
        {
            return Enlace != null && Enlace.Trim().Length > 0;
        }
    }
}
