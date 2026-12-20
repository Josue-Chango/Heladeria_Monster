using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Acceso a datos de la relación USUARIO - PERFIL (XEUXP_USUPE) para la
    /// pantalla de Asignación de Perfiles.
    ///
    /// Adaptación ADO.NET del UsuarioPerfilDAO del proyecto Java
    /// (CRUD_conMVC_JAVA_GR02). Un usuario se identifica aquí por su clave
    /// XEUSU_PASWD, que es la llave de XEUXP_USUPE. La asignación activa es
    /// la que no tiene fecha de retiro (XEUXP_FECRET IS NULL): al retirar,
    /// el cambio se refleja de inmediato en las listas.
    ///
    /// Reglas del módulo (iguales que en Java):
    ///  - Cada usuario tiene un único perfil activo: al asignar un perfil
    ///    nuevo se retira cualquier otro perfil activo del usuario.
    ///  - Retirar un perfil no borra el registro: se marca la fecha de retiro.
    /// </summary>
    public class UsuarioPerfilRepository
    {
        private const string Activa = "up.XEUXP_FECRET IS NULL";

        /// <summary>SELECT base de usuarios con su persona, estado y perfil activo actual.</summary>
        private const string SqlBase =
            "SELECT u.XEUSU_PASWD, u.PEPER_CODIGO, " +
            "CONCAT(p.PEPER_NOMBRE, ' ', p.PEPER_APELLI) AS NOMBRE, " +
            "e.XEEST_DESCRI, " +
            "(SELECT TOP 1 pf.XEPER_DESCRI " +
            "  FROM XEUXP_USUPE up2 " +
            "  INNER JOIN XEPER_PERFI pf ON pf.XEPER_CODIGO = up2.XEPER_CODIGO " +
            "  WHERE up2.XEUSU_PASWD = u.XEUSU_PASWD AND up2.XEUXP_FECRET IS NULL " +
            "  ORDER BY up2.XEUXP_FECASI DESC) AS PERFIL_ACTUAL " +
            "FROM XEUSU_USUAR u " +
            "INNER JOIN PEPER_PERSO p ON p.PEPER_CODIGO = u.PEPER_CODIGO " +
            "LEFT JOIN XEEST_ESTAD e ON e.XEEST_CODIGO = u.XEEST_CODIGO";

        private const string SqlAsignados =
            SqlBase + " WHERE EXISTS (SELECT 1 FROM XEUXP_USUPE up " +
            "WHERE up.XEUSU_PASWD = u.XEUSU_PASWD AND up.XEPER_CODIGO = @perfil AND " + Activa + ")";

        private const string SqlNoAsignados =
            SqlBase + " WHERE NOT EXISTS (SELECT 1 FROM XEUXP_USUPE up " +
            "WHERE up.XEUSU_PASWD = u.XEUSU_PASWD AND up.XEPER_CODIGO = @perfil AND " + Activa + ")";

        private const string SqlBusqueda =
            " AND (LOWER(CONCAT(p.PEPER_NOMBRE, ' ', p.PEPER_APELLI)) LIKE @patron " +
            "OR LOWER(u.XEUSU_PASWD) LIKE @patron OR LOWER(u.PEPER_CODIGO) LIKE @patron) ";

        private const string SqlOrden =
            "ORDER BY NOMBRE, u.XEUSU_PASWD OFFSET @offset ROWS FETCH NEXT @limite ROWS ONLY";

        /// <summary>¿Tiene el usuario una asignación activa de ese perfil?</summary>
        private const string SqlExisteActiva =
            "SELECT COUNT(*) FROM XEUXP_USUPE " +
            "WHERE XEUSU_PASWD = @clave AND XEPER_CODIGO = @perfil AND XEUXP_FECRET IS NULL";

        /// <summary>Reactiva una asignación creada y retirada el mismo día.</summary>
        private const string SqlReactivarHoy =
            "UPDATE XEUXP_USUPE SET XEUXP_FECRET = NULL " +
            "WHERE XEUSU_PASWD = @clave AND XEPER_CODIGO = @perfil " +
            "AND CAST(XEUXP_FECASI AS DATE) = CAST(GETDATE() AS DATE) " +
            "AND CAST(XEUXP_FECRET AS DATE) = CAST(GETDATE() AS DATE)";

        /// <summary>Retira (marca fecha de retiro) una asignación activa.</summary>
        private const string SqlRetirar =
            "UPDATE XEUXP_USUPE SET XEUXP_FECRET = CAST(GETDATE() AS DATE) " +
            "WHERE XEUSU_PASWD = @clave AND XEPER_CODIGO = @perfil AND XEUXP_FECRET IS NULL";

        /// <summary>Retira los demás perfiles activos del usuario (regla: un solo perfil).</summary>
        private const string SqlRetirarOtros =
            "UPDATE XEUXP_USUPE SET XEUXP_FECRET = CAST(GETDATE() AS DATE) " +
            "WHERE XEUSU_PASWD = @clave AND XEPER_CODIGO <> @perfil AND XEUXP_FECRET IS NULL";

        private const string SqlInsertar =
            "INSERT INTO XEUXP_USUPE (XEUSU_PASWD, XEPER_CODIGO, XEUXP_FECASI, XEUXP_FECRET) " +
            "VALUES (@clave, @perfil, CAST(GETDATE() AS DATE), NULL)";

        /// <summary>Clave (XEUSU_PASWD) del usuario asociado a un código de persona.</summary>
        private const string SqlClavePorPersona =
            "SELECT TOP 1 XEUSU_PASWD FROM XEUSU_USUAR WHERE PEPER_CODIGO = @codigo ORDER BY XEUSU_PASWD";

        /// <summary>
        /// Lista los usuarios con una asignación activa al perfil indicado,
        /// con búsqueda y paginación.
        /// </summary>
        public List<UsuarioAsignable> ObtenerUsuariosAsignados(string clavePerfil,
                string busqueda, int offset, int limite)
        {
            return Listar(SqlAsignados, clavePerfil, busqueda, offset, limite);
        }

        /// <summary>Cuenta los usuarios con una asignación activa al perfil indicado.</summary>
        public int ContarUsuariosAsignados(string clavePerfil, string busqueda)
        {
            return Contar(SqlAsignados, clavePerfil, busqueda);
        }

        /// <summary>Lista los usuarios sin asignación activa al perfil indicado.</summary>
        public List<UsuarioAsignable> ObtenerUsuariosNoAsignados(string clavePerfil,
                string busqueda, int offset, int limite)
        {
            return Listar(SqlNoAsignados, clavePerfil, busqueda, offset, limite);
        }

        /// <summary>Cuenta los usuarios sin asignación activa al perfil indicado.</summary>
        public int ContarUsuariosNoAsignados(string clavePerfil, string busqueda)
        {
            return Contar(SqlNoAsignados, clavePerfil, busqueda);
        }

        /// <summary>
        /// Devuelve la clave de usuario (XEUSU_PASWD) del usuario asociado al
        /// código de persona indicado, o null si no existe. Se usa para la
        /// regla de auto-bloqueo del controlador (el usuario en sesión no debe
        /// quitarse a sí mismo el perfil activo).
        /// </summary>
        public string ObtenerClaveUsuario(string codigoPersona)
        {
            if (string.IsNullOrEmpty(codigoPersona))
            {
                return null;
            }
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlClavePorPersona, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.VarChar, 10).Value = codigoPersona;
                object resultado = comando.ExecuteScalar();
                return resultado == null || resultado == DBNull.Value
                    ? null
                    : Convert.ToString(resultado).Trim();
            }
        }

        /// <summary>
        /// Guarda los cambios de asignación del perfil en una transacción:
        /// retira las asignaciones marcadas y asigna las nuevas, cerrando el
        /// perfil activo anterior de cada usuario reasignado.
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
        /// Asigna un perfil a un usuario dentro de la transacción abierta.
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
            // Regla del módulo: un solo perfil activo por usuario.
            Ejecutar(conexion, transaccion, SqlRetirarOtros, clave, clavePerfil);
            Ejecutar(conexion, transaccion, SqlInsertar, clave, clavePerfil);
        }

        private bool ExisteActiva(SqlConnection conexion, SqlTransaction transaccion,
                string clave, string clavePerfil)
        {
            using (SqlCommand comando = new SqlCommand(SqlExisteActiva, conexion, transaccion))
            {
                comando.Parameters.Add("@clave", SqlDbType.VarChar, 16).Value = clave;
                comando.Parameters.Add("@perfil", SqlDbType.Char, 8).Value = clavePerfil;
                object resultado = comando.ExecuteScalar();
                return resultado != null && Convert.ToInt32(resultado) > 0;
            }
        }

        private List<UsuarioAsignable> Listar(string sqlBase, string clavePerfil,
                string busqueda, int offset, int limite)
        {
            List<UsuarioAsignable> usuarios = new List<UsuarioAsignable>();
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
                        usuarios.Add(Mapear(lector));
                    }
                }
            }
            return usuarios;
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

        private UsuarioAsignable Mapear(SqlDataReader lector)
        {
            string perfilActual = Leer(lector, "PERFIL_ACTUAL");
            return new UsuarioAsignable
            {
                ClaveUsuario = Leer(lector, "XEUSU_PASWD"),
                CodigoPersona = Leer(lector, "PEPER_CODIGO"),
                NombreCompleto = Leer(lector, "NOMBRE"),
                Estado = Leer(lector, "XEEST_DESCRI"),
                PerfilActual = perfilActual != null ? perfilActual : "Sin perfil"
            };
        }

        private static int Ejecutar(SqlConnection conexion, SqlTransaction transaccion,
                string sql, string clave, string clavePerfil)
        {
            using (SqlCommand comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.Add("@clave", SqlDbType.VarChar, 16).Value = clave;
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
