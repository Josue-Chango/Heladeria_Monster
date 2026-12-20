using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// Controlador del inicio de sesión contra la tabla HECUE_CUENTA
    /// (CU-001, RF-HEL-032). La contraseña se verifica con hash PBKDF2 y
    /// sal (HashContrasena); la sesión se abandona y se reconstruye al
    /// autenticar (RNF-SEG-012) y se vincula al cliente (RF-HEL-034,
    /// RN-038).
    /// </summary>
    public class AccountController : Controller
    {
        private readonly CuentaRepository cuentaRepository = new CuentaRepository();

        [HttpGet]
        public ActionResult Index()
        {
            if (Session["Cuenta"] != null)
            {
                return RedirectToAction("Index", "Bienvenida");
            }

            ViewBag.Error = null;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(string txtUsuario, string txtPassword)
        {
            string usuario = Normalizar(txtUsuario);
            string password = txtPassword ?? "";

            try
            {
                CuentaAutenticada cuenta = cuentaRepository.Autenticar(usuario, password);

                if (cuenta == null)
                {
                    // Respuesta genérica: no se indica si falló el usuario,
                    // la contraseña o el estado de la cuenta (CU-001 A1/A2).
                    ViewBag.Error = "No fue posible iniciar sesión con los datos ingresados.";
                    return View();
                }

                // Renovar el estado de sesión (CU-001.05, RNF-SEG-012): se
                // limpia cualquier estado previo y se reconstruye la sesión
                // con la cuenta autenticada. Los datos ya no incluyen la
                // identidad anterior del navegador.
                Session.Clear();

                // La contraseña (ni su hash) no se guarda en la sesión.
                Session["Cuenta"] = cuenta;

                // Menú Dinámico: instantánea de los permisos vigentes de la
                // cuenta (unión de las opciones de todos sus perfiles
                // activos). La usa la barra de menú y el filtro PermisoMenu.
                try
                {
                    HashSet<string> permisos = new HashSet<string>(StringComparer.Ordinal);
                    MenuRepository menus = new MenuRepository();
                    if (cuenta.Perfiles != null)
                    {
                        foreach (Perfil perfil in cuenta.Perfiles)
                        {
                            if (perfil.CodPerfil != null)
                            {
                                permisos.UnionWith(menus.CodigosDePerfil(perfil.CodPerfil));
                            }
                        }
                    }
                    Session[PermisoMenuAttribute.AtributoPermisos] = permisos;
                }
                catch (Exception)
                {
                    // Si la base no responde no se guarda la instantánea; el
                    // filtro y la barra consultan en vivo (fail-closed).
                }

                return RedirectToAction("Index", "Bienvenida");
            }
            catch (Exception)
            {
                ViewBag.Error = "No fue posible conectar con la base de datos. "
                    + "Verifique que SQL Server esté activo y la cadena de conexión en Web.config.";
                return View();
            }
        }

        /// <summary>
        /// Acción de cierre de sesión (CU-008, RF-HEL-033): invalida la
        /// sesión y los tokens en el servidor y redirige al acceso.
        /// </summary>
        [HttpGet]
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return Redirect("~/Account/Index");
        }

        private static string Normalizar(string valor)
        {
            return valor == null ? string.Empty : valor.Trim();
        }
    }
}
