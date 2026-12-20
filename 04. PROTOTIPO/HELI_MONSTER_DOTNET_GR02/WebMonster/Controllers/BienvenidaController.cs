using System;
using System.Collections.Generic;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// Página de bienvenida del aplicativo (menú dinámico: opción 001).
    /// Muestra accesos directos a los módulos permitidos a la cuenta en
    /// sesión, según los perfiles activos.
    /// </summary>
    [FiltroAutenticacion]
    public class BienvenidaController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            ViewBag.NombreCuenta = NombreCuenta();
            ViewBag.Perfiles = PerfilesCuenta();

            // Accesos directos que el perfil permite ver en el menú
            // dinámico; las opciones sin módulo todavía se dibujan como
            // "en desarrollo".
            List<OpcionMenu> accesos = new List<OpcionMenu>();
            try
            {
                HashSet<string> permisos = Session[PermisoMenuAttribute.AtributoPermisos] as HashSet<string>;
                if (permisos == null)
                {
                    permisos = new HashSet<string>(StringComparer.Ordinal);
                    CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada;
                    if (cuenta != null && cuenta.Perfiles != null)
                    {
                        MenuRepository menus = new MenuRepository();
                        foreach (Perfil perfil in cuenta.Perfiles)
                        {
                            if (perfil.CodPerfil != null)
                            {
                                permisos.UnionWith(menus.CodigosDePerfil(perfil.CodPerfil));
                            }
                        }
                    }
                }

                List<SistemaMenu> arbol = new MenuRepository().ArbolDePermisos(permisos);
                foreach (SistemaMenu sistema in arbol)
                {
                    foreach (OpcionMenu opcion in sistema.Opciones)
                    {
                        if (opcion.Asignado)
                        {
                            accesos.Add(opcion);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Sin conexión la página de bienvenida igual se muestra;
                // solo no se dibujan los accesos.
            }
            ViewBag.Accesos = accesos;
            return View();
        }

        private static string NombreCuenta()
        {
            CuentaAutenticada cuenta = System.Web.HttpContext.Current.Session["Cuenta"] as CuentaAutenticada;
            return cuenta != null ? cuenta.Nombre() : "";
        }

        private static List<Perfil> PerfilesCuenta()
        {
            CuentaAutenticada cuenta = System.Web.HttpContext.Current.Session["Cuenta"] as CuentaAutenticada;
            return cuenta != null && cuenta.Perfiles != null ? cuenta.Perfiles : new List<Perfil>();
        }
    }
}
