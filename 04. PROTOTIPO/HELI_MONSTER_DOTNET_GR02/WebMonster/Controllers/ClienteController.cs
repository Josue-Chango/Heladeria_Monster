using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// CRUD de CLIENTES (HECLI_CLIENTE): opción de menú 007 del Catálogo.
    ///
    /// Pantalla con Tab Page (port del tab page de Empleados del proyecto de
    /// referencia): pestaña 1 «Datos del cliente» con el formulario del CRUD
    /// y pestaña 2 «Cuenta de usuario» para crear o actualizar la cuenta
    /// (usuario + contraseña con hash PBKDF2) y activar/desactivar el acceso.
    /// </summary>
    [FiltroAutenticacion]
    [PermisoMenu("007")]
    public class ClienteController : Controller
    {
        private const string FlashExito = "ClienteMensajeExito";
        private const string FlashError = "ClienteMensajeError";

        private readonly ClienteRepository clientes = new ClienteRepository();
        private readonly CuentaRepository cuentas = new CuentaRepository();

        [HttpGet]
        public ActionResult Index()
        {
            CargarMensajesFlash();
            return VistaListado(null);
        }

        [HttpGet]
        public ActionResult Nuevo()
        {
            CargarMensajesFlash();
            return VistaListado(new Cliente { Nombre = "", Apellido = "", Correo = "", Cedula = "" });
        }

        [HttpGet]
        public ActionResult Editar(string codigo)
        {
            CargarMensajesFlash();
            long codigoNumerico;
            if (!long.TryParse(Normalizar(codigo), out codigoNumerico))
            {
                TempData[FlashError] = "Código de cliente inválido.";
                return RedirectToAction("Index");
            }

            Cliente cliente;
            try
            {
                cliente = clientes.BuscarPorCodigo(codigoNumerico);
            }
            catch (Exception)
            {
                TempData[FlashError] = "No se pudo conectar con la base de datos. "
                    + "Verifique que SQL Server esté activo y la cadena de conexión en Web.config.";
                return RedirectToAction("Index");
            }
            if (cliente == null)
            {
                TempData[FlashError] = "No se encontró el cliente solicitado.";
                return RedirectToAction("Index");
            }
            return VistaListado(cliente);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Guardar(string txtNombre, string txtApellido, string txtCorreo,
            string txtCedula, string codigoOriginal)
        {
            string nombre = Normalizar(txtNombre);
            string apellido = Normalizar(txtApellido);
            string correo = Normalizar(txtCorreo);
            string cedula = Normalizar(txtCedula);
            long codigoOriginalNum;
            bool esEdicion = long.TryParse(Normalizar(codigoOriginal), out codigoOriginalNum);

            // Validaciones del formulario (RN-013 a RN-015).
            string error = Validar(nombre, apellido, correo, cedula);
            if (error != null)
            {
                return DevolverFormulario(new Cliente
                {
                    Nombre = nombre, Apellido = apellido, Correo = correo, Cedula = cedula
                }, error);
            }

            try
            {
                if (clientes.CedulaEnUso(cedula, esEdicion ? codigoOriginalNum : (long?)null))
                {
                    return DevolverFormulario(new Cliente
                    {
                        Nombre = nombre, Apellido = apellido, Correo = correo, Cedula = cedula
                    }, "Ya existe un cliente con la cédula " + cedula + ".");
                }

                Cliente cliente = new Cliente
                {
                    Nombre = nombre, Apellido = apellido, Correo = correo, Cedula = cedula
                };

                if (!esEdicion)
                {
                    clientes.Insertar(cliente);
                    TempData[FlashExito] = "Cliente " + cedula + " creado correctamente.";
                }
                else
                {
                    cliente.Codigo = codigoOriginalNum;
                    if (!clientes.Actualizar(cliente))
                    {
                        return DevolverFormulario(cliente,
                            "No se encontró el cliente con código " + codigoOriginalNum + ".");
                    }
                    TempData[FlashExito] = "Cliente " + codigoOriginalNum + " actualizado correctamente.";
                }
            }
            catch (SqlException ex)
            {
                return DevolverFormulario(new Cliente
                {
                    Nombre = nombre, Apellido = apellido, Correo = correo, Cedula = cedula
                }, MensajeBaseDatos(ex));
            }
            catch (Exception)
            {
                return DevolverFormulario(new Cliente
                {
                    Nombre = nombre, Apellido = apellido, Correo = correo, Cedula = cedula
                }, "No se pudo conectar con la base de datos. "
                    + "Verifique que SQL Server esté activo y la cadena de conexión en Web.config.");
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Eliminar(string codigo)
        {
            string cod = Normalizar(codigo);
            try
            {
                long codigoNumerico;
                if (!long.TryParse(cod, out codigoNumerico))
                {
                    TempData[FlashError] = "Indique el código del cliente a eliminar.";
                    return RedirectToAction("Index");
                }
                if (clientes.Eliminar(codigoNumerico))
                {
                    TempData[FlashExito] = "Cliente " + cod + " eliminado correctamente.";
                }
                else
                {
                    TempData[FlashError] = "No se encontró el cliente con código " + cod + ".";
                }
            }
            catch (SqlException ex)
            {
                // El cliente puede estar referenciado por pedidos o cuentas.
                if (ex.Number == 547)
                {
                    TempData[FlashError] = "El cliente tiene pedidos o una cuenta registrada: "
                        + "no se puede eliminar.";
                }
                else
                {
                    TempData[FlashError] = MensajeBaseDatos(ex);
                }
            }
            catch (Exception)
            {
                TempData[FlashError] = "No se pudo conectar con la base de datos. "
                    + "Verifique que SQL Server esté activo y la cadena de conexión en Web.config.";
            }

            return RedirectToAction("Index");
        }

        /* ---------------------------------------------------------------
         * Pestaña «Cuenta de usuario» del tab page (CuentaRepository)
         * ------------------------------------------------------------- */

        /// <summary>Crear la cuenta del cliente (usuario + contraseña).</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CrearCuenta(string codigoCliente, string txtUsuarioCuenta,
            string txtPasswordCuenta)
        {
            long codCliente;
            if (!long.TryParse(Normalizar(codigoCliente), out codCliente))
            {
                TempData[FlashError] = "Primero registre y guarde los datos del cliente.";
                return RedirectToAction("Index");
            }

            string usuario = Normalizar(txtUsuarioCuenta);
            string password = txtPasswordCuenta ?? "";

            if (usuario.Length == 0 || usuario.Length > 120)
            {
                TempData[FlashError] = "Ingrese el usuario de acceso (1 a 120 caracteres).";
                return RedirectToAction("Editar", new { codigo = codCliente });
            }
            if (password.Length < 8 || password.Length > 64)
            {
                TempData[FlashError] = "La contraseña debe tener entre 8 y 64 caracteres.";
                return RedirectToAction("Editar", new { codigo = codCliente });
            }

            try
            {
                if (cuentas.BuscarPorCliente(codCliente) != null)
                {
                    TempData[FlashError] = "El cliente ya tiene una cuenta de usuario.";
                    return RedirectToAction("Editar", new { codigo = codCliente });
                }
                if (cuentas.ExisteUsuario(usuario, null))
                {
                    TempData[FlashError] = "Ya existe una cuenta con el usuario " + usuario + ".";
                    return RedirectToAction("Editar", new { codigo = codCliente });
                }

                using (var conexion = ConexionBD.Obtener())
                using (var transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        cuentas.Crear(conexion, transaccion, codCliente, usuario, password, true);
                        transaccion.Commit();
                    }
                    catch (Exception)
                    {
                        try { transaccion.Rollback(); } catch (Exception) { }
                        throw;
                    }
                }
                TempData[FlashExito] = "Cuenta de usuario " + usuario + " creada. "
                    + "Asigne un perfil en Seguridad ▸ Asignación de Perfiles.";
            }
            catch (Exception)
            {
                TempData[FlashError] = "No se pudo crear la cuenta. Revise la conexión con SQL Server.";
            }
            return RedirectToAction("Editar", new { codigo = codCliente });
        }

        /// <summary>Actualizar la cuenta del cliente (usuario, estado, contraseña opcional).</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ActualizarCuenta(string codigoCliente, string codCuenta,
            string txtUsuarioCuenta, string txtPasswordCuenta, string chkCuentaActiva)
        {
            long codCliente;
            long codCuentaNum;
            if (!long.TryParse(Normalizar(codigoCliente), out codCliente)
                || !long.TryParse(Normalizar(codCuenta), out codCuentaNum))
            {
                TempData[FlashError] = "Cuenta inválida.";
                return RedirectToAction("Index");
            }

            string usuario = Normalizar(txtUsuarioCuenta);
            string password = txtPasswordCuenta ?? "";

            if (usuario.Length == 0 || usuario.Length > 120)
            {
                TempData[FlashError] = "Ingrese el usuario de acceso (1 a 120 caracteres).";
                return RedirectToAction("Editar", new { codigo = codCliente });
            }
            if (password.Length > 0 && (password.Length < 8 || password.Length > 64))
            {
                TempData[FlashError] = "La contraseña debe tener entre 8 y 64 caracteres "
                    + "(déjela vacía para conservar la actual).";
                return RedirectToAction("Editar", new { codigo = codCliente });
            }

            try
            {
                if (cuentas.ExisteUsuario(usuario, codCuentaNum))
                {
                    TempData[FlashError] = "Ya existe otra cuenta con el usuario " + usuario + ".";
                    return RedirectToAction("Editar", new { codigo = codCliente });
                }
                bool hashConservado;
                if (cuentas.Actualizar(codCuentaNum, usuario, !string.IsNullOrEmpty(chkCuentaActiva),
                        password.Length == 0 ? null : password, out hashConservado))
                {
                    TempData[FlashExito] = "Cuenta actualizada correctamente"
                        + (hashConservado ? " (contraseña conservada)." : ".");
                }
                else
                {
                    TempData[FlashError] = "No se encontró la cuenta solicitada.";
                }
            }
            catch (Exception)
            {
                TempData[FlashError] = "No se pudo actualizar la cuenta. Revise la conexión con SQL Server.";
            }
            return RedirectToAction("Editar", new { codigo = codCliente });
        }

        /* ------------------------------- helpers --------------------- */

        private ViewResult VistaListado(Cliente cliente)
        {
            ViewBag.ModoEdicion = cliente != null;
            ViewBag.Cliente = cliente;
            ViewBag.Clientes = clientes.Listar();
            ViewBag.ImagenesCliente = new List<string>();
            if (cliente != null)
            {
                ViewBag.Cuenta = cuentas.BuscarPorCliente(cliente.Codigo);
            }
            return View("Index");
        }

        private ActionResult DevolverFormulario(Cliente cliente, string error)
        {
            ViewBag.ModoEdicion = cliente != null && cliente.Codigo > 0;
            ViewBag.Cliente = cliente;
            ViewBag.Clientes = clientes.Listar();
            ViewBag.MensajeError = error;
            return View("Index");
        }

        private static string Validar(string nombre, string apellido, string correo, string documento)
        {
            if (nombre.Length < 2 || nombre.Length > 60) { return "El nombre es obligatorio (2 a 60 caracteres)."; }
            if (apellido.Length < 2 || apellido.Length > 60) { return "El apellido es obligatorio (2 a 60 caracteres)."; }
            if (correo.Length == 0 || correo.Length > 120
                || !System.Text.RegularExpressions.Regex.IsMatch(
                    correo, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
            {
                return "Ingrese un correo electrónico válido.";
            }
            if (documento.Length > 0)
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(documento, "^[0-9]+$"))
                {
                    if (documento.Length != 10 || documento == "0000000000")
                    {
                        return "La cédula debe tener 10 dígitos numéricos.";
                    }
                }
                else if (!System.Text.RegularExpressions.Regex.IsMatch(documento, "^[A-Za-z0-9]{5,20}$"))
                {
                    return "El documento debe ser una cédula de 10 dígitos o un pasaporte válido.";
                }
            }
            return null;
        }

        private void CargarMensajesFlash()
        {
            object exito = TempData[FlashExito];
            object error = TempData[FlashError];
            if (exito != null) { ViewBag.MensajeExito = exito.ToString(); }
            if (error != null) { ViewBag.MensajeError = error.ToString(); }
        }

        private static string Normalizar(string valor)
        {
            return valor == null ? "" : valor.Trim();
        }

        private static string MensajeBaseDatos(SqlException ex)
        {
            if (ex.Number == 2601 || ex.Number == 2627)
            {
                return "Ya existe un cliente con esos datos.";
            }
            return "Error de base de datos: " + ex.Message;
        }
    }
}
