using System;
using System.Collections.Generic;
using System.Web.Mvc;
using WebConMVCDotnet.Models;

namespace WebConMVCDotnet.App_Start
{
    /// <summary>
    /// Control de acceso por opciones del Menú Dinámico.
    ///
    /// Los módulos del aplicativo están ligados a una opción del menú
    /// (XEOPC_OPCIO) a través de EnlacesMenu. Con este atributo cada controlador
    /// verifica, en cada petición, que el usuario en sesión tenga la opción
    /// asignada a su perfil (permisos vigentes en XEOXP_OPCPE): así un rol solo
    /// puede usar los módulos que el administrador le haya dado.
    ///
    /// Si la base no responde se deniega el acceso por precaución
    /// (fail-closed). Port del PermisosMenu.java del aplicativo Java.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class PermisoMenuAttribute : ActionFilterAttribute
    {
        /// <summary>Atributo de sesión con los códigos permitidos al usuario (HashSet&lt;string&gt;).</summary>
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
        /// Indica si el usuario en sesión tiene la opción de menú asignada a
        /// alguno de sus perfiles activos.
        ///
        /// Los permisos se leen de la instantánea guardada en la sesión al
        /// iniciar sesión (atributo «PermisosMenu»). Si la sesión no la tiene
        /// (sesiones abiertas antes de este módulo) se consulta la base; si la
        /// base no responde se deniega por precaución (fail-closed). Los
        /// cambios de permisos del administrador se aplican cuando los usuarios
        /// vuelven a iniciar sesión.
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
            if (contexto == null || contexto.Session == null || contexto.Session["Usuario"] == null)
            {
                return false;
            }
            Usuario usuario = contexto.Session["Usuario"] as Usuario;
            if (usuario == null || usuario.Perfiles == null || usuario.Perfiles.Count == 0)
            {
                return false;
            }

            object instantanea = contexto.Session[AtributoPermisos];
            HashSet<string> permisos = instantanea as HashSet<string>;
            if (permisos != null)
            {
                return permisos.Contains(codigoOpcion);
            }

            // Sesiones abiertas antes de este módulo: consultar la base.
            try
            {
                MenuRepository menus = new MenuRepository();
                foreach (Perfil perfil in usuario.Perfiles)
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
            if (contexto == null || contexto.Session == null || contexto.Session["Usuario"] == null)
            {
                return false;
            }
            Usuario usuario = contexto.Session["Usuario"] as Usuario;
            if (usuario == null || usuario.Perfiles == null || usuario.Perfiles.Count == 0)
            {
                return false;
            }

            object instantanea = contexto.Session[AtributoPermisos];
            HashSet<string> permisos = instantanea as HashSet<string>;
            if (permisos != null)
            {
                return permisos.Contains(codigoOpcion);
            }

            // Sesiones abiertas antes de este módulo: consultar la base.
            try
            {
                MenuRepository menus = new MenuRepository();
                foreach (Perfil perfil in usuario.Perfiles)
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
