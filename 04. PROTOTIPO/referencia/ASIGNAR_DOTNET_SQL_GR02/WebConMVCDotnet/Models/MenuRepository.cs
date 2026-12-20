using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Acceso a datos del módulo de Menú Dinámico contra SQL Server.
    ///
    /// Port del MenuDAO.java del aplicativo Java: lee el árbol
    /// Sistema -> Opción (XESIS_SISTE / XEOPC_OPCIO), marca las opciones
    /// asignadas al perfil según XEOXP_OPCPE (con fecha de retiro nula) y
    /// guarda los permisos retirando (UPDATE XEOXP_FECRET) o agregando
    /// (INSERT) dentro de una transacción.
    ///
    /// También resuelve el menú del usuario en sesión: la unión de las
    /// opciones vigentes de todos los perfiles activos del usuario
    /// (XEUXP_USUPE).
    /// </summary>
    public class MenuRepository
    {
        private const string SqlSistemas =
            "SELECT XESIS_CODIGO, XESIS_DESCRI " +
            "FROM XESIS_SISTE " +
            "ORDER BY CASE XESIS_CODIGO " +
            "  WHEN 'A' THEN 1 WHEN 'P' THEN 2 WHEN 'F' THEN 3 " +
            "  WHEN 'S' THEN 4 WHEN 'G' THEN 5 WHEN 'Y' THEN 6 " +
            "  ELSE 7 END, XESIS_CODIGO";

        private const string SqlOpciones =
            "SELECT XEOPC_CODIGO, XESIS_CODIGO, XEOPC_DESCRI " +
            "FROM XEOPC_OPCIO ORDER BY XESIS_CODIGO, XEOPC_CODIGO";

        private const string SqlAsignadasPerfil =
            "SELECT XEOPC_CODIGO FROM XEOXP_OPCPE " +
            "WHERE XEPER_CODIGO = @perfil AND XEOXP_FECRET IS NULL";

        private const string SqlAsignadasUsuario =
            "SELECT DISTINCT op.XEOPC_CODIGO " +
            "FROM XEOXP_OPCPE op " +
            "INNER JOIN XEUXP_USUPE up ON up.XEPER_CODIGO = op.XEPER_CODIGO " +
            "WHERE op.XEOXP_FECRET IS NULL " +
            "  AND (up.XEUXP_FECRET IS NULL OR up.XEUXP_FECRET >= CAST(GETDATE() AS DATE)) " +
            "  AND up.XEUSU_PASWD = @usuario";

        private const string SqlRetirar =
            "UPDATE XEOXP_OPCPE SET XEOXP_FECRET = CAST(GETDATE() AS DATE) " +
            "WHERE XEPER_CODIGO = @perfil AND XEOPC_CODIGO = @opcion AND XEOXP_FECRET IS NULL";

        private const string SqlAgregar =
            "INSERT INTO XEOXP_OPCPE (XEOPC_CODIGO, XEPER_CODIGO, XEOXP_FECASI, XEOXP_FECRET) " +
            "VALUES (@opcion, @perfil, CAST(GETDATE() AS DATE), NULL)";

        private const string SqlReactivar =
            "UPDATE XEOXP_OPCPE SET XEOXP_FECRET = NULL " +
            "WHERE XEPER_CODIGO = @perfil AND XEOPC_CODIGO = @opcion AND XEOXP_FECASI = CAST(GETDATE() AS DATE)";

        /// <summary>
        /// Lee el árbol completo Sistema -> Opción y marca qué opciones están
        /// asignadas al perfil indicado (equivalente a ObtenerArbol del
        /// CD_Permisos del módulo .NET original).
        /// </summary>
        public List<SistemaMenu> ObtenerArbol(string clavePerfil)
        {
            HashSet<string> asignadas = CodigosDePerfil(clavePerfil);
            return Arbol(asignadas);
        }

        /// <summary>
        /// Lee el árbol completo marcando las opciones que corresponden a la
        /// unión de permisos recibida (menú del usuario en sesión).
        /// </summary>
        public List<SistemaMenu> ArbolDePermisos(HashSet<string> codigosAsignados)
        {
            return Arbol(codigosAsignados ?? new HashSet<string>(StringComparer.Ordinal));
        }

        /// <summary>
        /// Devuelve SOLO los sistemas y opciones permitidos, para dibujar la
        /// barra de menú del usuario: los sistemas sin opciones permitidas se
        /// descartan.
        /// </summary>
        public List<SistemaMenu> MenuDeUsuario(HashSet<string> codigosAsignados)
        {
            List<SistemaMenu> arbol = ArbolDePermisos(codigosAsignados);
            List<SistemaMenu> visibles = new List<SistemaMenu>();
            foreach (SistemaMenu sistema in arbol)
            {
                List<OpcionMenu> permitidas = new List<OpcionMenu>();
                foreach (OpcionMenu opcion in sistema.Opciones)
                {
                    if (opcion.Asignado)
                    {
                        permitidas.Add(opcion);
                    }
                }
                if (permitidas.Count > 0)
                {
                    SistemaMenu visible = new SistemaMenu(
                        sistema.CodSistema, sistema.NombreSistema);
                    visible.Opciones = permitidas;
                    visibles.Add(visible);
                }
            }
            return visibles;
        }

        /// <summary>
        /// Códigos de opción vigentes de un perfil (XEOXP_FECRET nula).
        /// </summary>
        public HashSet<string> CodigosDePerfil(string clavePerfil)
        {
            HashSet<string> codigos = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(clavePerfil))
            {
                return codigos;
            }
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlAsignadasPerfil, conexion))
            {
                comando.Parameters.AddWithValue("@perfil", clavePerfil.Trim());
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        codigos.Add(LeerCodigo(lector, "XEOPC_CODIGO"));
                    }
                }
            }
            return codigos;
        }

        /// <summary>
        /// Códigos de opción vigentes del usuario en sesión: unión de los
        /// permisos de todos sus perfiles activos (XEUXP_USUPE sin retiro o
        /// vigente).
        /// </summary>
        public HashSet<string> CodigosDeUsuario(string claveUsuario)
        {
            HashSet<string> codigos = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(claveUsuario))
            {
                return codigos;
            }
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlAsignadasUsuario, conexion))
            {
                comando.Parameters.AddWithValue("@usuario", claveUsuario);
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        codigos.Add(LeerCodigo(lector, "XEOPC_CODIGO"));
                    }
                }
            }
            return codigos;
        }

        /// <summary>
        /// Guarda los permisos de un perfil en una transacción (equivalente a
        /// GuardarPermisos del CD_Permisos): retira con fecha (soft delete) las
        /// opciones desmarcadas y agrega las nuevas selecciones.
        /// </summary>
        public bool GuardarPermisos(string clavePerfil, List<string> seleccionados)
        {
            if (string.IsNullOrWhiteSpace(clavePerfil))
            {
                return false;
            }
            string perfil = clavePerfil.Trim();

            HashSet<string> objetivo = new HashSet<string>(StringComparer.Ordinal);
            if (seleccionados != null)
            {
                foreach (string codigo in seleccionados)
                {
                    if (!string.IsNullOrWhiteSpace(codigo))
                    {
                        objetivo.Add(codigo.Trim());
                    }
                }
            }

            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    HashSet<string> actuales = new HashSet<string>(StringComparer.Ordinal);
                    using (SqlCommand comando = new SqlCommand(SqlAsignadasPerfil, conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@perfil", perfil);
                        using (SqlDataReader lector = comando.ExecuteReader())
                        {
                            while (lector.Read())
                            {
                                actuales.Add(LeerCodigo(lector, "XEOPC_CODIGO"));
                            }
                        }
                    }

                    // A. RETIRAR (UPDATE XEOXP_FECRET = hoy)
                    foreach (string codigo in actuales)
                    {
                        if (!objetivo.Contains(codigo))
                        {
                            using (SqlCommand comando = new SqlCommand(SqlRetirar, conexion, transaccion))
                            {
                                comando.Parameters.AddWithValue("@perfil", perfil);
                                comando.Parameters.AddWithValue("@opcion", codigo);
                                comando.ExecuteNonQuery();
                            }
                        }
                    }

                    // B. AGREGAR (INSERT de las opciones nuevas)
                    foreach (string codigo in objetivo)
                    {
                        if (!actuales.Contains(codigo))
                        {
                            try
                            {
                                using (SqlCommand comando = new SqlCommand(SqlAgregar, conexion, transaccion))
                                {
                                    comando.Parameters.AddWithValue("@opcion", codigo);
                                    comando.Parameters.AddWithValue("@perfil", perfil);
                                    comando.ExecuteNonQuery();
                                }
                            }
                            catch (SqlException)
                            {
                                // Ya existía una fila retirada con la misma fecha
                                // de asignación: se reactiva poniendo
                                // XEOXP_FECRET en nulo.
                                using (SqlCommand comando = new SqlCommand(SqlReactivar, conexion, transaccion))
                                {
                                    comando.Parameters.AddWithValue("@perfil", perfil);
                                    comando.Parameters.AddWithValue("@opcion", codigo);
                                    comando.ExecuteNonQuery();
                                }
                            }
                        }
                    }

                    transaccion.Commit();
                    return true;
                }
                catch (Exception)
                {
                    try { transaccion.Rollback(); } catch (Exception) { /* conexión rota */ }
                    return false;
                }
            }
        }

        /// <summary>
        /// Construye el árbol Sistema -> Opción a partir de las tablas de
        /// catálogo, marcando cada opción con la bandera de asignación y su
        /// enlace del aplicativo.
        /// </summary>
        private List<SistemaMenu> Arbol(HashSet<string> asignadas)
        {
            List<SistemaMenu> sistemas = new List<SistemaMenu>();
            Dictionary<string, SistemaMenu> indice = new Dictionary<string, SistemaMenu>(StringComparer.Ordinal);

            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                using (SqlCommand comando = new SqlCommand(SqlSistemas, conexion))
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        SistemaMenu sistema = new SistemaMenu(
                            LeerCodigo(lector, "XESIS_CODIGO"),
                            LeerTexto(lector, "XESIS_DESCRI"));
                        sistemas.Add(sistema);
                        indice[sistema.CodSistema] = sistema;
                    }
                }

                using (SqlCommand comando = new SqlCommand(SqlOpciones, conexion))
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        string codigo = LeerCodigo(lector, "XEOPC_CODIGO");
                        string sistema = LeerCodigo(lector, "XESIS_CODIGO");
                        OpcionMenu opcion = new OpcionMenu(
                            codigo, sistema, LeerTexto(lector, "XEOPC_DESCRI"));
                        opcion.Asignado = asignadas.Contains(codigo);
                        opcion.Enlace = EnlacesMenu.EnlaceDe(codigo);
                        opcion.Seccion = EnlacesMenu.SeccionDe(codigo);
                        SistemaMenu padre;
                        if (sistema != null && indice.TryGetValue(sistema, out padre))
                        {
                            padre.Opciones.Add(opcion);
                        }
                    }
                }
            }

            // Dentro de cada pestaña: sección (tablas básicas, procesos,
            // reportes) y luego el código de la opción.
            foreach (SistemaMenu sistema in sistemas)
            {
                sistema.Opciones.Sort((a, b) =>
                {
                    int porSeccion = EnlacesMenu.OrdenSeccion(a.SeccionTexto)
                        .CompareTo(EnlacesMenu.OrdenSeccion(b.SeccionTexto));
                    return porSeccion != 0
                        ? porSeccion
                        : string.CompareOrdinal(a.CodOpcion, b.CodOpcion);
                });
            }
            return sistemas;
        }

        private static string LeerCodigo(SqlDataReader lector, string columna)
        {
            object valor = lector[columna];
            if (valor == DBNull.Value)
            {
                return null;
            }
            // Los códigos son CHAR: se recorta el relleno.
            return Convert.ToString(valor).Trim();
        }

        private static string LeerTexto(SqlDataReader lector, string columna)
        {
            object valor = lector[columna];
            if (valor == DBNull.Value)
            {
                return null;
            }
            return Convert.ToString(valor);
        }
    }
}
