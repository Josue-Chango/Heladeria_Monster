using System.Collections.Generic;

namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Modelo del apartado SISTEMA del menú dinámico (tabla XESIS_SISTE).
    ///
    /// Cada sistema agrupa varias opciones de menú (XEOPC_OPCIO). Es el port
    /// del SistemaMenu.java del módulo de Menú Dinámico en Java: un sistema se
    /// dibuja como un grupo (acordeón / menú desplegable) y sus opciones como
    /// entradas del menú.
    /// </summary>
    public class SistemaMenu
    {
        public string CodSistema { get; set; }
        public string NombreSistema { get; set; }
        public List<OpcionMenu> Opciones { get; set; }

        public SistemaMenu()
        {
            Opciones = new List<OpcionMenu>();
        }

        public SistemaMenu(string codSistema, string nombreSistema) : this()
        {
            CodSistema = codSistema;
            NombreSistema = nombreSistema;
        }

        /// <summary>Indica si el sistema tiene al menos una opción cargada.</summary>
        public bool TieneOpciones()
        {
            return Opciones != null && Opciones.Count > 0;
        }
    }
}
