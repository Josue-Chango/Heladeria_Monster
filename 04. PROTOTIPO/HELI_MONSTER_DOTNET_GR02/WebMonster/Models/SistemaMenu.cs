using System.Collections.Generic;

namespace WebMonster.Models
{
    /// <summary>
    /// Sistema (pestaña) del Menú Dinámico con sus opciones (XESIS_SISTE).
    /// </summary>
    public class SistemaMenu
    {
        public string CodSistema { get; private set; }
        public string NombreSistema { get; private set; }
        public List<OpcionMenu> Opciones { get; set; }

        public SistemaMenu(string codSistema, string nombreSistema)
        {
            CodSistema = codSistema;
            NombreSistema = nombreSistema;
            Opciones = new List<OpcionMenu>();
        }
    }
}
