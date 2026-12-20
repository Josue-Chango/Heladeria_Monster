namespace WebMonster.Models
{
    /// <summary>Cuenta listada con su cliente y perfil vigente.</summary>
    public class CuentaListada
    {
        public long CodCuenta { get; set; }
        public string Usuario { get; set; }
        public bool Activo { get; set; }
        public long CodCliente { get; set; }
        public string NombreCompleto { get; set; }
        public string Correo { get; set; }
        public string PerfilActual { get; set; }
    }
}
