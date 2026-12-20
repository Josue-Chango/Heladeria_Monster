using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Acceso a datos de la CUENTA de usuario de un empleado, para la pestaña
    /// «Cuenta de Usuario» del Tab Page de Empleados.
    ///
    /// Port del CuentaDAO.java del aplicativo Java contra SQL Server. La
    /// persona ya existe (el empleado se guarda en PEPER_PERSO); aquí solo se
    /// crea su acceso en XEUSU_USUAR (estado ACTIVO) con el perfil elegido
    /// (XEUXP_USUPE), o se cambia la contraseña.
    ///
    /// Esquema: XEUSU_PASWD es PK de XEUSU_USUAR y llave de XEUXP_USUPE, por
    /// eso cambiar la clave es una transacción que re-crea la fila del
    /// usuario y conserva sus perfiles y fechas.
    /// </summary>
    public class CuentaRepository
    {
        private const string SqlBuscar =
            "SELECT u.XEEST_CODIGO, e.XEEST_DESCRI, u.XEUSU_FECCRE, " +
            "       l.XEUSU_LOGIN, pf.XEPER_CODIGO, pf.XEPER_DESCRI " +
            "FROM XEUSU_USUAR u " +
            "INNER JOIN XEEST_ESTAD e ON e.XEEST_CODIGO = u.XEEST_CODIGO " +
            "LEFT JOIN XEUSU_LOGIN l ON l.XEUSU_PASWD = u.XEUSU_PASWD " +
            "LEFT JOIN XEUXP_USUPE up ON up.XEUSU_PASWD = u.XEUSU_PASWD " +
            "  AND (up.XEUXP_FECRET IS NULL OR up.XEUXP_FECRET >= CAST(GETDATE() AS DATE)) " +
            "LEFT JOIN XEPER_PERFI pf ON pf.XEPER_CODIGO = up.XEPER_CODIGO " +
            "WHERE u.PEPER_CODIGO = @codigo";

        private const string SqlExisteEmpleado =
            "SELECT 1 FROM PEPER_PERSO WHERE PEPER_CODIGO = @valor";

        private const string SqlExisteCuenta =
            "SELECT 1 FROM XEUSU_USUAR WHERE PEPER_CODIGO = @valor";

        private const string SqlExisteClave =
            "SELECT 1 FROM XEUSU_USUAR WHERE XEUSU_PASWD = @valor";

        private const string SqlExistePerfil =
            "SELECT 1 FROM XEPER_PERFI WHERE XEPER_CODIGO = @valor";

        private const string SqlExisteLogin =
            "SELECT 1 FROM XEUSU_LOGIN WHERE XEUSU_LOGIN = @valor";

        private const string SqlInsertarLogin =
            "INSERT INTO XEUSU_LOGIN (XEUSU_PASWD, XEUSU_LOGIN) VALUES (@clave, @login)";

        private const string SqlLoginViejo =
            "SELECT XEUSU_LOGIN FROM XEUSU_LOGIN WHERE XEUSU_PASWD = @clave";

        /// <summary>
        /// Busca la cuenta de un empleado; null si aún no tiene.
        /// </summary>
        public CuentaUsuario Buscar(string codigoPersona)
        {
            if (string.IsNullOrWhiteSpace(codigoPersona))
            {
                return null;
            }
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlBuscar, conexion))
            {
                comando.Parameters.AddWithValue("@codigo", codigoPersona.Trim());
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    if (!lector.Read())
                    {
                        return null;
                    }
                    return new CuentaUsuario
                    {
                        CodEstado = LeerTexto(lector, "XEEST_CODIGO"),
                        DescEstado = LeerTexto(lector, "XEEST_DESCRI"),
                        FechaCrea = lector["XEUSU_FECCRE"] == DBNull.Value
                            ? (DateTime?)null : Convert.ToDateTime(lector["XEUSU_FECCRE"]),
                        Login = LeerTexto(lector, "XEUSU_LOGIN"),
                        CodPerfil = LeerTexto(lector, "XEPER_CODIGO"),
                        DescPerfil = LeerTexto(lector, "XEPER_DESCRI")
                    };
                }
            }
        }

        /// <summary>Indica si la contraseña ya está en uso por otra cuenta.</summary>
        public bool ExisteClave(string password)
        {
            return Existe(SqlExisteClave, password);
        }

        /// <summary>
        /// Usuario de acceso (XEUSU_LOGIN) de un empleado; null si no tiene.
        /// </summary>
        public string LoginDe(string codigoPersona)
        {
            if (string.IsNullOrWhiteSpace(codigoPersona))
            {
                return null;
            }
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(
                "SELECT l.XEUSU_LOGIN FROM XEUSU_LOGIN l " +
                "INNER JOIN XEUSU_USUAR u ON u.XEUSU_PASWD = l.XEUSU_PASWD " +
                "WHERE u.PEPER_CODIGO = @codigo", conexion))
            {
                comando.Parameters.AddWithValue("@codigo", codigoPersona.Trim());
                object resultado = comando.ExecuteScalar();
                return resultado == null || resultado == DBNull.Value
                    ? null : Convert.ToString(resultado).Trim();
            }
        }

        /// <summary>
        /// Vista previa del usuario de acceso que se le asignará a una persona
        /// con esos nombres y apellidos: la base (iniciales + apellido) o, si
        /// ya está en uso, la primera variante libre con contador
        /// (amcalero2...).
        /// </summary>
        public string PrevisualizarLogin(string nombres, string apellidos)
        {
            string baseLogin = GeneradorLogin.Base(nombres, apellidos);
            if (baseLogin.Length == 0)
            {
                return "";
            }
            if (!Existe(SqlExisteLogin, baseLogin))
            {
                return baseLogin;
            }
            for (int numero = 2; numero <= 99999; numero++)
            {
                string candidato = baseLogin + numero;
                if (!Existe(SqlExisteLogin, candidato))
                {
                    return candidato;
                }
            }
            return baseLogin;
        }

        /// <summary>
        /// Crea la cuenta del empleado en una transacción: XEUSU_USUAR
        /// (ACTIVO) + XEUXP_USUPE con el perfil indicado, y su USUARIO de
        /// acceso por defecto (XEUSU_LOGIN): iniciales de los nombres + primer
        /// apellido; si existe se agrega contador (amcalero2, amcalero3...).
        ///
        /// Devuelve null si se creó; un mensaje de error en caso contrario.
        /// </summary>
        public string Crear(string codigoPersona, string password, string clavePerfil)
        {
            if (string.IsNullOrWhiteSpace(codigoPersona) || string.IsNullOrEmpty(password))
            {
                return "Empleado o contraseña no indicados.";
            }
            codigoPersona = codigoPersona.Trim();

            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    if (!Existe(SqlExisteEmpleado, codigoPersona, conexion, transaccion))
                    {
                        return "El empleado indicado no existe.";
                    }
                    if (Existe(SqlExisteCuenta, codigoPersona, conexion, transaccion))
                    {
                        return "El empleado ya tiene cuenta de usuario.";
                    }
                    if (Existe(SqlExisteClave, password, conexion, transaccion))
                    {
                        return "Esa contraseña ya está en uso por otra cuenta "
                            + "(es la clave de acceso, no puede repetirse).";
                    }
                    if (string.IsNullOrWhiteSpace(clavePerfil)
                        || !Existe(SqlExistePerfil, clavePerfil.Trim(), conexion, transaccion))
                    {
                        return "Seleccione un perfil válido para la cuenta.";
                    }

                    using (SqlCommand comando = new SqlCommand(
                        "INSERT INTO XEUSU_USUAR (XEUSU_PASWD, XEEST_CODIGO, PEPER_CODIGO, " +
                        "XEUSU_FECCRE, XEUSU_FECMOD, XEUSU_PIEFIR) " +
                        "VALUES (@clave, 'A', @codigo, GETDATE(), GETDATE(), @firma)",
                        conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@clave", password);
                        comando.Parameters.AddWithValue("@codigo", codigoPersona);
                        comando.Parameters.AddWithValue("@firma",
                            "firmas/" + codigoPersona + ".png");
                        comando.ExecuteNonQuery();
                    }
                    using (SqlCommand comando = new SqlCommand(
                        "INSERT INTO XEUXP_USUPE (XEUSU_PASWD, XEPER_CODIGO, XEUXP_FECASI, XEUXP_FECRET) " +
                        "VALUES (@clave, @perfil, CAST(GETDATE() AS DATE), NULL)",
                        conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@clave", password);
                        comando.Parameters.AddWithValue("@perfil", clavePerfil.Trim());
                        comando.ExecuteNonQuery();
                    }

                    // Usuario de acceso por defecto (nombres + apellido).
                    // Se genera y registra; el controlador lo consulta con
                    // LoginDe() para el mensaje de confirmación.
                    GenerarLogin(conexion, transaccion, codigoPersona, password);
                    transaccion.Commit();
                    return null;
                }
                catch (Exception)
                {
                    try { transaccion.Rollback(); } catch (Exception) { /* conexión rota */ }
                    return "No se pudo crear la cuenta (la base rechazó el registro).";
                }
            }
        }

        /// <summary>
        /// Genera el usuario de acceso del empleado y lo registra en
        /// XEUSU_LOGIN dentro de la transacción de Crear.
        /// </summary>
        private string GenerarLogin(SqlConnection conexion, SqlTransaction transaccion,
            string codigoPersona, string password)
        {
            string nombres = "";
            string apellidos = "";
            using (SqlCommand comando = new SqlCommand(
                "SELECT PEPER_NOMBRE, PEPER_APELLI FROM PEPER_PERSO WHERE PEPER_CODIGO = @codigo",
                conexion, transaccion))
            {
                comando.Parameters.AddWithValue("@codigo", codigoPersona);
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    if (lector.Read())
                    {
                        nombres = LeerTexto(lector, "PEPER_NOMBRE") ?? "";
                        apellidos = LeerTexto(lector, "PEPER_APELLI") ?? "";
                    }
                }
            }

            string baseLogin = GeneradorLogin.Base(nombres, apellidos);
            if (!Existe(SqlExisteLogin, baseLogin, conexion, transaccion))
            {
                RegistrarLogin(conexion, transaccion, password, baseLogin);
                return baseLogin;
            }
            for (int numero = 2; numero <= 99999; numero++)
            {
                string candidato = baseLogin + numero;
                if (!Existe(SqlExisteLogin, candidato, conexion, transaccion))
                {
                    RegistrarLogin(conexion, transaccion, password, candidato);
                    return candidato;
                }
            }
            // Nunca debería llegar aquí: la base rechaza el registro y se
            // hace rollback.
            throw new InvalidOperationException(
                "Sin usuarios de acceso disponibles para " + baseLogin);
        }

        private void RegistrarLogin(SqlConnection conexion, SqlTransaction transaccion,
            string password, string login)
        {
            using (SqlCommand comando = new SqlCommand(SqlInsertarLogin, conexion, transaccion))
            {
                comando.Parameters.AddWithValue("@clave", password);
                comando.Parameters.AddWithValue("@login", login);
                comando.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Cambia la contraseña del empleado: como XEUSU_PASWD es PK, se
        /// re-crea la fila del usuario conservando estado, firma y fecha de
        /// creación, y se trasladan sus perfiles con sus fechas. El usuario de
        /// acceso (XEUSU_LOGIN) se conserva.
        ///
        /// Devuelve null si se cambió; un mensaje de error en caso contrario.
        /// </summary>
        public string CambiarClave(string codigoPersona, string nueva)
        {
            if (string.IsNullOrWhiteSpace(codigoPersona) || string.IsNullOrEmpty(nueva))
            {
                return "Empleado o contraseña no indicados.";
            }
            codigoPersona = codigoPersona.Trim();

            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    string claveVieja;
                    string estado;
                    DateTime fechaCrea;
                    string piefirma;
                    using (SqlCommand comando = new SqlCommand(
                        "SELECT XEUSU_PASWD, XEEST_CODIGO, XEUSU_FECCRE, XEUSU_PIEFIR " +
                        "FROM XEUSU_USUAR WHERE PEPER_CODIGO = @codigo", conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@codigo", codigoPersona);
                        using (SqlDataReader lector = comando.ExecuteReader())
                        {
                            if (!lector.Read())
                            {
                                return "El empleado no tiene cuenta de usuario.";
                            }
                            claveVieja = LeerTexto(lector, "XEUSU_PASWD");
                            estado = LeerTexto(lector, "XEEST_CODIGO");
                            fechaCrea = lector["XEUSU_FECCRE"] == DBNull.Value
                                ? DateTime.Today : Convert.ToDateTime(lector["XEUSU_FECCRE"]);
                            piefirma = LeerTexto(lector, "XEUSU_PIEFIR");
                        }
                    }

                    // Usuario de acceso: se conserva (la FK con ON DELETE
                    // CASCADE borra la fila vieja; se re-inserta con la clave
                    // nueva).
                    string login = null;
                    using (SqlCommand comando = new SqlCommand(SqlLoginViejo, conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@clave", claveVieja);
                        object resultado = comando.ExecuteScalar();
                        login = resultado == null || resultado == DBNull.Value
                            ? null : Convert.ToString(resultado).Trim();
                    }

                    if (Existe(SqlExisteClave, nueva, conexion, transaccion))
                    {
                        return "Esa contraseña ya está en uso por otra cuenta "
                            + "(es la clave de acceso, no puede repetirse).";
                    }

                    // Perfiles vigentes e históricos (con sus fechas) para
                    // trasladarlos.
                    var perfiles = new List<object[]>();
                    using (SqlCommand comando = new SqlCommand(
                        "SELECT XEPER_CODIGO, XEUXP_FECASI, XEUXP_FECRET " +
                        "FROM XEUXP_USUPE WHERE XEUSU_PASWD = @clave", conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@clave", claveVieja);
                        using (SqlDataReader lector = comando.ExecuteReader())
                        {
                            while (lector.Read())
                            {
                                perfiles.Add(new object[]
                                {
                                    LeerTexto(lector, "XEPER_CODIGO"),
                                    lector["XEUXP_FECASI"] == DBNull.Value
                                        ? (object)DBNull.Value : lector["XEUXP_FECASI"],
                                    lector["XEUXP_FECRET"] == DBNull.Value
                                        ? (object)DBNull.Value : lector["XEUXP_FECRET"]
                                });
                            }
                        }
                    }

                    // La clave nueva puede arrastrar filas retiradas con la
                    // misma PK: se limpian antes de reinsertar.
                    using (SqlCommand comando = new SqlCommand(
                        "DELETE FROM XEUXP_USUPE WHERE XEUSU_PASWD = @clave", conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@clave", nueva);
                        comando.ExecuteNonQuery();
                    }

                    // 1. Perfiles -> 2. Usuario viejo -> 3. Usuario nuevo.
                    using (SqlCommand comando = new SqlCommand(
                        "DELETE FROM XEUXP_USUPE WHERE XEUSU_PASWD = @clave", conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@clave", claveVieja);
                        comando.ExecuteNonQuery();
                    }
                    using (SqlCommand comando = new SqlCommand(
                        "DELETE FROM XEUSU_USUAR WHERE XEUSU_PASWD = @clave", conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@clave", claveVieja);
                        comando.ExecuteNonQuery();
                    }
                    using (SqlCommand comando = new SqlCommand(
                        "INSERT INTO XEUSU_USUAR (XEUSU_PASWD, XEEST_CODIGO, PEPER_CODIGO, " +
                        "XEUSU_FECCRE, XEUSU_FECMOD, XEUSU_PIEFIR) " +
                        "VALUES (@clave, @estado, @codigo, @feccre, GETDATE(), @firma)",
                        conexion, transaccion))
                    {
                        comando.Parameters.AddWithValue("@clave", nueva);
                        comando.Parameters.AddWithValue("@estado", estado ?? (object)DBNull.Value);
                        comando.Parameters.AddWithValue("@codigo", codigoPersona);
                        comando.Parameters.AddWithValue("@feccre", fechaCrea);
                        comando.Parameters.AddWithValue("@firma", piefirma ?? (object)DBNull.Value);
                        comando.ExecuteNonQuery();
                    }
                    foreach (object[] perfil in perfiles)
                    {
                        using (SqlCommand comando = new SqlCommand(
                            "INSERT INTO XEUXP_USUPE (XEUSU_PASWD, XEPER_CODIGO, XEUXP_FECASI, XEUXP_FECRET) " +
                            "VALUES (@clave, @perfil, @fecasi, @fecret)", conexion, transaccion))
                        {
                            comando.Parameters.AddWithValue("@clave", nueva);
                            comando.Parameters.AddWithValue("@perfil", perfil[0]);
                            comando.Parameters.AddWithValue("@fecasi", perfil[1]);
                            comando.Parameters.AddWithValue("@fecret", perfil[2]);
                            comando.ExecuteNonQuery();
                        }
                    }

                    // Se conserva el usuario de acceso con la clave nueva: se
                    // elimina la fila vieja (si la FK no fuera cascada) y se
                    // re-inserta apuntando a la clave nueva.
                    if (!string.IsNullOrWhiteSpace(login))
                    {
                        using (SqlCommand comando = new SqlCommand(
                            "DELETE FROM XEUSU_LOGIN WHERE XEUSU_PASWD = @clave",
                            conexion, transaccion))
                        {
                            comando.Parameters.AddWithValue("@clave", claveVieja);
                            comando.ExecuteNonQuery();
                        }
                        RegistrarLogin(conexion, transaccion, nueva, login);
                    }

                    transaccion.Commit();
                    return null;
                }
                catch (Exception)
                {
                    try { transaccion.Rollback(); } catch (Exception) { /* conexión rota */ }
                    return "No se pudo cambiar la contraseña (la base rechazó el cambio).";
                }
            }
        }

        private static bool Existe(string sql, string valor)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                return Existe(sql, valor, conexion, null);
            }
        }

        private static bool Existe(string sql, string valor,
            SqlConnection conexion, SqlTransaction transaccion)
        {
            using (SqlCommand comando = new SqlCommand(sql, conexion, transaccion))
            {
                comando.Parameters.AddWithValue("@valor", valor ?? "");
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    return lector.Read();
                }
            }
        }

        private static string LeerTexto(SqlDataReader lector, string columna)
        {
            object valor = lector[columna];
            if (valor == DBNull.Value)
            {
                return null;
            }
            // Los códigos son CHAR/NCHAR: se recorta el relleno.
            return Convert.ToString(valor).Trim();
        }
    }
}
