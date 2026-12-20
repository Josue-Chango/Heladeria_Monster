using System;
using System.Collections.Generic;
using System.Data;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// Reportes de impresión del aplicativo (M-08): opción de menú 010/011/012.
    ///
    /// - Index: portal de reportes con el combobox de pedidos (el pedido se
    ///   selecciona, nunca se digita su código).
    /// - Factura?codigo=NN: factura del pedido (tipo factura con datos del
    ///   cliente, helado, cono, extras y fotografía).
    /// - Pedidos: listado de todos los pedidos confirmados.
    /// - Catalogo: listado del catálogo del menú (helados, conos, extras).
    ///
    /// Igual que en el proyecto de referencia, el equivalente de los PDF se
    /// resuelve con vistas Razor de impresión (Ctrl+P → "Guardar como PDF").
    /// </summary>
    [FiltroAutenticacion]
    public class ReporteController : Controller
    {
        private const string OpcionFactura = "010";
        private const string OpcionPedidos = "011";
        private const string OpcionCatalogo = "012";

        private readonly ReportesRepository reportesRepository = new ReportesRepository();
        private readonly PedidoRepository pedidoRepository = new PedidoRepository();

        /// <summary>Portal de reportes (opción 010): combobox de pedidos.</summary>
        [HttpGet]
        [PermisoMenu(OpcionFactura)]
        public ActionResult Index()
        {
            try
            {
                ViewBag.Pedidos = pedidoRepository.ListarTodos();
            }
            catch (Exception)
            {
                ViewBag.Pedidos = new List<PedidoListado>();
                ViewBag.Error = "No se pudo cargar la lista de pedidos. Revise que SQL Server esté activo "
                    + "y la cadena de conexión en Web.config.";
            }
            return View();
        }

        /// <summary>Factura de un pedido (diseño tipo factura).</summary>
        [HttpGet]
        [PermisoMenu(OpcionFactura)]
        public ActionResult Factura(string codigo)
        {
            string cod = Normalizar(codigo);
            if (!System.Text.RegularExpressions.Regex.IsMatch(cod, "^[0-9]{1,10}$"))
            {
                return new HttpStatusCodeResult(400,
                    "Indique un código de pedido válido (solo números).");
            }

            try
            {
                DataSet datos = reportesRepository.Factura(Convert.ToInt64(cod));
                ViewBag.Usuario = CuentaSesion();
                ViewBag.Fecha = FechaServidor();
                return View("Factura", datos);
            }
            catch (InvalidOperationException)
            {
                ViewBag.Usuario = CuentaSesion();
                ViewBag.Fecha = FechaServidor();
                ViewBag.Error = "El pedido " + cod + " no existe. "
                    + "Revise el código o consulte la lista de pedidos.";
                return View("SinDatos");
            }
            catch (Exception)
            {
                return VistaSinDatos(
                    "No se pudo generar el reporte. Revise que SQL Server esté activo "
                    + "y la cadena de conexión en Web.config.");
            }
        }

        /// <summary>Reporte de todos los pedidos confirmados.</summary>
        [HttpGet]
        [PermisoMenu(OpcionPedidos)]
        public ActionResult Pedidos()
        {
            try
            {
                DataSet datos = reportesRepository.Pedidos();
                ViewBag.Usuario = CuentaSesion();
                ViewBag.Fecha = FechaServidor();
                ViewBag.Total = datos.Tables["Pedidos"].Rows.Count;
                return View("Pedidos", datos);
            }
            catch (Exception)
            {
                return VistaSinDatos(
                    "No se pudo generar el reporte. Revise que SQL Server esté activo "
                    + "y la cadena de conexión en Web.config.");
            }
        }

        /// <summary>Reporte del catálogo del menú.</summary>
        [HttpGet]
        [PermisoMenu(OpcionCatalogo)]
        public ActionResult Catalogo()
        {
            try
            {
                DataSet datos = reportesRepository.Catalogo();
                ViewBag.Usuario = CuentaSesion();
                ViewBag.Fecha = FechaServidor();
                ViewBag.Total = datos.Tables["Catalogo"].Rows.Count;
                return View("Catalogo", datos);
            }
            catch (Exception)
            {
                return VistaSinDatos(
                    "No se pudo generar el reporte. Revise que SQL Server esté activo "
                    + "y la cadena de conexión en Web.config.");
            }
        }

        /// <summary>Vista genérica de error para reportes que no pudieron consultar la base.</summary>
        private ActionResult VistaSinDatos(string mensaje)
        {
            ViewBag.Usuario = CuentaSesion();
            ViewBag.Fecha = FechaServidor();
            ViewBag.Error = mensaje;
            return View("SinDatos");
        }

        /// <summary>Nombre del usuario autenticado (parámetro USUARIO del reporte).</summary>
        private static string CuentaSesion()
        {
            CuentaAutenticada cuenta = System.Web.HttpContext.Current.Session["Cuenta"] as CuentaAutenticada;
            return cuenta != null ? cuenta.Nombre() : "";
        }

        /// <summary>Fecha y hora del servidor con zona de Ecuador.</summary>
        private static string FechaServidor()
        {
            try
            {
                var zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                return TimeZoneInfo.ConvertTime(DateTime.Now, zona).ToString("dd/MM/yyyy HH:mm");
            }
            catch (TimeZoneNotFoundException)
            {
                return DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            }
            catch (InvalidTimeZoneException)
            {
                return DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            }
        }

        private static string Normalizar(string valor)
        {
            return valor == null ? "" : valor.Trim();
        }
    }
}
