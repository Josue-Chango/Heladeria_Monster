using System;
using System.Collections.Generic;

namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Catálogo de enlaces y secciones del menú dinámico.
    ///
    /// El diagrama de Seguridad guarda las opciones (XEOPC_OPCIO) con código,
    /// sistema y descripción, pero sin URL; la barra de menú asocia cada
    /// código de opción con la acción del controlador correspondiente de este
    /// aplicativo. Una opción sin entrada en el mapa se dibuja deshabilitada
    /// (pantalla «Módulo en desarrollo»).
    ///
    /// Además asocia cada opción a la SECCIÓN dentro de la pestaña de su
    /// sistema (Administración de tablas básicas, Procesos, Reportes...), con
    /// el orden en que deben aparecer, para dibujar la barra como la maqueta
    /// del Menú Dinámico: pestañas ARCHIVO / PERSONAL / FINANZAS / SEGURIDAD /
    /// GESTIÓN HOSPITALARIA / AYUDA con sus secciones desplegadas.
    ///
    /// Estructura de pestañas (XESIS_SISTE):
    ///   A = Archivo   P = Personal   F = Finanzas
    ///   S = Seguridad G = Gestión Hospitalaria   Y = Ayuda
    ///
    /// Port del EnlacesMenu.java del módulo de Menú Dinámico en Java.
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
            // Archivo
            mapa["001"] = null;                     // Conectar (el login es la entrada del aplicativo)
            mapa["010"] = null;                     // Importar datos
            mapa["011"] = null;                     // Exportar datos
            // El cierre de sesión está en el menú del nombre del usuario.
            // Personal
            mapa["005"] = "/Cargo";
            mapa["006"] = "/Departamento";
            mapa["007"] = "/Empleado";
            mapa["013"] = null;                     // Rol de pagos
            mapa["008"] = "/Reporte";
            // Seguridad
            mapa["002"] = "/AsignarPerfil";
            mapa["003"] = "/MenuDinamico";
            mapa["014"] = null;                     // Cambiar contraseña
            // Gestión Hospitalaria
            mapa["015"] = null;                     // Hospital
            mapa["016"] = null;                     // Especialidades
            mapa["017"] = null;                     // Médicos
            mapa["018"] = null;                     // Asignar citas
            mapa["004"] = null;                     // Historia clínica
            // Finanzas
            mapa["019"] = null;                     // Bancos
            mapa["020"] = null;                     // Plan de cuentas
            mapa["021"] = null;                     // Pacientes
            mapa["022"] = null;                     // Emitir factura
            // Ayuda
            mapa["023"] = null;                     // Ayuda en línea
            return mapa;
        }

        private static Dictionary<string, string> CrearSecciones()
        {
            Dictionary<string, string> mapa = new Dictionary<string, string>(StringComparer.Ordinal);
            mapa["005"] = "Administración de tablas básicas";
            mapa["006"] = "Administración de tablas básicas";
            mapa["007"] = "Administración de tablas básicas";
            mapa["013"] = "Procesos";
            mapa["008"] = "Reportes";
            mapa["002"] = "Administración de tablas básicas";
            mapa["003"] = "Administración de tablas básicas";
            mapa["014"] = "Procesos";
            mapa["015"] = "Administración de tablas básicas";
            mapa["016"] = "Administración de tablas básicas";
            mapa["017"] = "Administración de tablas básicas";
            mapa["018"] = "Procesos";
            mapa["004"] = "Procesos";
            mapa["019"] = "Administración de tablas básicas";
            mapa["020"] = "Administración de tablas básicas";
            mapa["021"] = "Administración de tablas básicas";
            mapa["022"] = "Procesos";
            mapa["023"] = "Ayuda en línea";
            // Archivo: opciones sueltas sin sección (Conectar, Importar...).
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
                default: return 4;
            }
        }
    }
}
