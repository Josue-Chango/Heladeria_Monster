namespace WebMonster.Models
{
    /// <summary>Perfil de seguridad (XEPER_PERFI).</summary>
    public class Perfil
    {
        public string CodPerfil { get; set; }
        public string DescPerfil { get; set; }
        public string ObservacionesPerfil { get; set; }

        public Perfil()
        {
        }

        public Perfil(string codPerfil, string descPerfil)
        {
            CodPerfil = codPerfil;
            DescPerfil = descPerfil;
        }
    }
}
