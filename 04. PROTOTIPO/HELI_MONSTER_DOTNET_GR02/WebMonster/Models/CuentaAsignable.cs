using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebMonster.Models
{
    /// <summary>Cuenta mostrable en las listas de la Asignación de Perfiles.</summary>
    public class CuentaAsignable
    {
        public string ClaveUsuario { get; set; }
        public long CodCuenta { get; set; }
        public long CodCliente { get; set; }
        public string NombreCompleto { get; set; }
        public string Estado { get; set; }
        public string PerfilActual { get; set; }
    }
}
