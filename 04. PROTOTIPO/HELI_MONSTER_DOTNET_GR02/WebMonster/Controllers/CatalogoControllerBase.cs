using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// Controlador base del CRUD del catálogo del menú (helados, conos y
    /// extras). Sigue el patrón del DepartamentoController del proyecto de
    /// referencia: listado + formulario en la misma página, código generado
    /// por el servidor (código de referencia con prefijo HEL-/CON-/EXT-),
    /// mensajes flash con TempData y patrón POST-Redirect-GET.
    ///
    /// Acciones:
    ///   Index (GET)   listado + formulario vacío.
    ///   Nuevo (GET)   formulario vacío para crear.
    ///   Editar (GET)  formulario precargado con la opción indicada.
    ///   Guardar (POST) inserta o actualiza.
    ///   Eliminar (POST) elimina por código.
    ///   CodigoSugerido (GET, JSON) vista previa del código a asignar.
    /// </summary>
    [FiltroAutenticacion]
    public abstract class CatalogoControllerBase : Controller
    {
        protected abstract string Tipo { get; }          // "HEL" | "CON" | "EXT"
        protected abstract string NombreEntidad { get; } // "Helado" | "Cono" | "Extra"

        private CatalogoRepository Repositorio()
        {
            return new CatalogoRepository(Tipo);
        }

        [HttpGet]
        public ActionResult Index()
        {
            CargarMensajesFlash();
            return VistaListado();
        }

        [HttpGet]
        public ActionResult Nuevo()
        {
            CargarMensajesFlash();
            ViewBag.ModoEdicion = false;
            ViewBag.Opcion = new OpcionCatalogo { Activo = true };
            ViewBag.Opciones = Repositorio().Listar();
            ViewBag.Imagenes = ImagenesDisponibles();
            return View("Index");
        }

        [HttpGet]
        public ActionResult Editar(string codigo)
        {
            CargarMensajesFlash();
            OpcionCatalogo opcion = null;
            try
            {
                int codigoNumerico;
                if (int.TryParse(Normalizar(codigo), out codigoNumerico))
                {
                    var repositorio = Repositorio();
                    opcion = repositorio.Listar().FirstOrDefault(o => o.Codigo == codigoNumerico);
                }
            }
            catch (Exception)
            {
                TempData[FlashError] = "No se pudo conectar con la base de datos. "
                    + "Verifique que SQL Server esté activo y la cadena de conexión en Web.config.";
                return RedirectToAction("Index");
            }

            if (opcion == null)
            {
                TempData[FlashError] = "No se encontró la opción solicitada.";
                return RedirectToAction("Index");
            }

            ViewBag.ModoEdicion = true;
            ViewBag.Opcion = opcion;
            ViewBag.Opciones = Repositorio().Listar();
            ViewBag.Imagenes = ImagenesDisponibles();
            return View("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Guardar(string txtCodigo, string txtNombre, string cmbImagen,
            string chkActivo, string codigoOriginal, HttpPostedFileBase fotoNueva, string txtPrecio)
        {
            string nombre = Normalizar(txtNombre);
            string imagen = Normalizar(cmbImagen);
            string original = Normalizar(codigoOriginal);
            bool esEdicion = original.Length > 0;
            bool activo = !string.IsNullOrEmpty(chkActivo);
            var repositorio = Repositorio();

            if (nombre.Length == 0)
            {
                return DevolverFormulario(null, original,
                    "Ingrese el nombre de la opción: el código de referencia se genera a partir de él.");
            }
            if (nombre.Length > 40)
            {
                return DevolverFormulario(null, original,
                    "El nombre de la opción admite hasta 40 caracteres.");
            }

            // El precio es obligatorio: la factura y el carrito lo usan.
            decimal? precioLeido = Formateador.Precio(txtPrecio);
            if (!precioLeido.HasValue)
            {
                return DevolverFormulario(null, original,
                    "Ingrese un precio válido (mayor a 0 y hasta 999.99). Ej.: 1.50");
            }
            decimal precio = precioLeido.Value;
            if (precio <= 0 || precio > 999.99m)
            {
                return DevolverFormulario(null, original,
                    "El precio debe ser mayor a 0 y hasta 999.99.", precio);
            }

            // La imagen puede elegirse del catálogo o subirse desde el equipo.
            if (fotoNueva != null && fotoNueva.ContentLength > 0)
            {
                string errorImagen;
                string nombreGuardado;
                if (!GuardarImagenNueva(fotoNueva, nombre, out nombreGuardado, out errorImagen))
                {
                    return DevolverFormulario(null, original, errorImagen, precio);
                }
                imagen = nombreGuardado;
            }

            if (imagen.Length == 0)
            {
                return DevolverFormulario(null, original,
                    "Seleccione la imagen representativa de la opción o suba una nueva.", precio);
            }

            try
            {
                if (!esEdicion)
                {
                    // El código de referencia nunca se digita: se genera a
                    // partir del nombre con el prefijo del tipo.
                    string codref = repositorio.GenerarCodref(nombre);
                    if (codref.Length == 0)
                    {
                        return DevolverFormulario(null, original,
                            "No se pudo generar un código de referencia para ese nombre: "
                            + "ya existen todas las combinaciones posibles.", precio);
                    }
                    repositorio.Insertar(new OpcionCatalogo
                    {
                        CodRef = codref,
                        Nombre = nombre,
                        Imagen = imagen,
                        Precio = precio,
                        Activo = activo
                    });
                    TempData[FlashExito] = NombreEntidad + " " + codref + " creado correctamente. "
                        + "El código de referencia se generó automáticamente.";
                }
                else
                {
                    int codigo;
                    if (!int.TryParse(original, out codigo) || !repositorio.Existe(codigo))
                    {
                        return DevolverFormulario(null, original,
                            "No se encontró la opción con código " + original + ".");
                    }
                    repositorio.Actualizar(codigo, nombre, imagen, activo, precio);
                    TempData[FlashExito] = NombreEntidad + " " + original + " actualizado correctamente.";
                }
            }
            catch (SqlException ex)
            {
                return DevolverFormulario(null, original, MensajeBaseDatos(ex), precio);
            }
            catch (Exception)
            {
                return DevolverFormulario(null, original,
                    "No se pudo conectar con la base de datos. "
                    + "Verifique que SQL Server esté activo y la cadena de conexión en Web.config.", precio);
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
                int codigoNumerico;
                if (!int.TryParse(cod, out codigoNumerico))
                {
                    TempData[FlashError] = "Indique el código de la opción a eliminar.";
                    return RedirectToAction("Index");
                }
                if (Repositorio().Eliminar(codigoNumerico))
                {
                    TempData[FlashExito] = NombreEntidad + " " + cod + " eliminado correctamente.";
                }
                else
                {
                    TempData[FlashError] = "No se encontró la opción con código " + cod + ".";
                }
            }
            catch (SqlException ex)
            {
                // La opción puede estar referenciada por pedidos registrados.
                if (ex.Number == 547)
                {
                    TempData[FlashError] = "La opción tiene pedidos registrados: "
                        + "no se puede eliminar. Desmárquela como inactiva en su lugar.";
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

        /// <summary>
        /// Guarda una imagen subida por el usuario en resources/catalogo con
        /// un nombre seguro basado en la pestaña y el nombre de la opción
        /// (ej.: helado_mora_nueva.jpg). Solo admite JPG, PNG y WEBP de hasta
        /// 5 MB. Devuelve true y el nombre guardado, o false y el mensaje.
        /// </summary>
        private bool GuardarImagenNueva(HttpPostedFileBase archivo, string nombreOpcion,
            out string nombreGuardado, out string error)
        {
            nombreGuardado = null;
            error = null;

            string nombreArchivo = Path.GetFileName(archivo.FileName ?? "");
            string extension = (Path.GetExtension(nombreArchivo) ?? "").ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png" && extension != ".webp")
            {
                error = "La imagen debe ser JPG, PNG o WEBP.";
                return false;
            }
            if (archivo.ContentLength > 5 * 1024 * 1024)
            {
                error = "La imagen supera el tamaño máximo de 5 MB.";
                return false;
            }

            try
            {
                string carpeta = Server.MapPath("~/resources/catalogo");
                Directory.CreateDirectory(carpeta);

                // Nombre seguro: prefijo de la pestaña + slug del nombre + número.
                string slug = GeneradorCodigos.SoloLetras(nombreOpcion).ToLowerInvariant();
                if (slug.Length == 0)
                {
                    slug = "opcion";
                }
                string prefijoImagen;
                switch (Tipo)
                {
                    case "HEL": prefijoImagen = "helado_"; break;
                    case "CON": prefijoImagen = "cono_"; break;
                    default: prefijoImagen = "extra_"; break;
                }
                string baseNombre = prefijoImagen + slug + "_nueva" + extension;
                string destino = Path.Combine(carpeta, baseNombre);
                int intento = 1;
                while (System.IO.File.Exists(destino))
                {
                    intento++;
                    baseNombre = prefijoImagen + slug + "_nueva" + intento + extension;
                    destino = Path.Combine(carpeta, baseNombre);
                }
                archivo.SaveAs(destino);
                nombreGuardado = "catalogo/" + baseNombre;
                return true;
            }
            catch (Exception)
            {
                error = "No fue posible guardar la imagen en el almacenamiento del aplicativo.";
                return false;
            }
        }

        /// <summary>
        /// Vista previa (JSON) del código de referencia que se asignará,
        /// usada por el campo de solo lectura del formulario. El código
        /// definitivo lo vuelve a calcular Guardar en el servidor.
        /// </summary>
        [HttpGet]
        public JsonResult CodigoSugerido(string descripcion)
        {
            string nombre = Normalizar(descripcion);
            string codigo = nombre.Length == 0 ? string.Empty : Repositorio().GenerarCodref(nombre);
            return Json(new { codigo = codigo }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// Imágenes disponibles para el combobox del formulario, filtradas
        /// por la pestaña: en helados solo imágenes de helados, en conos solo
        /// de conos y en extras solo de extras.
        /// </summary>
        protected List<string> ImagenesDisponibles()
        {
            string prefijoImagen;
            switch (Tipo)
            {
                case "HEL": prefijoImagen = "helado_"; break;
                case "CON": prefijoImagen = "cono_"; break;
                default: prefijoImagen = "extra_"; break;
            }
            List<string> imagenes = new List<string>();
            string carpeta = Server.MapPath("~/resources/catalogo");
            try
            {
                if (Directory.Exists(carpeta))
                {
                    imagenes.AddRange(Directory.GetFiles(carpeta)
                        .Select(Path.GetFileName)
                        .Where(a => a.StartsWith(prefijoImagen, StringComparison.OrdinalIgnoreCase)
                                 && (a.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)
                                     || a.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                                     || a.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                                     || a.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
                        .OrderBy(a => a));
                }
            }
            catch (Exception)
            {
                // Sin carpeta de imágenes el combobox queda vacío.
            }
            return imagenes;
        }

        private ActionResult DevolverFormulario(OpcionCatalogo opcion, string codigoOriginal, string error)
        {
            return DevolverFormulario(opcion, codigoOriginal, error, null);
        }

        private ActionResult DevolverFormulario(OpcionCatalogo opcion, string codigoOriginal,
            string error, decimal? precio)
        {
            bool esEdicion = !string.IsNullOrEmpty(codigoOriginal);
            if (opcion == null)
            {
                opcion = new OpcionCatalogo { Activo = true };
            }
            if (precio.HasValue)
            {
                opcion.Precio = precio.Value;
            }
            ViewBag.ModoEdicion = esEdicion;
            ViewBag.CodigoOriginal = esEdicion ? codigoOriginal : string.Empty;
            ViewBag.Opcion = opcion;
            ViewBag.Opciones = Repositorio().Listar();
            ViewBag.Imagenes = ImagenesDisponibles();
            ViewBag.MensajeError = error;
            return View("Index");
        }

        private ViewResult VistaListado()
        {
            ViewBag.ModoEdicion = ViewBag.ModoEdicion ?? false;
            ViewBag.CodigoOriginal = ViewBag.CodigoOriginal ?? string.Empty;
            ViewBag.Opcion = ViewBag.Opcion ?? new OpcionCatalogo { Activo = true };
            ViewBag.Opciones = Repositorio().Listar();
            ViewBag.Imagenes = ImagenesDisponibles();
            return View("Index");
        }

        private void CargarMensajesFlash()
        {
            object exito = TempData[FlashExito];
            object error = TempData[FlashError];

            if (exito != null)
            {
                ViewBag.MensajeExito = exito.ToString();
            }
            if (error != null)
            {
                ViewBag.MensajeError = error.ToString();
            }
        }

        protected const string FlashExito = "CatalogoMensajeExito";
        protected const string FlashError = "CatalogoMensajeError";

        private static string Normalizar(string valor)
        {
            return valor == null ? "" : valor.Trim();
        }

        /// <summary>Traduce los errores de base de datos más comunes del CRUD.</summary>
        private static string MensajeBaseDatos(SqlException ex)
        {
            if (ex.Number == 2601 || ex.Number == 2627)
            {
                return "Ya existe una opción con el código ingresado.";
            }
            return "Error de base de datos: " + ex.Message;
        }
    }
}
