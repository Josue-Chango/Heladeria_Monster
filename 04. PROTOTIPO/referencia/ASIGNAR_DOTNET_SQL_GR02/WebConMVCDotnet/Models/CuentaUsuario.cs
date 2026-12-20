using System;

namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Estado de la CUENTA de usuario de un empleado (tabla XEUSU_USUAR).
    ///
    /// Port del CuentaUsuario.java. No expone la contraseña: solo el estado,
    /// la fecha de creación y el perfil vigente, para la pestaña «Cuenta de
    /// Usuario» del Tab Page de Empleados.
    /// </summary>
    public class CuentaUsuario
    {
        public string CodEstado { get; set; }
        public string DescEstado { get; set; }
        public DateTime? FechaCrea { get; set; }
        public string Login { get; set; }
        public string CodPerfil { get; set; }
        public string DescPerfil { get; set; }

        /// <summary>true si el estado de la cuenta permite iniciar sesión (ACTIVO).</summary>
        public bool Activa
        {
            get
            {
                return DescEstado != null
                    && DescEstado.Trim().ToUpperInvariant().Contains("ACTIV");
            }
        }
    }
}
