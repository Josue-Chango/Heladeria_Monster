using System;

namespace WebMonster.Models
{
    /// <summary>
    /// Cliente de la heladería (HECLI_CLIENTE).
    /// Foto es la ruta relativa de su fotografía de perfil bajo
    /// resources/ (ej.: fotos_clientes/FOTO_xxx.jpg); es opcional.
    /// </summary>
    public class Cliente
    {
        public long Codigo { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Correo { get; set; }
        public string Cedula { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string Foto { get; set; }

        public string NombreCompleto
        {
            get { return (Nombre + " " + Apellido).Trim(); }
        }
    }
}
