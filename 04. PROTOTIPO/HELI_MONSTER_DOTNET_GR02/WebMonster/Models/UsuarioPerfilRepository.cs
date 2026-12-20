using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebMonster.Models
{
    /// <summary>
    /// Acceso a datos de la relación CUENTA - PERFIL (XEUXP_USUPE) para la
    /// pantalla de Asignación de Perfiles.
    ///
    /// Una cuenta se identifica aquí por su usuario (HECUE_USUARI), que es la
    /// llave de XEUXP_USUPE. La asignación activa es la que no tiene fecha de
    /// retiro (XEUXP_FECRET IS NULL): al retirar, el cambio se refleja de
    /// inmediato en las listas.
    ///
    /// Reglas del módulo:
    ///  - Cada cuenta tiene un único perfil activo: al asignar un perfil
    ///    nuevo se retira cualquier otro perfil activo de la cuenta.
    ///  - Retirar un perfil no borra el registro: se marca la fecha de retiro.
    /// </summary>
    public class UsuarioPerfilRepository
    {
        private const string Activa = "up.XEUXP_FECRET IS NULL";

        /// <summary>SELECT base de cuentas con su cliente, estado y perfil activo actual.</summary>
        private const string SqlBase =
            "SELECT u.HECUE_USUARI, u.HECUE_CODIGO, u.HECLI_CODIGO, " +
            "CONCAT(cl.HECLI_NOMBRE, ' ', cl.HECLI_APELLI) AS NOMBRE, " +
            "CASE WHEN u.HECUE_ACTIVO = 1 THEN 'Activo' ELSE 'Inactivo' END AS ESTADO, " +
            "(SELECT TOP 1 pf.XEPER_DESCRI " +
            "  FROM XEUXP_USUPE up2 " +
            "  INNER JOIN XEPER_PERFI pf ON pf.XEPER_CODIGO = up2.XEPER_CODIGO " +
            "  WHERE up2.HECUE_USUARI = u.HECUE_USUARI AND up2.XEUXP_FECRET IS NULL " +
            "  ORDER BY up2.XEUXP_FECASI DESC) AS PERFIL_ACTUAL " +
            "FROM HECUE_CUENTA u " +
            "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = u.HECLI_CODIGO";

        private const string SqlAsignados =
            SqlBase + " WHERE EXISTS (SELECT 1 FROM XEUXP_USUPE up " +
            "WHERE up.HECUE_USUARI = u.HECUE_USUARI AND up.XEPER_CODIGO = @perfil AND " + Activa + ")";

        private const string SqlNoAsignados =
            SqlBase + " WHERE NOT EXISTS (SELECT 1 FROM XEUXP_USUPE up " +
            "WHERE up.HECUE_USUARI = u.HECUE_USUARI AND up.XEPER_CODIGO = @perfil AND " + Activa + ")";

        private const string SqlBusqueda =
            " AND (LOWER(CONCAT(cl.HECLI_NOMBRE, ' ', cl.HECLI_APELLI)) LIKE @patron " +
            "OR LOWER(u.HECUE_USUARI) LIKE @patron) ";

        private const string SqlOrden =
            "ORDER BY NOMBRE, u.HECUE_USUARI OFFSET @offset ROWS FETCH NEXT @limite ROWS ONLY";

        /// <summary>¿Tiene la cuenta una asignación activa de ese perfil?</summary>
        private const string SqlExisteActiva =
            "SELECT COUNT(*) FROM XEUXP_USUPE " +
            "WHERE HECUE_USUARI = @clave AND XEPER_CODIGO = @perfil AND XEUXP_FECRET IS NULL";

        /// <summary>Reactiva una asignación creada y retirada el mismo día.</summary>
        private const string SqlReactivarHoy =
            "UPDATE XEUXP_USUPE SET XEUXP_FECRET = NULL " +
            "WHERE HECUE_USUARI = @clave AND XEPER_CODIGO = @perfil " +
            "AND CAST(XEUXP_FECASI AS DATE) = CAST(GETDATE() AS DATE) " +
            "AND CAST(XEUXP_FECRET AS DATE) = CAST(GETDATE() AS DATE)";

        /// <summary>Retira (marca fecha de retiro) una asignación activa.</summary>
        private const string SqlRetirar =
            "UPDATE XEUXP_USUPE SET XEUXP_FECRET = CAST(GETDATE() AS DATE) " +
            "WHERE HECUE_USUARI = @clave AND XEPER_CODIGO = @perfil AND XEUXP_FECRET IS NULL";

        /// <summary>Retira los demás perfiles activos de la cuenta (regla: un solo perfil).</summary>
        private const string SqlRetirarOtros =
            "UPDATE XEUXP_USUPE SET XEUXP_FECRET = CAST(GETDATE() AS DATE) " +
            "WHERE HECUE_USUARI = @clave AND XEPER_CODIGO <> @perfil AND XEUXP_FECRET IS NULL";

        private const string SqlInsertar =
            "INSERT INTO XEUXP_USUPE (HECUE_USUARI, XEPER_CODIGO, XEUXP_FECASI, XEUXP_FECRET) " +
            "VALUES (@clave, @perfil, CAST(GETDATE() AS DATE), NULL)";

        /// <summary>
        /// Asigna un perfil a una cuenta dentro de una transacción externa
        /// (autorregistro desde el login: la cuenta nueva recibe su perfil
        /// por defecto sin pasar por la pantalla de asignación).
        /// </summary>
        public static void AsignarPerfilTransaccion(SqlConnection conexion, SqlTransaction transaccion,
                string claveUsuario, string clavePerfil)
        {
            // Regla del módulo: un solo perfil activo por cuenta.
            using (SqlCommand comando = new SqlCommand(
                "UPDATE XEUXP_USUPE SET XEUXP_FECRET = CAST(GETDATE() AS DATE) " +
                "WHERE HECUE_USUARI = @clave AND XEPER_CODIGO <> @perfil AND XEUXP_FECRET IS NULL",
                conexion, transaccion))
            {
                comando.Parameters.Add("@clave", SqlDbType.VarChar, 120).Value = claveUsuario;
                comando.Parameters.Add("@perfil", SqlDbType.Char, 8).Value = clavePerfil;
                comando.ExecuteNonQuery();
            }
            using (SqlCommand comando = new SqlCommand(SqlInsertar, conexion, transaccion))
            {
                comando.Parameters.Add("@clave", SqlDbType.VarChar, 120).Value = claveUsuario;
                comando.Parameters.Add("@perfil", SqlDbType.Char, 8).Value = clavePerfil;
                comando.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Lista las cuentas con una asignación activa al perfil indicado,
        /// con búsqueda y paginación.
        /// </summary>
        public List<CuentaAsignable> ObtenerCuentasAsignadas(string clavePerfil,
                string busqueda, int offset, int limite)
        {
            return Listar(SqlAsignados, clavePerfil, busqueda, offset, limite);
        }

        /// <summary>Cuenta las cuentas con una asignación activa al perfil indicado.</summary>
        public int ContarCuentasAsignadas(string clavePerfil, string busqueda)
        {
            return Contar(SqlAsignados, clavePerfil, busqueda);
        }

        /// <summary>Lista las cuentas sin asignación activa al perfil indicado.</summary>
        public List<CuentaAsignable> ObtenerCuentasNoAsignadas(string clavePerfil,
                string busqueda, int offset, int limite)
        {
            return Listar(SqlNoAsignados, clavePerfil, busqueda, offset, limite);
        }

        /// <summary>Cuenta las cuentas sin asignación activa al perfil indicado.</summary>
        public int ContarCuentasNoAsignadas(string clavePerfil, string busqueda)
        {
            return Contar(SqlNoAsignados, clavePerfil, busqueda);
        }

        /// <summary>
        /// Guarda los cambios de asignación del perfil en una transacción:
        /// retira las asignaciones marcadas y asigna las nuevas, cerrando el
        /// perfil activo anterior de cada cuenta reasignada.
        /// </summary>
        public bool GuardarCambiosAsignacion(string clavePerfil,
                List<string> agregar, List<string> retirar)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlTransaction transaccion = conexion.BeginTransaction())
            {
                try
                {
                    if (retirar != null)
                    {
                        foreach (string clave in retirar)
                        {
                            Ejecutar(conexion, transaccion, SqlRetirar, clave, clavePerfil);
                        }
                    }
                    if (agregar != null)
                    {
                        foreach (string clave in agregar)
                        {
                            Asignar(conexion, transaccion, clave, clavePerfil);
                        }
                    }
                    transaccion.Commit();
                    return true;
                }
                catch
                {
                    transaccion.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// Asigna un perfil a una cuenta dentro de la transacción abierta.
        /// Si ya está activo no hace nada; si su asignación se creó y retiró
        /// el mismo día la reactiva; en caso contrario cierra cualquier otro
        /// perfil activo y crea la asignación nueva.
        /// </summary>
        private void Asignar(SqlConnection conexion, SqlTransaction transaccion,
                string clave, string clavePerfil)
        {
            if (ExisteActiva(conexion, transaccion, clave, clavePerfil))
            {
                return;
            }
            // Reutiliza la fila de hoy si se creó y retiró el mismo día.
            if (Ejecutar(conexion, transaccion, SqlReactivarHoy, clave, clavePerfil) > 0)
            {
                return;
            }
            // Regla del módulo: un solo perfil activo por cuenta.
            Ejecutar(conexion, transaccion, SqlRetirarOtros, clave, clavePerfil);
            Ejecutar(conexion, transaccion, SqlInsertar, clave, clavePerfil);
        }

        private bool ExisteActiva(SqlConnection conexion, SqlTransaction transaccion,
                string clave, string clavePerfil)
        {
            using (SqlCommand comando = new SqlCommand(SqlExisteActiva, conexion, transaccion))
            {
                comando.Parameters.Add("@clave", SqlDbType.VarChar, 120).Value = clave;
                comando.Parameters.Add("@perfil", SqlDbType.Char, 8).Value = clavePerfil;
                object resultado = comando.ExecuteScalar();
                return resultado != null && Convert.ToInt32(resultado) > 0;
            }
        }

        private List<CuentaAsignable> Listar(string sqlBase, string clavePerfil,
                string busqueda, int offset, int limite)
        {
            List<CuentaAsignable> cuentas = new List<CuentaAsignable>();
            string patron = "%" + (busqueda == null ? "" : busqueda.Trim().ToLower()) + "%";
            string sql = sqlBase + SqlBusqueda + SqlOrden;
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@perfil", SqlDbType.Char, 8).Value = clavePerfil;
                comando.Parameters.Add("@patron", SqlDbType.VarChar, 128).Value = patron;
                comando.Parameters.Add("@offset", SqlDbType.Int).Value = offset;
                comando.Parameters.Add("@limite", SqlDbType.Int).Value = limite;
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        cuentas.Add(Mapear(lector));
                    }
                }
            }
            return cuentas;
        }

        private int Contar(string sqlBase, string clavePerfil, string busqueda)
        {
            string patron = "%" + (busqueda == null ? "" : busqueda.Trim().ToLower()) + "%";
            string sql = "SELECT COUNT(*) FROM (" + sqlBase + SqlBusqueda + ") total";
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@perfil", SqlDbType.Char, 8).Value = clavePerfil;
                comando.Parameters.Add("@patron", SqlDbType.VarChar, 128).Value = patron;
                object resultado = comando.ExecuteScalar();
                return resultado == null ? 0 : Convert.ToInt32(resultado);
            }
        }

        private CuentaAsignable Mapear(SqlDataReader lector)
        {
            string perfilActual = Leer(lector, "PERFIL_ACTUAL");
            return new CuentaAsignable
            {
                ClaveUsuario = Leer(lector, "HECUE_USUARI"),
                CodCuenta = Convert.ToInt64(lector["HECUE_CODIGO"]),
                CodCliente = Convert.ToInt64(lector["HECLI_CODIGO"]),
                NombreCompleto = Leer(lector, "NOMBRE"),
                Estado = Leer(lector, "ESTADO"),
                PerfilActual = perfilActual != null ? perfilActual : "Sin perfil"
            };
        }

        private static int Ejecutar(SqlConnection conexion, SqlTransaction transaccion,
                string sql, string clave, string clavePerfil)
        {
            using (SqlCommand comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@clave", SqlDbType.VarChar, 120).Value = clave;
                comando.Parameters.Add("@perfil", SqlDbType.Char, 8).Value = clavePerfil;
                return comando.ExecuteNonQuery();
            }
        }

        private static string Leer(SqlDataReader lector, string columna)
        {
            object valor = lector[columna];
            if (valor == DBNull.Value)
            {
                return null;
            }
            string texto = Convert.ToString(valor);
            return texto == null ? null : texto.Trim();
        }
    }
}
