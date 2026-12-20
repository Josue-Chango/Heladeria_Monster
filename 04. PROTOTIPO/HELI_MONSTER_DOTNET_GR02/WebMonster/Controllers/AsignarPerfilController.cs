using System;
using System.Collections.Generic;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// Asignación de Perfiles (Seguridad): opción de menú 008.
    ///
    /// Port del AsignarPerfilController (Servlet) del proyecto Java y del
    /// módulo del proyecto de referencia: pantalla con dos listas (cuentas
    /// asignadas y no asignadas al perfil seleccionado) que se mueven entre
    /// sí y se guardan con «Guardar Cambios». Las listas llegan por AJAX
    /// (JSON) con búsqueda y paginación.
    ///
    /// En este esquema la clave de la cuenta es HECUE_USUARI (llave de
    /// XEUXP_USUPE). Se conserva la política de acceso del resto del
    /// aplicativo: sesión iniciada por FiltroAutenticacion y protección
    /// contra envíos desde otros sitios con [ValidateAntiForgeryToken].
    /// </summary>
    [FiltroAutenticacion]
    [PermisoMenu("008")]
    public class AsignarPerfilController : Controller
    {
        private const int LimitePagina = 10;

        private readonly PerfilRepository perfiles = new PerfilRepository();
        private readonly UsuarioPerfilRepository asignaciones = new UsuarioPerfilRepository();

        [HttpGet]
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
                ViewBag.MensajeError = "No se pudieron cargar los datos. Revise SQL Server, "
                    + "la cadena de conexión en Web.config y las tablas de Seguridad.";
            }
            // Cuenta en sesión: se excluye de «Retirar todas» para evitar el
            // auto-bloqueo del perfil activo.
            CuentaAutenticada logueada = Session["Cuenta"] as CuentaAutenticada;
            ViewBag.UsuarioActual = logueada != null ? logueada.Usuario : "";
            return View();
        }

        /// <summary>
        /// Devuelve en JSON las dos listas (asignadas y no asignadas) del
        /// perfil indicado, cada una con su paginación.
        /// </summary>
        [HttpGet]
        public JsonResult ObtenerListas(string idPerfil, int? pageAsig, string searchAsig,
                int? pageNoAsig, string searchNoAsig)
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
                Pagina pagAsig = Paginacion(pageAsig, searchAsig);
                Pagina pagNoAsig = Paginacion(pageNoAsig, searchNoAsig);

                List<CuentaAsignable> listaAsignados = asignaciones.ObtenerCuentasAsignadas(
                    clavePerfil, pagAsig.Busqueda, pagAsig.Offset, LimitePagina);
                int totalAsignados = asignaciones.ContarCuentasAsignadas(clavePerfil, pagAsig.Busqueda);

                List<CuentaAsignable> listaNoAsignados = asignaciones.ObtenerCuentasNoAsignadas(
                    clavePerfil, pagNoAsig.Busqueda, pagNoAsig.Offset, LimitePagina);
                int totalNoAsignados = asignaciones.ContarCuentasNoAsignadas(clavePerfil, pagNoAsig.Busqueda);

                return Json(new
                {
                    asignados = ListaJson(listaAsignados),
                    pageAsig = pagAsig.Numero,
                    totalPagesAsig = Paginas(totalAsignados),
                    totalAsignados = totalAsignados,
                    noAsignados = ListaJson(listaNoAsignados),
                    pageNoAsig = pagNoAsig.Numero,
                    totalPagesNoAsig = Paginas(totalNoAsignados),
                    totalNoAsignados = totalNoAsignados
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception)
            {
                Response.StatusCode = 503;
                Response.TrySkipIisCustomErrors = true;
                return Json(new
                {
                    error = "No se pudieron cargar las cuentas. Revise SQL Server y las tablas de Seguridad."
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// Guarda los cambios de asignación del perfil (add/remove llegan como
        /// una sola cadena por comas).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Guardar(string idPerfil, string add, string remove)
        {
            string clavePerfil = Normalizar(idPerfil);
            List<string> agregar = Partir(add);
            List<string> retirar = Partir(remove);

            // Protección contra el auto-bloqueo: la cuenta con sesión activa
            // no puede quitarse el perfil que está usando.
            CuentaAutenticada logueada = Session["Cuenta"] as CuentaAutenticada;
            if (logueada != null && logueada.Perfiles != null)
            {
                bool esSuPerfil = logueada.Perfiles.Exists(p => p.CodPerfil != null
                    && p.CodPerfil.Trim().Equals(clavePerfil, StringComparison.OrdinalIgnoreCase));
                if (esSuPerfil && retirar.Contains(logueada.Usuario))
                {
                    return Json(new
                    {
                        success = false,
                        message = "No está permitido quitarse a sí mismo el perfil activo "
                            + "para evitar el auto-bloqueo."
                    });
                }
            }

            try
            {
                bool exito = asignaciones.GuardarCambiosAsignacion(clavePerfil, agregar, retirar);
                return exito
                    ? Json(new { success = true })
                    : Json(new { success = false, message = "No se pudieron guardar las asignaciones." });
            }
            catch (Exception)
            {
                return Json(new
                {
                    success = false,
                    message = "No se pudieron guardar los cambios. Revise SQL Server y las tablas de Seguridad."
                });
            }
        }

        private sealed class Pagina
        {
            public int Numero;
            public int Offset;
            public string Busqueda;
        }

        private Pagina Paginacion(int? parametro, string busqueda)
        {
            int numero = parametro.HasValue && parametro.Value > 0 ? parametro.Value : 1;
            return new Pagina
            {
                Numero = numero,
                Offset = (numero - 1) * LimitePagina,
                Busqueda = Normalizar(busqueda)
            };
        }

        private static int Paginas(int total)
        {
            return Math.Max(1, (int)Math.Ceiling((double)total / LimitePagina));
        }

        /// <summary>Convierte las cuentas a la forma camelCase que usa el script.</summary>
        private static object ListaJson(List<CuentaAsignable> lista)
        {
            List<object> filas = new List<object>();
            foreach (CuentaAsignable cuenta in lista)
            {
                filas.Add(new
                {
                    claveUsuario = cuenta.ClaveUsuario,
                    codCuenta = cuenta.CodCuenta,
                    nombreCompleto = cuenta.NombreCompleto,
                    estado = cuenta.Estado,
                    perfilActual = cuenta.PerfilActual
                });
            }
            return filas;
        }

        /// <summary>Separa los usuarios enviados en una sola cadena por comas.</summary>
        private static List<string> Partir(string cadena)
        {
            List<string> claves = new List<string>();
            if (cadena == null || cadena.Trim().Length == 0)
            {
                return claves;
            }
            foreach (string clave in cadena.Split(','))
            {
                if (clave.Trim().Length > 0)
                {
                    claves.Add(clave.Trim());
                }
            }
            return claves;
        }

        private static string Normalizar(string valor)
        {
            return valor == null ? "" : valor.Trim();
        }
    }
}
