using System.Web.Mvc;
using WebMonster.App_Start;

namespace WebMonster.Controllers
{
    /// <summary>
    /// CRUD de HELADOS (HEHEL_HELADO): opción de menú 004 del Catálogo.
    /// Sabor del pedido: Chicle, Menta, Vainilla, Almendras...
    /// </summary>
    [PermisoMenu("004")]
    public class HeladoController : CatalogoControllerBase
    {
        protected override string Tipo { get { return "HEL"; } }
        protected override string NombreEntidad { get { return "Helado"; } }
    }
}
