using System;
using System.Web.Mvc;
using System.Web.Routing;

namespace WebMonster.App_Start
{
    /// <summary>
    /// Filtro que protege las páginas privadas del aplicativo: si no existe
    /// una cuenta de Cliente/Empleado en la sesión (CU-001, RF-HEL-034),
    /// redirige al inicio de sesión y deshabilita la caché del navegador.
    /// </summary>
    public class FiltroAutenticacionAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var sesion = filterContext.HttpContext.Session;
            if (sesion == null || sesion["Cuenta"] == null)
            {
                filterContext.Result = new RedirectResult("~/Account/Index");
                return;
            }

            filterContext.HttpContext.Response.Cache.SetNoStore();
            filterContext.HttpContext.Response.Cache.SetCacheability(System.Web.HttpCacheability.NoCache);
        }
    }
}
