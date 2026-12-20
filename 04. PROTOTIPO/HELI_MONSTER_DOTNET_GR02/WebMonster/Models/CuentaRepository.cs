using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebMonster.Models
{
    /// <summary>
    /// Acceso a datos de las CUENTAS de usuario (HECUE_CUENTA) y de la
    /// autenticación del aplicativo (CU-001, RF-HEL-032).
    ///
    /// Cada cuenta pertenece a un cliente (HECLI_CLIENTE) y guarda el usuario
    /// de acceso con la contraseña protegida como hash PBKDF2 con sal
    /// (RNF-SEG-011). Los perfiles activos de la cuenta se leen de XEUXP_USUPE.
    /// </summary>
    public class CuentaRepository
    {
        private const string SqlAutenticar =
            "SELECT c.HECUE_CODIGO, c.HECUE_USUARI, c.HECUE_HASH, c.HECUE_ACTIVO, " +
            "       c.HECLI_CODIGO, " +
            "       cl.HECLI_NOMBRE, cl.HECLI_APELLI " +
            "FROM HECUE_CUENTA c " +
            "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = c.HECLI_CODIGO " +
            "WHERE c.HECUE_USUARI = @usuario";

        private const string SqlPerfiles =
            "SELECT pf.XEPER_CODIGO, pf.XEPER_DESCRI, pf.XEPER_OBSER " +
            "FROM XEUXP_USUPE up " +
            "INNER JOIN XEPER_PERFI pf ON pf.XEPER_CODIGO = up.XEPER_CODIGO " +
            "WHERE up.HECUE_USUARI = @usuario " +
            "  AND (up.XEUXP_FECRET IS NULL OR up.XEUXP_FECRET >= CAST(GETDATE() AS DATE)) " +
            "ORDER BY pf.XEPER_DESCRI";

        private const string SqlListar =
            "SELECT c.HECUE_CODIGO, c.HECUE_USUARI, c.HECUE_ACTIVO, c.HECLI_CODIGO, " +
            "       cl.HECLI_NOMBRE, cl.HECLI_APELLI, cl.HECLI_CORREO, " +
            "       (SELECT TOP 1 pf.XEPER_DESCRI " +
            "          FROM XEUXP_USUPE up2 " +
            "          INNER JOIN XEPER_PERFI pf ON pf.XEPER_CODIGO = up2.XEPER_CODIGO " +
            "          WHERE up2.HECUE_USUARI = c.HECUE_USUARI AND up2.XEUXP_FECRET IS NULL " +
            "          ORDER BY up2.XEUXP_FECASI DESC) AS PERFIL_ACTUAL " +
            "FROM HECUE_CUENTA c " +
            "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = c.HECLI_CODIGO " +
            "ORDER BY cl.HECLI_APELLI, cl.HECLI_NOMBRE";

        private const string SqlPorCliente =
            "SELECT HECUE_CODIGO, HECUE_USUARI, HECUE_ACTIVO, HECLI_CODIGO " +
            "FROM HECUE_CUENTA WHERE HECLI_CODIGO = @cliente";

        private const string SqlCrear =
            "INSERT INTO HECUE_CUENTA (HECUE_CODIGO, HECLI_CODIGO, HECUE_USUARI, HECUE_HASH, HECUE_ACTIVO) " +
            "VALUES (@codigo, @cliente, @usuario, @hash, @activo)";

        private const string SqlActualizar =
            "UPDATE HECUE_CUENTA " +
            "SET HECUE_USUARI = @usuario, HECUE_ACTIVO = @activo, " +
            "    HECUE_HASH = CASE WHEN @hash IS NULL THEN HECUE_HASH ELSE @hash END " +
            "WHERE HECUE_CODIGO = @codigo";

        private const string SqlEliminar =
            "DELETE FROM HECUE_CUENTA WHERE HECUE_CODIGO = @codigo";

        private const string SqlSiguienteCodigo =
            "SELECT ISNULL(MAX(HECUE_CODIGO), 0) + 1 FROM HECUE_CUENTA";

        /// <summary>
        /// Autentica una cuenta por usuario y contraseña (hash PBKDF2).
        /// Devuelve la cuenta autenticada con sus perfiles, o null si las
        /// credenciales no son válidas (respuesta genérica en la vista).
        /// </summary>
        public CuentaAutenticada Autenticar(string usuario, string contrasena)
        {
            string usuarioLimpio = usuario == null ? "" : usuario.Trim();
            if (usuarioLimpio.Length == 0 || string.IsNullOrEmpty(contrasena))
            {
                return null;
            }

            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                long codCuenta;
                long codCliente;
                string hash;
                bool activo;
                string nombre, apellido;

                using (SqlCommand comando = new SqlCommand(SqlAutenticar, conexion))
                {
                    comando.Parameters.Add("@usuario", SqlDbType.VarChar, 120).Value = usuarioLimpio;
                    using (SqlDataReader lector = comando.ExecuteReader())
                    {
                        if (!lector.Read())
                        {
                            return null;
                        }
                        codCuenta = Convert.ToInt64(lector["HECUE_CODIGO"]);
                        codCliente = Convert.ToInt64(lector["HECLI_CODIGO"]);
                        hash = Convert.ToString(lector["HECUE_HASH"]);
                        activo = Convert.ToBoolean(lector["HECUE_ACTIVO"]);
                        nombre = Leer(lector, "HECLI_NOMBRE");
                        apellido = Leer(lector, "HECLI_APELLI");
                    }
                }

                // Verificación del hash: misma respuesta genérica si falla.
                if (!activo || !HashContrasena.Verificar(contrasena, hash))
                {
                    return null;
                }

                CuentaAutenticada cuenta = new CuentaAutenticada
                {
                    CodCuenta = codCuenta,
                    Usuario = usuarioLimpio,
                    CodCliente = codCliente,
                    NombreCompleto = (nombre + " " + apellido).Trim(),
                    Activo = true,
                    Perfiles = ListarPerfiles(conexion, usuarioLimpio)
                };
                return cuenta;
            }
        }

        /// <summary>Perfiles activos de una cuenta (XEUXP_USUPE).</summary>
        private List<Perfil> ListarPerfiles(SqlConnection conexion, string usuario)
        {
            var perfiles = new List<Perfil>();
            using (SqlCommand comando = new SqlCommand(SqlPerfiles, conexion))
            {
                comando.Parameters.Add("@usuario", SqlDbType.VarChar, 120).Value = usuario;
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        perfiles.Add(new Perfil
                        {
                            CodPerfil = Leer(lector, "XEPER_CODIGO"),
                            DescPerfil = Leer(lector, "XEPER_DESCRI"),
                            ObservacionesPerfil = Leer(lector, "XEPER_OBSER")
                        });
                    }
                }
            }
            return perfiles;
        }

        /// <summary>Lista todas las cuentas con su cliente y perfil actual.</summary>
        public List<CuentaListada> Listar()
        {
            List<CuentaListada> cuentas = new List<CuentaListada>();
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlListar, conexion))
            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    cuentas.Add(new CuentaListada
                    {
                        CodCuenta = Convert.ToInt64(lector["HECUE_CODIGO"]),
                        Usuario = Leer(lector, "HECUE_USUARI"),
                        Activo = Convert.ToBoolean(lector["HECUE_ACTIVO"]),
                        CodCliente = Convert.ToInt64(lector["HECLI_CODIGO"]),
                        NombreCompleto = (Leer(lector, "HECLI_NOMBRE") + " " + Leer(lector, "HECLI_APELLI")).Trim(),
                        Correo = Leer(lector, "HECLI_CORREO"),
                        PerfilActual = Leer(lector, "PERFIL_ACTUAL") ?? "Sin perfil"
                    });
                }
            }
            return cuentas;
        }

        /// <summary>Cuenta de un cliente, o null si no tiene.</summary>
        public CuentaListada BuscarPorCliente(long codCliente)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlPorCliente, conexion))
            {
                comando.Parameters.Add("@cliente", SqlDbType.BigInt).Value = codCliente;
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    if (!lector.Read())
                    {
                        return null;
                    }
                    return new CuentaListada
                    {
                        CodCuenta = Convert.ToInt64(lector["HECUE_CODIGO"]),
                        Usuario = Leer(lector, "HECUE_USUARI"),
                        Activo = Convert.ToBoolean(lector["HECUE_ACTIVO"]),
                        CodCliente = Convert.ToInt64(lector["HECLI_CODIGO"])
                    };
                }
            }
        }

        /// <summary>¿Ya existe una cuenta con ese usuario de acceso?</summary>
        public bool ExisteUsuario(string usuario, long? exceptoCuenta)
        {
            string sql = "SELECT COUNT(*) FROM HECUE_CUENTA WHERE HECUE_USUARI = @usuario";
            if (exceptoCuenta.HasValue)
            {
                sql += " AND HECUE_CODIGO <> @codigo";
            }
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@usuario", SqlDbType.VarChar, 120).Value = (usuario ?? "").Trim();
                if (exceptoCuenta.HasValue)
                {
                    comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = exceptoCuenta.Value;
                }
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }

        /// <summary>
        /// Crea la cuenta de un cliente dentro de una transacción externa
        /// (pestaña «Cuenta de usuario» del mantenimiento de clientes).
        /// </summary>
        public void Crear(SqlConnection conexion, SqlTransaction transaccion,
                long codCliente, string usuario, string contrasena, bool activo)
        {
            long codigo;
            using (SqlCommand comando = new SqlCommand(SqlSiguienteCodigo, conexion, transaccion))
            {
                codigo = Convert.ToInt64(comando.ExecuteScalar());
            }
            using (SqlCommand comando = new SqlCommand(SqlCrear, conexion, transaccion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codigo;
                comando.Parameters.Add("@cliente", SqlDbType.BigInt).Value = codCliente;
                comando.Parameters.Add("@usuario", SqlDbType.VarChar, 120).Value = usuario;
                comando.Parameters.Add("@hash", SqlDbType.VarChar, 255).Value = HashContrasena.Calcular(contrasena);
                comando.Parameters.Add("@activo", SqlDbType.Bit).Value = activo;
                comando.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Actualiza usuario, estado y (opcionalmente) la contraseña de una
        /// cuenta. hashNulo = true conserva el hash vigente.
        /// </summary>
        public bool Actualizar(long codCuenta, string usuario, bool activo,
                string nuevaContrasena, out bool hashConservado)
        {
            string hash = string.IsNullOrEmpty(nuevaContrasena) ? null : HashContrasena.Calcular(nuevaContrasena);
            hashConservado = hash == null;
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlActualizar, conexion))
            {
                comando.Parameters.Add("@usuario", SqlDbType.VarChar, 120).Value = usuario;
                comando.Parameters.Add("@activo", SqlDbType.Bit).Value = activo;
                comando.Parameters.Add("@hash", SqlDbType.VarChar, 255).Value = (object)hash ?? DBNull.Value;
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codCuenta;
                return comando.ExecuteNonQuery() > 0;
            }
        }

        /// <summary>Elimina una cuenta (las asignaciones de perfil se retiran aparte).</summary>
        public bool Eliminar(long codCuenta)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlEliminar, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codCuenta;
                return comando.ExecuteNonQuery() > 0;
            }
        }

        private static string Leer(SqlDataReader lector, string columna)
        {
            object valor = lector[columna];
            return valor == DBNull.Value ? null : Convert.ToString(valor);
        }
    }
}
