using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace WebMonster.Models
{
    /// <summary>
    /// Catálogo de enlaces y secciones del menú dinámico de la Heladería.
    ///
    /// La tabla XEOPC_OPCIO guarda las opciones con código, sistema y
    /// descripción, pero sin URL; la barra de menú asocia cada código con la
    /// acción del controlador correspondiente de este aplicativo. Una opción
    /// sin entrada en el mapa se dibuja deshabilitada (pantalla «Módulo en
    /// desarrollo»).
    ///
    /// Estructura de pestañas (XESIS_SISTE):
    ///   P = Pedidos    C = Catálogo
    ///   S = Seguridad  R = Reportes    H = Ayuda
    /// </summary>
    public static class EnlacesMenu
    {
        /** Mapa no modificable código de opción (XEOPC_CODIGO) -> ruta interna. */
        private static readonly Dictionary<string, string> ENLACES = CrearEnlaces();

        /** Mapa no modificable código de opción -> sección dentro de la pestaña. */
        private static readonly Dictionary<string, string> SECCIONES = CrearSecciones();

        private static Dictionary<string, string> CrearEnlaces()
        {
            Dictionary<string, string> mapa = new Dictionary<string, string>(StringComparer.Ordinal);
            // Pedidos
            mapa["001"] = "/Bienvenida";               // Inicio
            mapa["002"] = "/Pedido";                   // Registrar pedido (index)
            mapa["003"] = "/Pedido/MisPedidos";        // Mis pedidos (consulta)
            // Catálogo
            mapa["004"] = "/Helado";                   // Mantenimiento de helados
            mapa["005"] = "/Cono";                     // Mantenimiento de conos
            mapa["006"] = "/Extra";                    // Mantenimiento de extras
            mapa["007"] = "/Cliente";                  // Mantenimiento de clientes
            // Seguridad
            mapa["008"] = "/AsignarPerfil";            // Asignación de perfiles
            mapa["009"] = "/MenuDinamico";             // Menú dinámico (permisos)
            mapa["014"] = "/Perfil";                   // Mantenimiento de perfiles
            // Reportes
            mapa["010"] = "/Reporte/Factura";          // Factura del pedido
            mapa["011"] = "/Reporte/Pedidos";          // Reporte de pedidos
            mapa["012"] = "/Reporte/Catalogo";         // Reporte de catálogo
            // Ayuda
            mapa["013"] = null;                        // Ayuda en línea (futuro)
            return mapa;
        }

        private static Dictionary<string, string> CrearSecciones()
        {
            Dictionary<string, string> mapa = new Dictionary<string, string>(StringComparer.Ordinal);
            mapa["002"] = "Procesos";
            mapa["003"] = "Procesos";
            mapa["004"] = "Administración de tablas básicas";
            mapa["005"] = "Administración de tablas básicas";
            mapa["006"] = "Administración de tablas básicas";
            mapa["007"] = "Administración de tablas básicas";
            mapa["008"] = "Administración de tablas básicas";
            mapa["009"] = "Administración de tablas básicas";
            mapa["014"] = "Administración de tablas básicas";
            mapa["010"] = "Reportes";
            mapa["011"] = "Reportes";
            mapa["012"] = "Reportes";
            mapa["013"] = "Ayuda en línea";
            // 001 y 013 son opciones sueltas sin sección.
            return mapa;
        }

        /// <summary>
        /// Devuelve la ruta del aplicativo asociada a una opción de menú,
        /// o null si la opción no tiene módulo asociado.
        /// </summary>
        public static string EnlaceDe(string codOpcion)
        {
            if (codOpcion == null)
            {
                return null;
            }
            string enlace;
            return ENLACES.TryGetValue(codOpcion.Trim(), out enlace) ? enlace : null;
        }

        /// <summary>
        /// Devuelve la sección de la pestaña a la que pertenece la opción,
        /// o cadena vacía si va suelta.
        /// </summary>
        public static string SeccionDe(string codOpcion)
        {
            if (codOpcion == null)
            {
                return "";
            }
            string seccion;
            return SECCIONES.TryGetValue(codOpcion.Trim(), out seccion) ? seccion : "";
        }

        /// <summary>
        /// Orden de la sección dentro de la pestaña (menor aparece primero):
        /// tablas básicas, procesos, reportes; las sueltas van primero.
        /// </summary>
        public static int OrdenSeccion(string seccion)
        {
            if (string.IsNullOrEmpty(seccion))
            {
                return 0;
            }
            switch (seccion)
            {
                case "Administración de tablas básicas": return 1;
                case "Procesos": return 2;
                case "Reportes": return 3;
                case "Ayuda en línea": return 4;
                default: return 5;
            }
        }
    }
}
