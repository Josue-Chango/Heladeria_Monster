using System.Web.Mvc;
using WebMonster.App_Start;

namespace WebMonster.Controllers
{
    /// <summary>
    /// CRUD de EXTRAS (HEEXT_EXTRA): opción de menú 006 del Catálogo.
    /// Complementos del pedido: Queso, Pasas, Grageas, Galletas...
    /// </summary>
    [PermisoMenu("006")]
    public class ExtraController : CatalogoControllerBase
    {
        protected override string Tipo { get { return "EXT"; } }
        protected override string NombreEntidad { get { return "Extra"; } }
    }
}
