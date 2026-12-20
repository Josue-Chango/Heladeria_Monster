using System.Web.Mvc;
using WebMonster.App_Start;

namespace WebMonster.Controllers
{
    /// <summary>
    /// CRUD de CONOS (HECON_CONO): opción de menú 005 del Catálogo.
    /// Sabor del cono: Vainilla, Chocolate, Mixto...
    /// </summary>
    [PermisoMenu("005")]
    public class ConoController : CatalogoControllerBase
    {
        protected override string Tipo { get { return "CON"; } }
        protected override string NombreEntidad { get { return "Cono"; } }
    }
}
