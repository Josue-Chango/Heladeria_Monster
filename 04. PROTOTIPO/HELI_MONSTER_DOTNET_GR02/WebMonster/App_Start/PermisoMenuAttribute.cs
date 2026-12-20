using System;
using System.Collections.Generic;
using System.Web.Mvc;
using WebMonster.Models;

namespace WebMonster.App_Start
{
    /// <summary>
    /// Control de acceso por opciones del Menú Dinámico.
    ///
    /// Los módulos del aplicativo están ligados a una opción del menú
    /// (XEOPC_OPCIO) a través de EnlacesMenu. Con este atributo cada
    /// controlador verifica, en cada petición, que la cuenta en sesión tenga
    /// la opción asignada a su perfil (permisos vigentes en XEOXP_OPCPE):
    /// así un rol solo puede usar los módulos que el administrador le haya
    /// dado. Si la base no responde se deniega el acceso por precaución
    /// (fail-closed).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class PermisoMenuAttribute : ActionFilterAttribute
    {
        /// <summary>Atributo de sesión con los códigos permitidos (HashSet&lt;string&gt;).</summary>
        public const string AtributoPermisos = "PermisosMenu";

        /// <summary>Código XEOPC_CODIGO de la opción que autoriza la acción.</summary>
        private readonly string codigoOpcion;

        public PermisoMenuAttribute(string codigoOpcion)
        {
            this.codigoOpcion = codigoOpcion;
        }

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (TienePermiso(filterContext.HttpContext, codigoOpcion))
            {
                return;
            }

            filterContext.Result = new RedirectResult("~/MenuDinamico/Menu?sinPermiso=1");
        }

        /// <summary>
        /// Indica si la cuenta en sesión tiene la opción de menú asignada a
        /// alguno de sus perfiles activos. Los permisos se leen de la
        /// instantánea guardada en la sesión al iniciar sesión; si no existe
        /// se consulta la base; si la base no responde se deniega
        /// (fail-closed).
        /// </summary>
        public static bool Puede(ControllerBase controller, string codigoOpcion)
        {
            return TienePermiso(controller.ControllerContext.HttpContext, codigoOpcion);
        }

        private static bool TienePermiso(System.Web.HttpContextBase contexto, string codigoOpcion)
        {
            if (string.IsNullOrEmpty(codigoOpcion))
            {
                return false;
            }
            if (contexto == null || contexto.Session == null || contexto.Session["Cuenta"] == null)
            {
                return false;
            }
            CuentaAutenticada cuenta = contexto.Session["Cuenta"] as CuentaAutenticada;
            if (cuenta == null || cuenta.Perfiles == null || cuenta.Perfiles.Count == 0)
            {
                return false;
            }

            object instantanea = contexto.Session[AtributoPermisos];
            HashSet<string> permisos = instantanea as HashSet<string>;
            if (permisos != null)
            {
                return permisos.Contains(codigoOpcion);
            }

            // Sesiones abiertas antes del cálculo de la instantánea:
            // consultar la base.
            try
            {
                MenuRepository menus = new MenuRepository();
                foreach (Perfil perfil in cuenta.Perfiles)
                {
                    if (perfil.CodPerfil != null
                        && menus.CodigosDePerfil(perfil.CodPerfil).Contains(codigoOpcion))
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool TienePermiso(System.Web.HttpContext contexto)
        {
            if (string.IsNullOrEmpty(codigoOpcion))
            {
                return false;
            }
            if (contexto == null || contexto.Session == null || contexto.Session["Cuenta"] == null)
            {
                return false;
            }
            CuentaAutenticada cuenta = contexto.Session["Cuenta"] as CuentaAutenticada;
            if (cuenta == null || cuenta.Perfiles == null || cuenta.Perfiles.Count == 0)
            {
                return false;
            }

            object instantanea = contexto.Session[AtributoPermisos];
            HashSet<string> permisos = instantanea as HashSet<string>;
            if (permisos != null)
            {
                return permisos.Contains(codigoOpcion);
            }

            try
            {
                MenuRepository menus = new MenuRepository();
                foreach (Perfil perfil in cuenta.Perfiles)
                {
                    if (perfil.CodPerfil != null
                        && menus.CodigosDePerfil(perfil.CodPerfil).Contains(codigoOpcion))
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
