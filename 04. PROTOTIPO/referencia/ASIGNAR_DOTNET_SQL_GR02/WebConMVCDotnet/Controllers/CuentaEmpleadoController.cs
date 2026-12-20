using System;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using WebConMVCDotnet.App_Start;
using WebConMVCDotnet.Models;

namespace WebConMVCDotnet.Controllers
{
    /// <summary>
    /// Cuenta de Usuario del empleado (pestaña del Tab Page de Empleados).
    ///
    /// Port del CuentaEmpleadoController (Servlet) del aplicativo Java:
    /// endpoint del formulario de la pestaña «Cuenta de Usuario». Crea el
    /// acceso del empleado (XEUSU_USUAR + XEUXP_USUPE con el perfil elegido)
    /// o cambia su contraseña. Es trabajo de Seguridad, así que exige la
    /// opción «Usuarios (Asignar a Perfil)» (002) asignada al perfil del
    /// usuario en sesión.
    ///
    /// GET: vuelve al mantenimiento de empleados (la pestaña se dibuja allí).
    /// POST: accion=crearCuenta | accion=cambiarClave; al terminar regresa a
    /// la ficha del empleado con mensaje flash.
    /// </summary>
    [FiltroAutenticacion]
    [PermisoMenu("002")]
    public class CuentaEmpleadoController : Controller
    {
        /// <summary>Mismos flash que EmpleadoController lee (EmpleadoMensaje*).</summary>
        private const string FlashExito = "EmpleadoMensajeExito";
        private const string FlashError = "EmpleadoMensajeError";

        private readonly CuentaRepository cuentas = new CuentaRepository();

        [HttpGet]
        public ActionResult Index()
        {
            return RedirectToAction("Index", "Empleado");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Guardar(string accion, string codigo,
            string cuentaClave, string cuentaClave2, string cuentaPerfil)
        {
            string codigoNormalizado = Normalizar(codigo);
            string clave = Normalizar(cuentaClave);
            string confirmacion = Normalizar(cuentaClave2);

            if (accion == null || (
                !"crearCuenta".Equals(accion, StringComparison.OrdinalIgnoreCase)
                && !"cambiarClave".Equals(accion, StringComparison.OrdinalIgnoreCase)))
            {
                return new HttpStatusCodeResult(400);
            }

            if (codigoNormalizado.Length == 0
                || !Regex.IsMatch(codigoNormalizado, "^[A-Za-z0-9-]{1,10}$"))
            {
                return RedirigirError(codigoNormalizado,
                    "Empleado no indicado o código inválido.");
            }

            string error = ValidarClave(clave, confirmacion);
            string loginGenerado = null;

            if (error == null
                && "crearCuenta".Equals(accion, StringComparison.OrdinalIgnoreCase))
            {
                error = CrearCuenta(codigoNormalizado, clave, Normalizar(cuentaPerfil));
                if (error == null)
                {
                    // Crear() genera el usuario de acceso (amcalero...); se
                    // lee para mostrarlo al admin en el mensaje de
                    // confirmación.
                    loginGenerado = LoginDe(codigoNormalizado);
                }
            }
            else if (error == null)
            {
                error = CambiarClave(codigoNormalizado, clave);
            }

            if (error != null)
            {
                return RedirigirError(codigoNormalizado, error);
            }

            if ("crearCuenta".Equals(accion, StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(loginGenerado))
                {
                    TempData[FlashExito] = "Cuenta creada correctamente. Usuario de acceso: "
                        + loginGenerado + " (el empleado inicia sesión con él y su contraseña).";
                }
                else
                {
                    TempData[FlashExito] =
                        "Cuenta de usuario creada correctamente. El empleado ya puede iniciar sesión.";
                }
            }
            else
            {
                TempData[FlashExito] = "Contraseña cambiada correctamente. "
                    + "El usuario de acceso no cambia.";
            }
            return RedirigirAFicha(codigoNormalizado);
        }

        private string LoginDe(string codigo)
        {
            try
            {
                return cuentas.LoginDe(codigo);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private string CrearCuenta(string codigo, string clave, string perfil)
        {
            // Perfil por defecto: USUARIO (acceso básico). El admin lo cambia
            // después en Asignación de Perfiles si el empleado tendrá otro rol.
            if (perfil.Length == 0)
            {
                perfil = "USUARIO";
            }
            try
            {
                return cuentas.Crear(codigo, clave, perfil);
            }
            catch (Exception)
            {
                return "No se pudo crear la cuenta. Revise SQL Server y la "
                    + "cadena de conexión en Web.config.";
            }
        }

        private string CambiarClave(string codigo, string clave)
        {
            try
            {
                return cuentas.CambiarClave(codigo, clave);
            }
            catch (Exception)
            {
                return "No se pudo cambiar la contraseña. Revise SQL Server y la "
                    + "cadena de conexión en Web.config.";
            }
        }

        /// <summary>
        /// Reglas de la clave del esquema: XEUSU_PASWD NVARCHAR(16), única,
        /// combinando letras y números (misma política del login y los
        /// usuarios de prueba, Ej.: Admin123).
        /// </summary>
        private static string ValidarClave(string clave, string confirmacion)
        {
            if (clave.Length == 0)
            {
                return "Ingrese la contraseña de la cuenta.";
            }
            if (clave.Length < 6 || clave.Length > 16)
            {
                return "La contraseña debe tener entre 6 y 16 caracteres.";
            }
            if (!Regex.IsMatch(clave, "^(?=.*[A-Za-z])(?=.*\\d).+$"))
            {
                return "La contraseña debe combinar letras y números (Ej.: Clave2024).";
            }
            if (!confirmacion.Equals(clave, StringComparison.Ordinal))
            {
                return "Las contraseñas no coinciden.";
            }
            return null;
        }

        private ActionResult RedirigirError(string codigo, string mensaje)
        {
            TempData[FlashError] = mensaje;
            return RedirigirAFicha(codigo);
        }

        private ActionResult RedirigirAFicha(string codigo)
        {
            return RedirectToAction("Index", "Empleado",
                new { accion = "editar", codigo = codigo });
        }

        private static string Normalizar(string valor)
        {
            return valor == null ? "" : valor.Trim();
        }
    }
}
