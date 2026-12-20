using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// CRUD de PERFILES (XEPER_PERFI): opción de menú 014 de Seguridad.
    ///
    /// Mismo patrón del resto de los mantenimientos: listado + formulario en
    /// la misma página, código generado por el servidor a partir de la
    /// descripción (hasta 8 letras, sin duplicados), mensajes flash con
    /// TempData y patrón POST-Redirect-GET.
    ///
    /// Acciones:
    ///   Index (GET)   listado + formulario vacío.
    ///   Nuevo (GET)   formulario vacío para crear.
    ///   Editar (GET)  formulario precargado con el perfil indicado.
    ///   Guardar (POST) inserta o actualiza.
    ///   Eliminar (POST) elimina por código.
    ///   CodigoSugerido (GET, JSON) vista previa del código a asignar.
    ///
    /// Los perfiles se asignan a cuentas en Seguridad ▸ Asignación de
    /// Perfiles y reciben opciones en Seguridad ▸ Menú Dinámico.
    /// </summary>
    [FiltroAutenticacion]
    [PermisoMenu("014")]
    public class PerfilController : Controller
    {
        private const string FlashExito = "PerfilMensajeExito";
        private const string FlashError = "PerfilMensajeError";

        private readonly PerfilRepository perfiles = new PerfilRepository();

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
            return VistaListado(new Perfil { DescPerfil = "", ObservacionesPerfil = "" });
        }

        [HttpGet]
        public ActionResult Editar(string codigo)
        {
            CargarMensajesFlash();
            Perfil perfil = null;
            try
            {
                perfil = Normalizar(codigo).Length == 0
                    ? null
                    : perfiles.BuscarPorCodigo(Normalizar(codigo));
            }
            catch (Exception)
            {
                TempData[FlashError] = "No se pudo conectar con la base de datos. "
                    + "Verifique que SQL Server esté activo y la cadena de conexión en Web.config.";
                return RedirectToAction("Index");
            }

            if (perfil == null)
            {
                TempData[FlashError] = "No se encontró el perfil solicitado.";
                return RedirectToAction("Index");
            }
            return VistaListado(perfil);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Guardar(string txtCodigo, string txtDescripcion,
            string txtObservaciones, string codigoOriginal)
        {
            string descri = Normalizar(txtDescripcion);
            string obser = Normalizar(txtObservaciones);
            string original = Normalizar(codigoOriginal);
            bool esEdicion = original.Length > 0;

            if (descri.Length == 0)
            {
                return DevolverFormulario(null, original,
                    "Ingrese la descripción del perfil: el código se genera a partir de ella.");
            }
            if (descri.Length > 100)
            {
                return DevolverFormulario(null, original,
                    "La descripción del perfil admite hasta 100 caracteres.");
            }
            if (obser.Length > 200)
            {
                return DevolverFormulario(null, original,
                    "Las observaciones admiten hasta 200 caracteres.");
            }

            try
            {
                if (!esEdicion)
                {
                    // El código nunca se digita: se genera desde la descripción.
                    string codigo = perfiles.GenerarCodigo(descri);
                    if (codigo.Length == 0)
                    {
                        return DevolverFormulario(null, original,
                            "No se pudo generar un código de 8 letras para esa descripción: "
                            + "ya existen todas las combinaciones posibles.");
                    }
                    perfiles.Insertar(new Perfil(codigo, descri)
                    {
                        ObservacionesPerfil = obser
                    });
                    TempData[FlashExito] = "Perfil " + codigo + " creado correctamente. "
                        + "El código se generó automáticamente a partir de la descripción.";
                }
                else
                {
                    if (!perfiles.Existe(original))
                    {
                        return DevolverFormulario(null, original,
                            "No se encontró el perfil con código " + original + ".");
                    }
                    perfiles.Actualizar(original, descri, obser);
                    TempData[FlashExito] = "Perfil " + original + " actualizado correctamente.";
                }
            }
            catch (SqlException ex)
            {
                return DevolverFormulario(null, original, MensajeBaseDatos(ex));
            }
            catch (Exception)
            {
                return DevolverFormulario(null, original,
                    "No se pudo conectar con la base de datos. "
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
                if (cod.Length == 0)
                {
                    TempData[FlashError] = "Indique el código del perfil a eliminar.";
                    return RedirectToAction("Index");
                }
                if (perfiles.TieneAsignaciones(cod))
                {
                    TempData[FlashError] = "El perfil " + cod + " tiene opciones o cuentas "
                        + "asignadas: retírelas primero en Asignación de Perfiles / Menú Dinámico.";
                    return RedirectToAction("Index");
                }
                if (perfiles.Eliminar(cod))
                {
                    TempData[FlashExito] = "Perfil " + cod + " eliminado correctamente.";
                }
                else
                {
                    TempData[FlashError] = "No se encontró el perfil con código " + cod + ".";
                }
            }
            catch (SqlException ex)
            {
                TempData[FlashError] = MensajeBaseDatos(ex);
            }
            catch (Exception)
            {
                TempData[FlashError] = "No se pudo conectar con la base de datos. "
                    + "Verifique que SQL Server esté activo y la cadena de conexión en Web.config.";
            }

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Vista previa (JSON) del código que se asignará. El código
        /// definitivo lo vuelve a calcular Guardar en el servidor.
        /// </summary>
        [HttpGet]
        public JsonResult CodigoSugerido(string descripcion)
        {
            string descri = Normalizar(descripcion);
            string codigo;
            try
            {
                codigo = descri.Length == 0 ? string.Empty : perfiles.GenerarCodigo(descri);
            }
            catch (Exception)
            {
                codigo = GeneradorCodigos.DesdeNombre("", descri, 8, candidato => false);
            }
            return Json(new { codigo = codigo }, JsonRequestBehavior.AllowGet);
        }

        private ViewResult VistaListado(Perfil perfil)
        {
            ViewBag.ModoEdicion = perfil != null;
            ViewBag.Perfil = perfil;
            ViewBag.PerfilesLista = perfiles.Listar();
            return View("Index");
        }

        private ActionResult DevolverFormulario(Perfil perfil, string codigoOriginal, string error)
        {
            bool esEdicion = !string.IsNullOrEmpty(codigoOriginal);
            if (perfil == null)
            {
                perfil = new Perfil { DescPerfil = "", ObservacionesPerfil = "" };
            }
            ViewBag.ModoEdicion = esEdicion;
            ViewBag.CodigoOriginal = esEdicion ? codigoOriginal : string.Empty;
            ViewBag.Perfil = perfil;
            ViewBag.PerfilesLista = perfiles.Listar();
            ViewBag.MensajeError = error;
            return View("Index");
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
                return "Ya existe un perfil con el código ingresado.";
            }
            if (ex.Number == 547)
            {
                return "El perfil tiene opciones o cuentas asignadas: retírelas primero.";
            }
            return "Error de base de datos: " + ex.Message;
        }
    }
}
