using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebMonster.Models
{
    /// <summary>
    /// Acceso a datos de los clientes (HECLI_CLIENTE) para el CRUD del
    /// mantenimiento de clientes. La cuenta de usuario se gestiona aparte
    /// (CuentaRepository) desde la pestaña «Cuenta de usuario» del tab page.
    /// </summary>
    public class ClienteRepository
    {
        private const string SqlSeleccion =
            "SELECT HECLI_CODIGO, HECLI_NOMBRE, HECLI_APELLI, HECLI_CORREO, HECLI_CEDULA, HECLI_FECREG, HECLI_FOTO " +
            "FROM HECLI_CLIENTE";

        private const string SqlInsertar =
            "INSERT INTO HECLI_CLIENTE (HECLI_CODIGO, HECLI_NOMBRE, HECLI_APELLI, HECLI_CORREO, HECLI_CEDULA, HECLI_FECREG, HECLI_FOTO) " +
            "VALUES (@codigo, @nombre, @apellido, @correo, @cedula, GETDATE(), @foto)";

        private const string SqlActualizar =
            "UPDATE HECLI_CLIENTE " +
            "SET HECLI_NOMBRE = @nombre, HECLI_APELLI = @apellido, HECLI_CORREO = @correo, HECLI_CEDULA = @cedula, " +
            "HECLI_FOTO = CASE WHEN @foto IS NULL THEN HECLI_FOTO ELSE @foto END " +
            "WHERE HECLI_CODIGO = @codigo";

        private const string SqlEliminar =
            "DELETE FROM HECLI_CLIENTE WHERE HECLI_CODIGO = @codigo";

        private const string SqlSiguienteCodigo =
            "SELECT ISNULL(MAX(HECLI_CODIGO), 0) + 1 FROM HECLI_CLIENTE";

        /// <summary>Lista todos los clientes con su conteo de pedidos.</summary>
        public List<ClienteListado> Listar()
        {
            List<ClienteListado> clientes = new List<ClienteListado>();
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(
                "SELECT cl.HECLI_CODIGO, cl.HECLI_NOMBRE, cl.HECLI_APELLI, cl.HECLI_CORREO, cl.HECLI_CEDULA, " +
                "       cl.HECLI_FECREG, " +
                "       (SELECT COUNT(*) FROM HEPED_PEDIDO p WHERE p.HECLI_CODIGO = cl.HECLI_CODIGO) AS PEDIDOS, " +
                "       (SELECT COUNT(*) FROM HECUE_CUENTA c WHERE c.HECLI_CODIGO = cl.HECLI_CODIGO) AS CUENTAS " +
                "FROM HECLI_CLIENTE cl ORDER BY cl.HECLI_APELLI, cl.HECLI_NOMBRE", conexion))
            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    clientes.Add(new ClienteListado
                    {
                        Codigo = Convert.ToInt64(lector["HECLI_CODIGO"]),
                        Nombre = Leer(lector, "HECLI_NOMBRE"),
                        Apellido = Leer(lector, "HECLI_APELLI"),
                        Correo = Leer(lector, "HECLI_CORREO"),
                        Cedula = Leer(lector, "HECLI_CEDULA"),
                        FechaRegistro = Convert.ToDateTime(lector["HECLI_FECREG"]),
                        Pedidos = Convert.ToInt32(lector["PEDIDOS"]),
                        Cuentas = Convert.ToInt32(lector["CUENTAS"])
                    });
                }
            }
            return clientes;
        }

        public Cliente BuscarPorCodigo(long codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlSeleccion + " WHERE HECLI_CODIGO = @codigo", conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codigo;
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    if (!lector.Read())
                    {
                        return null;
                    }
                    return Mapear(lector);
                }
            }
        }

        /// <summary>Busca por cédula exacta (regla RN-028: no duplicar identidad).</summary>
        public Cliente BuscarPorCedula(string cedula)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlSeleccion + " WHERE HECLI_CEDULA = @cedula", conexion))
            {
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 10).Value = cedula ?? "";
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    if (!lector.Read())
                    {
                        return null;
                    }
                    return Mapear(lector);
                }
            }
        }

        /// <summary>¿La cédula/pasaporte ya pertenece a otro cliente? (ignora vacíos)</summary>
        public bool CedulaEnUso(string cedula, long? exceptoCodigo)
        {
            if (string.IsNullOrWhiteSpace(cedula))
            {
                return false;
            }
            string sql = "SELECT COUNT(*) FROM HECLI_CLIENTE WHERE HECLI_CEDULA = @cedula";
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 30).Value = cedula.Trim();
                if (exceptoCodigo.HasValue)
                {
                    sql += " AND HECLI_CODIGO <> @codigo";
                    comando.CommandText = sql;
                    comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = exceptoCodigo.Value;
                }
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }

        /// <summary>Inserta un cliente nuevo con el siguiente código libre.</summary>
        public void Insertar(Cliente cliente)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlInsertar, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = SiguienteCodigo(conexion);
                comando.Parameters.Add("@nombre", SqlDbType.VarChar, 60).Value = cliente.Nombre;
                comando.Parameters.Add("@apellido", SqlDbType.VarChar, 60).Value = cliente.Apellido;
                comando.Parameters.Add("@correo", SqlDbType.VarChar, 120).Value = cliente.Correo;
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 30).Value =
                    (object)(string.IsNullOrWhiteSpace(cliente.Cedula) ? null : cliente.Cedula.Trim()) ?? DBNull.Value;
                comando.Parameters.Add("@foto", SqlDbType.VarChar, 255).Value =
                    (object)(string.IsNullOrWhiteSpace(cliente.Foto) ? null : cliente.Foto.Trim()) ?? DBNull.Value;
                comando.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Inserta un cliente nuevo dentro de una transacción externa
        /// (autorregistro desde el login) y devuelve su código.
        /// </summary>
        public long InsertarTransaccion(SqlConnection conexion, SqlTransaction transaccion, Cliente cliente)
        {
            long codigo;
            using (SqlCommand comando = new SqlCommand(SqlSiguienteCodigo, conexion, transaccion))
            {
                codigo = Convert.ToInt64(comando.ExecuteScalar());
            }
            using (SqlCommand comando = new SqlCommand(SqlInsertar, conexion, transaccion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codigo;
                comando.Parameters.Add("@nombre", SqlDbType.VarChar, 60).Value = cliente.Nombre;
                comando.Parameters.Add("@apellido", SqlDbType.VarChar, 60).Value = cliente.Apellido;
                comando.Parameters.Add("@correo", SqlDbType.VarChar, 120).Value = cliente.Correo;
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 30).Value =
                    (object)(string.IsNullOrWhiteSpace(cliente.Cedula) ? null : cliente.Cedula.Trim()) ?? DBNull.Value;
                comando.Parameters.Add("@foto", SqlDbType.VarChar, 255).Value =
                    (object)(string.IsNullOrWhiteSpace(cliente.Foto) ? null : cliente.Foto.Trim()) ?? DBNull.Value;
                comando.ExecuteNonQuery();
            }
            return codigo;
        }

        public bool Actualizar(Cliente cliente)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlActualizar, conexion))
            {
                comando.Parameters.Add("@nombre", SqlDbType.VarChar, 60).Value = cliente.Nombre;
                comando.Parameters.Add("@apellido", SqlDbType.VarChar, 60).Value = cliente.Apellido;
                comando.Parameters.Add("@correo", SqlDbType.VarChar, 120).Value = cliente.Correo;
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 30).Value =
                    (object)(string.IsNullOrWhiteSpace(cliente.Cedula) ? null : cliente.Cedula.Trim()) ?? DBNull.Value;
                comando.Parameters.Add("@foto", SqlDbType.VarChar, 255).Value =
                    (object)(string.IsNullOrWhiteSpace(cliente.Foto) ? null : cliente.Foto.Trim()) ?? DBNull.Value;
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = cliente.Codigo;
                return comando.ExecuteNonQuery() > 0;
            }
        }

        public bool Eliminar(long codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlEliminar, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codigo;
                return comando.ExecuteNonQuery() > 0;
            }
        }

        /// <summary>
        /// Actualiza los datos de contacto del cliente autenticado al
        /// confirmar un pedido (dentro de la transacción del pedido):
        /// nombre, apellido y correo. La cédula/pasaporte se gestiona en el
        /// mantenimiento de cuentas y solo se completa aquí si el cliente
        /// aún no tenía una.
        /// </summary>
        public static void ActualizarContacto(SqlConnection conexion, SqlTransaction transaccion,
                long codCliente, string nombre, string apellido, string correo, string cedula)
        {
            using (SqlCommand comando = new SqlCommand(
                "UPDATE HECLI_CLIENTE SET HECLI_NOMBRE = @nombre, HECLI_APELLI = @apellido, " +
                "HECLI_CORREO = @correo, " +
                "HECLI_CEDULA = CASE WHEN HECLI_CEDULA IS NULL OR HECLI_CEDULA = '' " +
                "  THEN CASE WHEN @cedula IS NULL OR @cedula = '' THEN HECLI_CEDULA ELSE @cedula END " +
                "  ELSE HECLI_CEDULA END " +
                "WHERE HECLI_CODIGO = @codigo",
                conexion, transaccion))
            {
                comando.Parameters.Add("@nombre", SqlDbType.VarChar, 60).Value = nombre;
                comando.Parameters.Add("@apellido", SqlDbType.VarChar, 60).Value = apellido;
                comando.Parameters.Add("@correo", SqlDbType.VarChar, 120).Value = correo;
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 30).Value =
                    (object)(string.IsNullOrWhiteSpace(cedula) ? null : cedula.Trim()) ?? DBNull.Value;
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codCliente;
                comando.ExecuteNonQuery();
            }
        }

        private int SiguienteCodigo(SqlConnection conexion)
        {
            using (SqlCommand comando = new SqlCommand(SqlSiguienteCodigo, conexion))
            {
                return Convert.ToInt32(comando.ExecuteScalar());
            }
        }

        private static Cliente Mapear(SqlDataReader lector)
        {
            return new Cliente
            {
                Codigo = Convert.ToInt64(lector["HECLI_CODIGO"]),
                Nombre = Leer(lector, "HECLI_NOMBRE"),
                Apellido = Leer(lector, "HECLI_APELLI"),
                Correo = Leer(lector, "HECLI_CORREO"),
                Cedula = Leer(lector, "HECLI_CEDULA"),
                FechaRegistro = Convert.ToDateTime(lector["HECLI_FECREG"]),
                Foto = Leer(lector, "HECLI_FOTO")
            };
        }

        private static string Leer(SqlDataReader lector, string columna)
        {
            object valor = lector[columna];
            return valor == DBNull.Value ? null : Convert.ToString(valor);
        }
    }
}
