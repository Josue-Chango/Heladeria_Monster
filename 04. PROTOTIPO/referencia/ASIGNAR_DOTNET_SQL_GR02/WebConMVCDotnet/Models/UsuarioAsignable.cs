namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Datos resumidos de un usuario para la pantalla de Asignación de Perfiles.
    /// Equivalente al UsuarioAsignable del proyecto Java (CRUD_conMVC_JAVA_GR02):
    /// la clave del usuario es XEUSU_PASWD (clave primaria de XEUSU_USUAR y
    /// llave de XEUXP_USUPE), no el código de empleado.
    /// </summary>
    public class UsuarioAsignable
    {
        /// <summary>Clave del usuario (XEUSU_PASWD), llave de XEUXP_USUPE.</summary>
        public string ClaveUsuario { get; set; }

        /// <summary>Código de la persona asociada (PEPER_CODIGO).</summary>
        public string CodigoPersona { get; set; }

        /// <summary>Nombre completo: nombres + apellidos de PEPER_PERSO.</summary>
        public string NombreCompleto { get; set; }

        /// <summary>Descripción del estado (XEEST_DESCRI): ACTIVO, INACTIVO, BLOQUEADO.</summary>
        public string Estado { get; set; }

        /// <summary>Descripción del perfil activo del usuario, o «Sin perfil».</summary>
        public string PerfilActual { get; set; }
    }
}
