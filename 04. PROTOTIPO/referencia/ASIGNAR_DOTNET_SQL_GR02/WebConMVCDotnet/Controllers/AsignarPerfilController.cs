using System;
using System.Collections.Generic;
using System.Web.Mvc;
using WebConMVCDotnet.App_Start;
using WebConMVCDotnet.Models;

namespace WebConMVCDotnet.Controllers
{
    /// <summary>
    /// Asignación de Perfiles (Seguridad).
    ///
    /// Adaptación del AsignarPerfilController (Servlet) del proyecto Java
    /// (CRUD_conMVC_JAVA_GR02): pantalla con dos listas (usuarios asignados y
    /// no asignados al perfil seleccionado) que se mueven entre sí y se
    /// guardan con «Guardar Cambios». Las listas llegan por AJAX (JSON) con
    /// búsqueda y paginación, igual que en el proyecto Java.
    ///
    /// En este esquema la clave del usuario es XEUSU_PASWD (PK de XEUSU_USUAR
    /// y llave de XEUXP_USUPE). Se conserva la política de acceso del resto
    /// del aplicativo: sesión iniciada por FiltroAutenticacion y protección
    /// contra envíos desde otros sitios con [ValidateAntiForgeryToken]
    /// (equivalente al token asignarPerfilCsrf del proyecto Java).
    /// </summary>
    [FiltroAutenticacion]
    [PermisoMenu("002")]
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
            return View();
        }

        /// <summary>
        /// Devuelve en JSON las dos listas (asignados y no asignados) del
        /// perfil indicado, cada una con su paginación, igual que la acción
        /// accion=obtenerListas del proyecto Java.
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

                List<UsuarioAsignable> listaAsignados = asignaciones.ObtenerUsuariosAsignados(
                    clavePerfil, pagAsig.Busqueda, pagAsig.Offset, LimitePagina);
                int totalAsignados = asignaciones.ContarUsuariosAsignados(clavePerfil, pagAsig.Busqueda);

                List<UsuarioAsignable> listaNoAsignados = asignaciones.ObtenerUsuariosNoAsignados(
                    clavePerfil, pagNoAsig.Busqueda, pagNoAsig.Offset, LimitePagina);
                int totalNoAsignados = asignaciones.ContarUsuariosNoAsignados(clavePerfil, pagNoAsig.Busqueda);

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
                    error = "No se pudieron cargar los usuarios. Revise SQL Server y las tablas de Seguridad."
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// Guarda los cambios de asignación del perfil (add/remove llegan como
        /// una sola cadena por comas), igual que accion=guardar en Java.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Guardar(string idPerfil, string add, string remove)
        {
            string clavePerfil = Normalizar(idPerfil);
            List<string> agregar = Partir(add);
            List<string> retirar = Partir(remove);

            // Protección contra el auto-bloqueo: el usuario con sesión activa
            // no puede quitarse el perfil que está usando (misma regla del
            // proyecto Java, que impide quitarse el perfil ADMIN a sí mismo).
            Usuario logueado = Session["Usuario"] as Usuario;
            if (logueado != null && logueado.Perfiles != null)
            {
                string codigoPersona = logueado.Persona != null ? logueado.Persona.CodigoPersona : null;
                bool esSuPerfil = logueado.Perfiles.Exists(p => p.CodPerfil != null
                    && p.CodPerfil.Trim().Equals(clavePerfil, StringComparison.OrdinalIgnoreCase));
                if (esSuPerfil)
                {
                    try
                    {
                        string claveLogueado = asignaciones.ObtenerClaveUsuario(codigoPersona);
                        if (claveLogueado != null && retirar.Contains(claveLogueado))
                        {
                            return Json(new
                            {
                                success = false,
                                message = "No está permitido quitarse a sí mismo el perfil activo "
                                    + "para evitar el auto-bloqueo."
                            });
                        }
                    }
                    catch (Exception)
                    {
                        // Sin la clave propia se aplica la regla igualmente en
                        // GuardarCambiosAsignacion; aquí solo se omite el aviso.
                    }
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

        /// <summary>Convierte los usuarios a la forma camelCase que usa el script de la vista.</summary>
        private static object ListaJson(List<UsuarioAsignable> lista)
        {
            List<object> filas = new List<object>();
            foreach (UsuarioAsignable u in lista)
            {
                filas.Add(new
                {
                    claveUsuario = u.ClaveUsuario,
                    codigoPersona = u.CodigoPersona,
                    nombreCompleto = u.NombreCompleto,
                    estado = u.Estado,
                    perfilActual = u.PerfilActual
                });
            }
            return filas;
        }

        /// <summary>Separa las claves enviadas en una sola cadena por comas.</summary>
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
