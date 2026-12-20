using System;
using System.Collections.Generic;
using System.Data.SqlClient;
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
        private readonly ClienteRepository clientes = new ClienteRepository();
        private readonly CuentaRepository cuentas = new CuentaRepository();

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

        /* ---------------------------------------------------------------
         * Registro de cuenta nueva desde el login
         * ------------------------------------------------------------- */

        [HttpGet]
        public ActionResult Registro()
        {
            if (Session["Cuenta"] != null)
            {
                return RedirectToAction("Index", "Bienvenida");
            }
            return View();
        }

        /// <summary>
        /// Confirmación del registro: muestra el usuario de acceso generado
        /// para la cuenta nueva.
        /// </summary>
        [HttpGet]
        public ActionResult RegistroExitoso()
        {
            if (Session["Cuenta"] == null)
            {
                return RedirectToAction("Index", "Account");
            }
            string usuario = TempData["UsuarioGenerado"] as string;
            if (string.IsNullOrEmpty(usuario))
            {
                return RedirectToAction("Index", "Bienvenida");
            }
            ViewBag.UsuarioGenerado = usuario;
            return View();
        }

        /// <summary>
        /// Crea el cliente, su cuenta y le asigna el perfil de usuario por
        /// defecto en una única transacción. El usuario de acceso se genera
        /// automáticamente con las dos primeras letras del nombre y el
        /// apellido (con incremento numérico si ya existe), y la contraseña
        /// se guarda como hash PBKDF2 con sal.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Registro(string txtNombre, string txtApellido, string txtCorreo,
            string txtDocumento, string txtPassword, string txtPassword2, HttpPostedFileBase fotoPerfil)
        {
            string nombre = Normalizar(txtNombre);
            string apellido = Normalizar(txtApellido);
            string correo = Normalizar(txtCorreo);
            string documento = Normalizar(txtDocumento);
            string password = txtPassword ?? "";
            string password2 = txtPassword2 ?? "";

            string error = ValidarRegistro(nombre, apellido, correo, documento, password, password2);
            string fotoPreparada = null;
            if (error == null)
            {
                // Fotografía de perfil opcional (JPG/PNG/WEBP, hasta 5 MB).
                string fotoRuta;
                string errorFoto;
                if (!GuardadorFotos.Guardar(fotoPerfil, HttpContext, out fotoRuta, out errorFoto))
                {
                    error = errorFoto;
                }
                else
                {
                    fotoPreparada = fotoRuta;
                }
            }
            if (error != null)
            {
                ViewBag.Error = error;
                ViewBag.Nombre = nombre;
                ViewBag.Apellido = apellido;
                ViewBag.Correo = correo;
                ViewBag.Documento = documento;
                return View();
            }

            try
            {
                // La cédula/pasaporte es opcional; si se ingresa no debe
                // pertenecer a otro cliente.
                if (clientes.CedulaEnUso(documento, null))
                {
                    ViewBag.Error = "Ese documento ya está registrado con otra cuenta.";
                    ViewBag.Nombre = nombre;
                    ViewBag.Apellido = apellido;
                    ViewBag.Correo = correo;
                    ViewBag.Documento = documento;
                    return View();
                }

                Cliente nuevo = new Cliente
                {
                    Nombre = nombre,
                    Apellido = apellido,
                    Correo = correo.ToLowerInvariant(),
                    Cedula = documento.Length == 0 ? null : documento,
                    Foto = fotoPreparada
                };

                string usuario;
                long codCliente;
                CuentaAutenticada cuenta;
                using (SqlConnection conexion = ConexionBD.Obtener())
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        codCliente = clientes.InsertarTransaccion(conexion, transaccion, nuevo);
                        usuario = GeneradorUsuario.Generar(nombre, apellido,
                            candidato => cuentas.ExisteUsuario(candidato, null));
                        if (usuario.Length == 0)
                        {
                            throw new ExcepcionNegocio(
                                "No fue posible generar un usuario de acceso. Intente con otros datos.");
                        }
                        cuentas.Crear(conexion, transaccion, codCliente, usuario, password, true);
                        UsuarioPerfilRepository.AsignarPerfilTransaccion(conexion, transaccion,
                            usuario, "CLIENTE");
                        transaccion.Commit();
                    }
                    catch (Exception)
                    {
                        try { transaccion.Rollback(); } catch (Exception) { }
                        throw;
                    }
                }

                // Autenticar y abrir la sesión con la cuenta recién creada.
                cuenta = cuentas.Autenticar(usuario, password);
                if (cuenta == null)
                {
                    ViewBag.Exito = "Cuenta creada con el usuario " + usuario + ". Ya puede iniciar sesión.";
                    return View();
                }

                Session.Clear();
                Session["Cuenta"] = cuenta;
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
                    // Sin la instantánea el filtro consulta en vivo (fail-closed).
                }

                // Confirmación del registro: se muestra el usuario generado.
                TempData["UsuarioGenerado"] = usuario;
                return RedirectToAction("RegistroExitoso");
            }
            catch (ExcepcionNegocio ex)
            {
                ViewBag.Error = ex.Message;
            }
            catch (Exception)
            {
                ViewBag.Error = "No fue posible crear la cuenta. Revise la conexión con la base de datos.";
            }

            ViewBag.Nombre = nombre;
            ViewBag.Apellido = apellido;
            ViewBag.Correo = correo;
            ViewBag.Documento = documento;
            return View();
        }

        /// <summary>Validaciones de los datos de cuenta (sin contraseña).</summary>
        private static string ValidarDatosCuenta(string nombre, string apellido, string correo, string documento)
        {
            if (nombre.Length < 2 || nombre.Length > 60)
            {
                return "El nombre es obligatorio (2 a 60 caracteres).";
            }
            if (apellido.Length < 2 || apellido.Length > 60)
            {
                return "El apellido es obligatorio (2 a 60 caracteres).";
            }
            if (correo.Length == 0 || correo.Length > 120
                || !System.Text.RegularExpressions.Regex.IsMatch(
                    correo, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
            {
                return "Ingrese un correo electrónico válido.";
            }
            if (documento.Length > 0 && !EsDocumentoValido(documento))
            {
                return "El documento debe ser una cédula de 10 dígitos o un pasaporte válido.";
            }
            return null;
        }

        /// <summary>Validaciones del registro de cuenta nueva.</summary>
        private static string ValidarRegistro(string nombre, string apellido, string correo,
            string documento, string password, string password2)
        {
            if (nombre.Length < 2 || nombre.Length > 60)
            {
                return "El nombre es obligatorio (2 a 60 caracteres).";
            }
            if (apellido.Length < 2 || apellido.Length > 60)
            {
                return "El apellido es obligatorio (2 a 60 caracteres).";
            }
            if (correo.Length == 0 || correo.Length > 120
                || !System.Text.RegularExpressions.Regex.IsMatch(
                    correo, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
            {
                return "Ingrese un correo electrónico válido.";
            }
            if (documento.Length > 0 && !EsDocumentoValido(documento))
            {
                return "El documento debe ser una cédula de 10 dígitos o un pasaporte válido.";
            }
            if (password.Length < 8 || password.Length > 64)
            {
                return "La contraseña debe tener entre 8 y 64 caracteres.";
            }
            if (password != password2)
            {
                return "Las contraseñas no coinciden.";
            }
            return null;
        }

        /// <summary>Cédula de 10 dígitos o pasaporte alfanumérico (5 a 20 caracteres).</summary>
        private static bool EsDocumentoValido(string documento)
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(documento, "^[0-9]+$"))
            {
                return documento.Length == 10 && documento != "0000000000";
            }
            return System.Text.RegularExpressions.Regex.IsMatch(documento, "^[A-Za-z0-9]{5,20}$");
        }

        /* ---------------------------------------------------------------
         * Edición de la cuenta individual (RF: Mi cuenta)
         * ------------------------------------------------------------- */

        /// <summary>
        /// Página de edición de la propia cuenta: datos de facturación,
        /// fotografía de perfil y cambio de contraseña (opcional).
        /// </summary>
        [HttpGet]
        public ActionResult MiCuenta()
        {
            CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada;
            if (cuenta == null)
            {
                return RedirectToAction("Index", "Account");
            }

            try
            {
                Cliente cliente = clientes.BuscarPorCodigo(cuenta.CodCliente);
                if (cliente == null)
                {
                    return RedirectToAction("Logout", "Account");
                }
                ViewBag.Cliente = cliente;
            }
            catch (Exception)
            {
                return RedirectToAction("Index", "Bienvenida");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ActualizarMiCuenta(string txtNombre, string txtApellido,
            string txtCorreo, string txtDocumento, string txtPasswordNueva,
            string txtPasswordConfirmar, HttpPostedFileBase fotoPerfil)
        {
            CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada;
            if (cuenta == null)
            {
                return RedirectToAction("Index", "Account");
            }

            string nombre = Normalizar(txtNombre);
            string apellido = Normalizar(txtApellido);
            string correo = Normalizar(txtCorreo);
            string documento = Normalizar(txtDocumento);
            string passwordNueva = txtPasswordNueva ?? "";

            // Validaciones de los datos de facturación.
            string error = ValidarDatosCuenta(nombre, apellido, correo, documento);
            if (error == null && passwordNueva.Length > 0)
            {
                if (passwordNueva.Length < 8 || passwordNueva.Length > 64)
                {
                    error = "La contraseña nueva debe tener entre 8 y 64 caracteres.";
                }
                else if (passwordNueva != (txtPasswordConfirmar ?? ""))
                {
                    error = "Las contraseñas nuevas no coinciden.";
                }
            }
            if (error != null)
            {
                TempData["MiCuentaError"] = error;
                return RedirectToAction("MiCuenta");
            }

            try
            {
                if (clientes.CedulaEnUso(documento, cuenta.CodCliente))
                {
                    TempData["MiCuentaError"] = "Ese documento ya está registrado con otra cuenta.";
                    return RedirectToAction("MiCuenta");
                }

                // Fotografía de perfil opcional: si se sube, reemplaza la actual.
                string fotoRuta;
                string errorFoto;
                if (!GuardadorFotos.Guardar(fotoPerfil, HttpContext, out fotoRuta, out errorFoto))
                {
                    TempData["MiCuentaError"] = errorFoto;
                    return RedirectToAction("MiCuenta");
                }

                Cliente cliente = new Cliente
                {
                    Codigo = cuenta.CodCliente,
                    Nombre = nombre,
                    Apellido = apellido,
                    Correo = correo,
                    Cedula = documento.Length == 0 ? null : documento,
                    Foto = fotoRuta // null: conserva la foto actual
                };
                clientes.Actualizar(cliente);

                // Cambio de contraseña opcional.
                if (passwordNueva.Length > 0)
                {
                    string confirmar = txtPasswordConfirmar ?? "";
                    if (passwordNueva != confirmar)
                    {
                        TempData["MiCuentaError"] = "Las contraseñas no coinciden; el resto de los datos sí se guardó.";
                        return RedirectToAction("MiCuenta");
                    }
                    bool hashConservado;
                    cuentas.Actualizar(cuenta.CodCuenta, cuenta.Usuario, true, passwordNueva, out hashConservado);
                }

                // Refrescar el nombre mostrado en la sesión.
                cuenta.NombreCompleto = (nombre + " " + apellido).Trim();
                TempData["MiCuentaExito"] = "Su cuenta se actualizó correctamente.";
            }
            catch (Exception)
            {
                TempData["MiCuentaError"] = "No fue posible actualizar su cuenta. Revise la conexión con la base de datos.";
            }
            return RedirectToAction("MiCuenta");
        }

        private static string Normalizar(string valor)
        {
            return valor == null ? string.Empty : valor.Trim();
        }
    }
}
