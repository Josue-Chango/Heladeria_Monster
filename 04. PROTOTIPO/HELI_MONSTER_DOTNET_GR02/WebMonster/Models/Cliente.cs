using System;

namespace WebMonster.Models
{
    /// <summary>Cliente de la heladería (HECLI_CLIENTE).</summary>
    public class Cliente
    {
        public long Codigo { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Correo { get; set; }
        public string Cedula { get; set; }
        public DateTime FechaRegistro { get; set; }

        public string NombreCompleto
        {
            get { return (Nombre + " " + Apellido).Trim(); }
        }
    }
}
