using System.Collections.Generic;

namespace WebMonster.Models
{
    /// <summary>
    /// Estado de la cuenta autenticada en la sesión (CU-001). Se guarda en
    /// Session["Cuenta"] y nunca contiene la contraseña ni su hash.
    /// </summary>
    public class CuentaAutenticada
    {
        /// <summary>Identificador de la cuenta (HECUE_CODIGO).</summary>
        public long CodCuenta { get; set; }

        /// <summary>Usuario de acceso (HECUE_USUARI).</summary>
        public string Usuario { get; set; }

        /// <summary>Identificador del cliente vinculado (HECLI_CODIGO).</summary>
        public long CodCliente { get; set; }

        /// <summary>Nombre y apellido del cliente vinculado.</summary>
        public string NombreCompleto { get; set; }

        /// <summary>¿La cuenta está activa?</summary>
        public bool Activo { get; set; }

        /// <summary>Perfiles activos de la cuenta (XEUXP_USUPE → XEPER_PERFI).</summary>
        public List<Perfil> Perfiles { get; set; }

        public string Nombre()
        {
            return string.IsNullOrWhiteSpace(NombreCompleto) ? Usuario : NombreCompleto;
        }
    }
}
