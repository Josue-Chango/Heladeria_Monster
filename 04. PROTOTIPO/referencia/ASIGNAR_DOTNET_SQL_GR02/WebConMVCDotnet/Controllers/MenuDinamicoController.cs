using System;
using System.Collections.Generic;
using System.Web.Mvc;
using WebConMVCDotnet.App_Start;
using WebConMVCDotnet.Models;

namespace WebConMVCDotnet.Controllers
{
    /// <summary>
    /// Menú Dinámico (Seguridad).
    ///
    /// Port del MenuDinamicoController (Servlet) del aplicativo Java, que a su
    /// vez es el port del módulo de Menú Dinámico del aplicativo .NET original
    /// (Monster University): pantalla de administración donde se elige un
    /// perfil y se marcan con interruptores las opciones del sistema que ese
    /// perfil puede ver, guardando los cambios en XEOXP_OPCPE (asignación con
    /// fechas, retiro lógico).
    ///
    /// Acciones GET:
    ///  - Index: pantalla de permisos con el combo de perfiles.
    ///  - ObtenerArbol: JSON con el árbol Sistema -> Opción y la bandera
    ///    «asignado» del perfil indicado (para dibujar los acordeones con AJAX).
    ///  - Menu: menú del usuario en sesión (accesos permitidos).
    ///  - EnDesarrollo: pantalla para opciones sin módulo todavía.
    ///
    /// Acción POST GuardarPermisos: guarda la selección del árbol con
    /// [ValidateAntiForgeryToken] (equivalente al token menuDinamicoCsrf de Java).
    /// </summary>
    [FiltroAutenticacion]
    public class MenuDinamicoController : Controller
    {
        /** Opción del Menú Dinámico que autoriza administrar los permisos. */
        private const string OpcionMenu = "003";

        private readonly PerfilRepository perfiles = new PerfilRepository();
        private readonly MenuRepository menus = new MenuRepository();

        [HttpGet]
        [PermisoMenu(OpcionMenu)]
        public ActionResult Index()
        {
            try
            {
                ViewBag.Perfiles = perfiles.Listar();
                ViewBag.DatosNoDisponibles = false;
            }
            catch (Exception)
            {
                ViewBag.Perfiles = null;
                ViewBag.DatosNoDisponibles = true;
                ViewBag.MensajeError = "No se pudieron cargar los perfiles. Revise SQL Server, "
                    + "la cadena de conexión en Web.config y las tablas de Seguridad.";
            }
            // La pantalla de permisos es la vista Gestionar (port de menu_dinamico.jsp).
            return View("Gestionar");
        }

        /// <summary>
        /// Devuelve en JSON el árbol Sistema -> Opción del perfil indicado,
        /// igual que la acción accion=obtenerArbol del proyecto Java.
        /// </summary>
        [HttpGet]
        [PermisoMenu(OpcionMenu)]
        public JsonResult ObtenerArbol(string idPerfil)
        {
            string clavePerfil = Normalizar(idPerfil);
            if (clavePerfil.Length == 0)
            {
                Response.StatusCode = 400;
                Response.TrySkipIisCustomErrors = true;
                return Json(new { error = "Debe seleccionar un perfil." }, JsonRequestBehavior.AllowGet);
            }

            try
            {
                List<SistemaMenu> arbol = menus.ObtenerArbol(clavePerfil);
                List<object> datos = new List<object>();
                foreach (SistemaMenu sistema in arbol)
                {
                    List<object> opciones = new List<object>();
                    foreach (OpcionMenu opcion in sistema.Opciones)
                    {
                        opciones.Add(new
                        {
                            codigo = opcion.CodOpcion,
                            nombre = opcion.NombreOpcion,
                            asignado = opcion.Asignado,
                            enlace = opcion.Enlace
                        });
                    }
                    datos.Add(new
                    {
                        codigo = sistema.CodSistema,
                        nombre = sistema.NombreSistema,
                        opciones = opciones
                    });
                }
                return Json(datos, JsonRequestBehavior.AllowGet);
            }
            catch (Exception)
            {
                Response.StatusCode = 503;
                Response.TrySkipIisCustomErrors = true;
                return Json(new
                {
                    error = "No se pudieron cargar las opciones. Revise SQL Server y las tablas de Seguridad."
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// Guarda los permisos del perfil: «codigos» llega como una sola cadena
        /// por comas con las opciones marcadas, igual que accion=guardarPermisos
        /// del proyecto Java.
        /// </summary>
        [HttpPost]
        [PermisoMenu(OpcionMenu)]
        [ValidateAntiForgeryToken]
        public JsonResult GuardarPermisos(string idPerfil, string codigos)
        {
            string clavePerfil = Normalizar(idPerfil);
            List<string> seleccionados = Partir(codigos);

            try
            {
                bool exito = menus.GuardarPermisos(clavePerfil, seleccionados);
                return exito
                    ? Json(new
                    {
                        success = true,
                        message = "Permisos actualizados correctamente. "
                            + "El menú se refleja al recargar las páginas."
                    })
                    : Json(new
                    {
                        success = false,
                        message = "No se pudieron guardar los permisos."
                    });
            }
            catch (Exception)
            {
                return Json(new
                {
                    success = false,
                    message = "No se pudieron guardar los cambios. "
                        + "Revise SQL Server y las tablas de Seguridad."
                });
            }
        }

        /// <summary>
        /// Página del menú dinámico del usuario (port del menu_principal.jsp):
        /// carga los sistemas y opciones permitidos al usuario en sesión y los
        /// entrega a la vista para pintar los accesos.
        /// </summary>
        [HttpGet]
        public ActionResult Menu()
        {
            try
            {
                HashSet<string> codigos = new HashSet<string>(StringComparer.Ordinal);
                Usuario usuario = Session["Usuario"] as Usuario;
                if (usuario != null && usuario.Perfiles != null)
                {
                    MenuRepository repositorio = new MenuRepository();
                    foreach (Perfil perfil in usuario.Perfiles)
                    {
                        if (perfil.CodPerfil != null)
                        {
                            codigos.UnionWith(repositorio.CodigosDePerfil(perfil.CodPerfil));
                        }
                    }
                }
                ViewBag.SistemasMenu = new MenuRepository().MenuDeUsuario(codigos);
                ViewBag.DatosNoDisponibles = false;
            }
            catch (Exception)
            {
                ViewBag.SistemasMenu = null;
                ViewBag.DatosNoDisponibles = true;
                ViewBag.MensajeError = "No se pudo cargar el menú. Revise SQL Server, "
                    + "la cadena de conexión en Web.config y las tablas de Seguridad.";
            }
            ViewBag.SinPermiso = Request.QueryString["sinPermiso"] == "1";
            // La página del menú del usuario es la vista MenuUsuario (port de menu_principal.jsp).
            return View("MenuUsuario");
        }

        /// <summary>
        /// Pantalla para las opciones de menú que todavía no tienen módulo,
        /// igual que en_desarrollo.jsp del proyecto Java.
        /// </summary>
        [HttpGet]
        public ActionResult EnDesarrollo(string modulo)
        {
            ViewBag.Modulo = string.IsNullOrWhiteSpace(modulo) ? "Módulo" : modulo.Trim();
            return View();
        }

        /// <summary>Separa los códigos enviados en una sola cadena por comas.</summary>
        private static List<string> Partir(string cadena)
        {
            List<string> codigos = new List<string>();
            if (cadena == null || cadena.Trim().Length == 0)
            {
                return codigos;
            }
            foreach (string codigo in cadena.Split(','))
            {
                if (codigo.Trim().Length > 0)
                {
                    codigos.Add(codigo.Trim());
                }
            }
            return codigos;
        }

        private static string Normalizar(string valor)
        {
            return valor == null ? "" : valor.Trim();
        }
    }
}
