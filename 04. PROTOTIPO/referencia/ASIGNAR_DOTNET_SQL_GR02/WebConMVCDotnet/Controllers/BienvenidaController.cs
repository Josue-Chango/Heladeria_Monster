using System;
using System.Web.Mvc;
using WebConMVCDotnet.App_Start;
using WebConMVCDotnet.Models;

namespace WebConMVCDotnet.Controllers
{
    /// <summary>
    /// Página privada que se muestra después de un login correcto.
    /// Equivalente a bienvenida.jsp del proyecto Java.
    /// </summary>
    [FiltroAutenticacion]
    public class BienvenidaController : Controller
    {
        public ActionResult Index()
        {
            var usuario = (Usuario)Session["Usuario"];
            CargarUsuarioAcceso(usuario);
            return View(usuario);
        }

        /// <summary>
        /// Usuario de acceso (XEUSU_LOGIN) de la persona en sesión, como en
        /// bienvenida.jsp del proyecto Java.
        /// </summary>
        private void CargarUsuarioAcceso(Usuario usuario)
        {
            string login = null;
            try
            {
                login = new CuentaRepository().LoginDe(
                    usuario != null && usuario.Persona != null
                        ? usuario.Persona.CodigoPersona : "");
            }
            catch (Exception)
            {
                login = null;
            }
            ViewBag.UsuarioAcceso = login;
        }
    }
}
