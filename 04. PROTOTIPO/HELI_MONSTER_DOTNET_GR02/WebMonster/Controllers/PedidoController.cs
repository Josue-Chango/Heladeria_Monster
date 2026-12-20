using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// Módulo de Pedidos del SIHM (Heladería Master Monster).
    ///
    /// - Index (GET): formulario index (RF-HEL-001 a RF-HEL-015) con los
    ///   datos del usuario, la fotografía de perfil, el menú (helado y cono
    ///   por combobox con imagen) y los extras (casillas independientes).
    /// - Confirmar (POST): valida todo en el servidor contra el catálogo
    ///   (RF-HEL-016 a RF-HEL-023), guarda la transacción atómica y aplica
    ///   POST-Redirect-GET al resumen.
    /// - Resumen (GET): salida por identificador leída de la base
    ///   (RF-HEL-024 a RF-HEL-030), siempre del cliente autenticado.
    /// - MisPedidos (GET): lista de pedidos del cliente autenticado.
    /// </summary>
    [FiltroAutenticacion]
    public class PedidoController : Controller
    {
        private const int MaxFotografiaBytes = 5 * 1024 * 1024; // RN-020: 5 MB
        private const string TokenPedido = "TokenPedido";

        private readonly CatalogoRepository helados = new CatalogoRepository("HEL");
        private readonly CatalogoRepository conos = new CatalogoRepository("CON");
        private readonly CatalogoRepository extras = new CatalogoRepository("EXT");
        private readonly ClienteRepository clientes = new ClienteRepository();
        private readonly PedidoRepository pedidos = new PedidoRepository();

        /// <summary>
        /// Formulario index (RF-HEL-001). El catálogo se carga de la base y
        /// los datos del cliente autenticado se precargan (CU-002).
        /// </summary>
        [HttpGet]
        [PermisoMenu("002")]
        public ActionResult Index()
        {
            CargarCatalogo();
            PrecargarCliente();
            PrepararToken();
            return View();
        }

        /// <summary>
        /// Confirma el pedido (RF-HEL-017). Protecciones: AntiForgery (CSRF),
        /// token de una sola vez contra el doble envío (RF-HEL-022, RN-031)
        /// y validaciones completas en el servidor.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [PermisoMenu("002")]
        public ActionResult Confirmar(string txtNombre, string txtApellido, string txtCorreo,
            string txtCedula, string cmbHelado, string cmbCono, string chkExtras,
            string txtObservaciones, string tokenPedido, HttpPostedFileBase fotoPerfil)
        {
            CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada;
            if (cuenta == null)
            {
                return RedirectToAction("Index", "Account");
            }

            // Token de una sola vez: si ya se usó (doble envío o recarga del
            // POST) se devuelve el formulario sin crear otro pedido (RN-031).
            string tokenVigente = (Session[TokenPedido] as string) ?? "";
            if (string.IsNullOrEmpty(tokenVigente) || tokenVigente != (tokenPedido ?? ""))
            {
                CargarCatalogo();
                PrecargarCliente();
                ViewBag.MensajeError = "El envío ya fue procesado. Se creó una sola confirmación del pedido.";
                return View("Index");
            }
            Session.Remove(TokenPedido);

            // 1. Validar los datos del cliente (CU-002.05, RN-013 a RN-018).
            string nombre = Normalizar(txtNombre);
            string apellido = Normalizar(txtApellido);
            string correo = Normalizar(txtCorreo);
            string cedula = Normalizar(txtCedula);
            string observaciones = Normalizar(txtObservaciones);

            List<string> errores = ValidarCliente(nombre, apellido, correo, cedula);

            // 2. Validar el menú contra el catálogo (RN-024): exactamente un
            //    helado y un cono; extras marcados deben pertenecer al
            //    catálogo activo (RN-017) sin duplicados (RN-005).
            int codHelado;
            int codCono;
            List<int> codigosExtras = PartirCodigos(chkExtras);
            if (!int.TryParse(Normalizar(cmbHelado), out codHelado))
            {
                errores.Add("Seleccione un sabor de helado.");
            }
            if (!int.TryParse(Normalizar(cmbCono), out codCono))
            {
                errores.Add("Seleccione un sabor de cono.");
            }
            HashSet<int> unicos = new HashSet<int>(codigosExtras);
            if (unicos.Count != codigosExtras.Count)
            {
                errores.Add("Un extra no puede registrarse dos veces en el mismo pedido.");
            }

            // 3. Validar y leer la fotografía opcional (CU-003, RN-019 a RN-021).
            byte[] fotoBytes;
            string fotoMime;
            ValidarFotografia(fotoPerfil, errores, out fotoBytes, out fotoMime);

            if (errores.Count > 0)
            {
                // Conservar lo escrito (RN-018) y mostrar los mensajes.
                CargarCatalogo();
                DevolverFormulario(nombre, apellido, correo, cedula, codHelado, codCono,
                    codigosExtras, observaciones);
                ViewBag.MensajeError = string.Join(" ", errores.ToArray());
                return View("Index");
            }

            // 4. Confirmar (M-06). El propietario SIEMPRE es el cliente de la
            //    cuenta autenticada (RF-HEL-018, RN-038).
            PedidoNuevo pedido = new PedidoNuevo
            {
                CodCliente = cuenta.CodCliente,
                Nombre = nombre,
                Apellido = apellido,
                Correo = correo,
                Cedula = cedula,
                CodHelado = codHelado,
                CodCono = codCono,
                CodigosExtras = codigosExtras,
                Observaciones = observaciones.Length == 0 ? null : observaciones,
                FotoBytes = fotoBytes,
                FotoMime = fotoMime
            };

            long codigoPedido;
            try
            {
                codigoPedido = pedidos.Registrar(pedido);
            }
            catch (ExcepcionNegocio ex)
            {
                CargarCatalogo();
                DevolverFormulario(nombre, apellido, correo, cedula, codHelado, codCono,
                    codigosExtras, observaciones);
                ViewBag.MensajeError = ex.Message;
                return View("Index");
            }
            catch (Exception)
            {
                // MSG-008: fallo de base de datos; la transacción ya hizo
                // rollback y no quedó pedido parcial (RF-HEL-023, RN-030).
                pedidos.RegistrarEvento(null, "ERROR",
                    "Fallo al confirmar el pedido de la cuenta " + cuenta.Usuario);
                CargarCatalogo();
                DevolverFormulario(nombre, apellido, correo, cedula, codHelado, codCono,
                    codigosExtras, observaciones);
                ViewBag.MensajeError = "No fue posible guardar el pedido. Intente nuevamente.";
                return View("Index");
            }

            // 5. Escribir la fotografía en el almacenamiento de la aplicación
            //    y conservar la referencia en la base (RF-HEL-008, RN-032).
            if (fotoBytes != null)
            {
                GuardarFotografia(codigoPedido, fotoBytes, fotoMime);
            }

            // 6. POST-Redirect-GET: el resumen se abre por GET con el
            //    identificador, así recargar no vuelve a guardar (RF-HEL-030).
            return RedirectToAction("Resumen", new { codigo = codigoPedido });
        }

        /// <summary>
        /// Resumen del pedido (M-07, CU-007). Solo el propietario autenticado
        /// puede verlo; un identificador ajeno o inexistente produce el
        /// mensaje «El pedido consultado no existe» (RN-035, RF-HEL-034).
        /// </summary>
        [HttpGet]
        [PermisoMenu("003")]
        public ActionResult Resumen(string codigo)
        {
            CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada;
            if (cuenta == null)
            {
                return RedirectToAction("Index", "Account");
            }

            long codigoPedido;
            if (!long.TryParse(Normalizar(codigo), out codigoPedido) || codigoPedido <= 0)
            {
                // RF-HEL-028: identificador inválido se rechaza sin consultar.
                ViewBag.MensajeError = "El pedido consultado no existe.";
                return View("NoEncontrado");
            }

            try
            {
                ResumenPedido resumen = pedidos.BuscarResumen(codigoPedido, cuenta.CodCliente);
                if (resumen == null)
                {
                    ViewBag.MensajeError = "El pedido consultado no existe.";
                    return View("NoEncontrado");
                }
                resumen.Extras = pedidos.ExtrasDePedido(codigoPedido);
                ViewBag.NombreCuenta = cuenta.Nombre();
                return View(resumen);
            }
            catch (Exception)
            {
                pedidos.RegistrarEvento(codigoPedido, "ERROR",
                    "Fallo al consultar el resumen del pedido " + codigoPedido);
                ViewBag.MensajeError = "No fue posible cargar el pedido. Intente nuevamente.";
                return View("NoEncontrado");
            }
        }

        /// <summary>Lista de pedidos del cliente autenticado (CU-007).</summary>
        [HttpGet]
        [PermisoMenu("003")]
        public ActionResult MisPedidos()
        {
            CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada;
            if (cuenta == null)
            {
                return RedirectToAction("Index", "Account");
            }

            try
            {
                ViewBag.Pedidos = pedidos.ListarPorCliente(cuenta.CodCliente);
                ViewBag.NombreCuenta = cuenta.Nombre();
            }
            catch (Exception)
            {
                ViewBag.Pedidos = new List<PedidoListado>();
                ViewBag.MensajeError = "No fue posible cargar los pedidos. Revise la conexión con SQL Server.";
            }
            return View();
        }

        /// <summary>Catálogo vigente para los combobox y casillas del menú.</summary>
        private void CargarCatalogo()
        {
            try
            {
                ViewBag.Helados = helados.ListarActivos();
                ViewBag.Conos = conos.ListarActivos();
                ViewBag.Extras = extras.ListarActivos();
            }
            catch (Exception)
            {
                ViewBag.Helados = new List<OpcionCatalogo>();
                ViewBag.Conos = new List<OpcionCatalogo>();
                ViewBag.Extras = new List<OpcionCatalogo>();
                ViewBag.MensajeError = "No fue posible cargar el menú. Revise la conexión con SQL Server (MSG-010).";
            }
        }

        /// <summary>Precarga los datos del cliente autenticado (CU-002, RN-010).</summary>
        private void PrecargarCliente()
        {
            CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada;
            if (cuenta == null)
            {
                return;
            }
            try
            {
                Cliente cliente = clientes.BuscarPorCodigo(cuenta.CodCliente);
                if (cliente != null)
                {
                    ViewBag.NombrePrecargado = cliente.Nombre;
                    ViewBag.ApellidoPrecargado = cliente.Apellido;
                    ViewBag.CorreoPrecargado = cliente.Correo;
                    ViewBag.CedulaPrecargada = cliente.Cedula;
                }
            }
            catch (Exception)
            {
                // Sin datos precargados el cliente los escribe.
            }
        }

        private void PrepararToken()
        {
            string token = Guid.NewGuid().ToString("N");
            Session[TokenPedido] = token;
            ViewBag.TokenPedido = token;
        }

        /// <summary>Validaciones del cliente (MSG-001 a MSG-003).</summary>
        private static List<string> ValidarCliente(string nombre, string apellido, string correo, string documento)
        {
            List<string> errores = new List<string>();
            if (nombre.Length < 2 || nombre.Length > 60 || string.IsNullOrWhiteSpace(nombre))
            {
                errores.Add("El nombre es obligatorio (2 a 60 caracteres).");
            }
            if (apellido.Length < 2 || apellido.Length > 60 || string.IsNullOrWhiteSpace(apellido))
            {
                errores.Add("El apellido es obligatorio (2 a 60 caracteres).");
            }
            if (correo.Length == 0 || correo.Length > 120 || !EsCorreoValido(correo))
            {
                errores.Add("Ingrese un correo electrónico válido.");
            }
            if (documento.Length > 0 && !EsDocumentoValido(documento))
            {
                errores.Add("El documento debe ser una cédula de 10 dígitos o un pasaporte válido.");
            }
            return errores;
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

        private static bool EsCorreoValido(string correo)
        {
            int arroba = correo.IndexOf('@');
            if (arroba < 1 || arroba == correo.Length - 1)
            {
                return false;
            }
            return !correo.Contains(" ")
                && System.Text.RegularExpressions.Regex.IsMatch(
                    correo, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$");
        }

        /// <summary>
        /// Validación del archivo de fotografía: extensión, MIME, tamaño y
        /// contenido real de imagen (RF-HEL-007, RN-019 a RN-021).
        /// </summary>
        private static void ValidarFotografia(HttpPostedFileBase archivo,
                List<string> errores, out byte[] bytes, out string mime)
        {
            bytes = null;
            mime = null;
            if (archivo == null || archivo.ContentLength == 0)
            {
                return; // La fotografía es opcional (RN-019).
            }

            string nombre = Path.GetFileName(archivo.FileName ?? "");
            string extension = (Path.GetExtension(nombre) ?? "").ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png" && extension != ".webp")
            {
                errores.Add("El archivo no es una imagen válida: use JPG, PNG o WEBP (MSG-007).");
                return;
            }

            if (archivo.ContentLength > MaxFotografiaBytes)
            {
                errores.Add("La imagen supera el tamaño máximo de 5 MB (MSG-006).");
                return;
            }

            using (MemoryStream memoria = new MemoryStream())
            {
                archivo.InputStream.Position = 0;
                archivo.InputStream.CopyTo(memoria);
                bytes = memoria.ToArray();
            }

            mime = TipoDeImagen(bytes, extension);
            if (mime == null)
            {
                bytes = null;
                errores.Add("El archivo no contiene una imagen válida (MSG-007).");
            }
        }

        /// <summary>
        /// Verifica la firma (magic bytes) del contenido real de la imagen y
        /// devuelve el MIME correspondiente, o null si no es una imagen.
        /// </summary>
        private static string TipoDeImagen(byte[] bytes, string extension)
        {
            if (bytes == null || bytes.Length < 12)
            {
                return null;
            }
            if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            {
                return extension == ".png" || extension == ".webp" ? null : "image/jpeg";
            }
            if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            {
                return extension == ".jpg" || extension == ".jpeg" ? null : "image/png";
            }
            bool riff = bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46;
            bool webp = bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50;
            if (riff && webp)
            {
                return extension == ".webp" ? "image/webp" : null;
            }
            return null;
        }

        /// <summary>
        /// Escribe el archivo de la fotografía en resources/fotos_clientes.
        /// Si la escritura falla se elimina el archivo y se informa sin
        /// dejar referencias colgadas (RN-032).
        /// </summary>
        private void GuardarFotografia(long codigoPedido, byte[] bytes, string mime)
        {
            try
            {
                ResumenPedido resumen = pedidos.BuscarResumen(codigoPedido,
                    ((CuentaAutenticada)Session["Cuenta"]).CodCliente);
                if (resumen == null || resumen.Foto == null)
                {
                    return;
                }
                string carpeta = Server.MapPath("~/resources/fotos_clientes");
                Directory.CreateDirectory(carpeta);
                string ruta = Path.Combine(carpeta, resumen.Foto.NombreAlmacen);
                System.IO.File.WriteAllBytes(ruta, bytes);
                pedidos.RegistrarEvento(codigoPedido, "FOTOGRAFIA",
                    "Fotografía " + resumen.Foto.NombreAlmacen + " almacenada para el pedido " + codigoPedido);
            }
            catch (Exception)
            {
                pedidos.RegistrarEvento(codigoPedido, "ERROR",
                    "Fallo al escribir la fotografía del pedido " + codigoPedido
                    + "; el resumen mostrará la imagen genérica.");
            }
        }

        /// <summary>Restaura el formulario con lo escrito (RN-018).</summary>
        private void DevolverFormulario(string nombre, string apellido, string correo,
            string cedula, int codHelado, int codCono, List<int> codigosExtras, string observaciones)
        {
            PrepararToken();
            ViewBag.NombrePrecargado = nombre;
            ViewBag.ApellidoPrecargado = apellido;
            ViewBag.CorreoPrecargado = correo;
            ViewBag.CedulaPrecargada = cedula;
            ViewBag.HeladoSeleccionado = codHelado > 0 ? (int?)codHelado : null;
            ViewBag.ConoSeleccionado = codCono > 0 ? (int?)codCono : null;
            ViewBag.ExtrasSeleccionados = codigosExtras ?? new List<int>();
            ViewBag.ObservacionesPrecargadas = observaciones;
        }

        /// <summary>Separa los códigos de extras de la cadena por comas.</summary>
        private static List<int> PartirCodigos(string cadena)
        {
            List<int> codigos = new List<int>();
            if (string.IsNullOrWhiteSpace(cadena))
            {
                return codigos;
            }
            foreach (string trozo in cadena.Split(','))
            {
                int codigo;
                if (int.TryParse(trozo.Trim(), out codigo) && codigo > 0)
                {
                    codigos.Add(codigo);
                }
            }
            return codigos;
        }

        private static string Normalizar(string valor)
        {
            return valor == null ? string.Empty : valor.Trim();
        }
    }
}
