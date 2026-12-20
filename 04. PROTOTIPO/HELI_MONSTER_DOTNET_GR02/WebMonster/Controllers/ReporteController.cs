using System;
using System.Collections.Generic;
using System.Data;
using System.Web.Mvc;
using WebMonster.App_Start;
using WebMonster.Models;

namespace WebMonster.Controllers
{
    /// <summary>
    /// Reportes de impresión del aplicativo (M-08):
    /// - Index: portal "Facturación del pedido" con el combobox de pedidos
    ///   (el pedido se selecciona, nunca se digita su código). Accesible a
    ///   todos los perfiles: cada cuenta ve sus pedidos; los perfiles con la
    ///   opción de reportes ven todos.
    /// - Factura?codigo=NN: factura del pedido (diseño tipo factura),
    ///   accesible a cualquier perfil autenticado.
    /// - Pedidos: listado de pedidos confirmados con filtros de búsqueda.
    /// - Catalogo: listado del catálogo del menú.
    ///
    /// El equivalente de los PDF se resuelve con vistas Razor de impresión
    /// (Ctrl+P → "Guardar como PDF").
    /// </summary>
    [FiltroAutenticacion]
    public class ReporteController : Controller
    {
        private const string OpcionReportes = "011";

        private readonly ReportesRepository reportesRepository = new ReportesRepository();
        private readonly PedidoRepository pedidoRepository = new PedidoRepository();

        /// <summary>Portal de facturación: combobox de pedidos.</summary>
        [HttpGet]
        public ActionResult Index()
        {
            try
            {
                // Los perfiles con la opción de reportes ven todos los
                // pedidos; el resto (clientes) solo los propios.
                if (PermisoMenuAttribute.Puede(this, OpcionReportes))
                {
                    ViewBag.Pedidos = pedidoRepository.ListarTodos();
                }
                else
                {
                    CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada;
                    ViewBag.Pedidos = cuenta != null
                        ? pedidoRepository.ListarPorCliente(cuenta.CodCliente)
                        : new List<PedidoListado>();
                }
            }
            catch (Exception)
            {
                ViewBag.Pedidos = new List<PedidoListado>();
                ViewBag.Error = "No se pudo cargar la lista de pedidos. Revise la conexión con la base de datos.";
            }
            return View();
        }

        /// <summary>Factura de un pedido (diseño tipo factura), para cualquier perfil.</summary>
        [HttpGet]
        public ActionResult Factura(string codigo)
        {
            string cod = Normalizar(codigo);

            // Sin pedido seleccionado se regresa al portal de facturación
            // en lugar de mostrar un error HTTP crudo.
            if (cod.Length == 0)
            {
                return RedirectToAction("Index");
            }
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
                    "No se pudo generar el reporte. Revise la conexión con la base de datos.");
            }
        }

        /// <summary>Reporte de pedidos confirmados con filtros de búsqueda.</summary>
        [HttpGet]
        [PermisoMenu(OpcionReportes)]
        public ActionResult Pedidos(string dia, string documento, string helado,
            string cono, string cliente)
        {
            try
            {
                DataSet datos = reportesRepository.Pedidos(
                    Normalizar(dia), Normalizar(documento),
                    Normalizar(helado), Normalizar(cono), Normalizar(cliente));
                ViewBag.Usuario = CuentaSesion();
                ViewBag.Fecha = FechaServidor();
                ViewBag.Total = datos.Tables["Pedidos"].Rows.Count;
                ViewBag.FiltroDia = Normalizar(dia);
                ViewBag.FiltroDocumento = Normalizar(documento);
                ViewBag.FiltroHelado = Normalizar(helado);
                ViewBag.FiltroCono = Normalizar(cono);
                ViewBag.FiltroCliente = Normalizar(cliente);
                ViewBag.Helados = new CatalogoRepository("HEL").Listar();
                ViewBag.Conos = new CatalogoRepository("CON").Listar();
                ViewBag.Clientes = new ClienteRepository().Listar();
                return View("Pedidos", datos);
            }
            catch (Exception)
            {
                return VistaSinDatos(
                    "No se pudo generar el reporte. Revise la conexión con la base de datos.");
            }
        }

        /// <summary>Reporte del catálogo del menú.</summary>
        [HttpGet]
        [PermisoMenu("012")]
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
