namespace WebMonster.Models
{
    /// <summary>Cliente listado con conteo de pedidos y cuentas.</summary>
    public class ClienteListado
    {
        public long Codigo { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Correo { get; set; }
        public string Cedula { get; set; }
        public System.DateTime FechaRegistro { get; set; }
        public int Pedidos { get; set; }
        public int Cuentas { get; set; }

        public string NombreCompleto
        {
            get { return (Nombre + " " + Apellido).Trim(); }
        }
    }
}
