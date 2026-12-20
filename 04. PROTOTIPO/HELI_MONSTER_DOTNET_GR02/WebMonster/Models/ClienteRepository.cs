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
            "SELECT HECLI_CODIGO, HECLI_NOMBRE, HECLI_APELLI, HECLI_CORREO, HECLI_CEDULA, HECLI_FECREG " +
            "FROM HECLI_CLIENTE";

        private const string SqlInsertar =
            "INSERT INTO HECLI_CLIENTE (HECLI_CODIGO, HECLI_NOMBRE, HECLI_APELLI, HECLI_CORREO, HECLI_CEDULA, HECLI_FECREG) " +
            "VALUES (@codigo, @nombre, @apellido, @correo, @cedula, GETDATE())";

        private const string SqlActualizar =
            "UPDATE HECLI_CLIENTE " +
            "SET HECLI_NOMBRE = @nombre, HECLI_APELLI = @apellido, HECLI_CORREO = @correo, HECLI_CEDULA = @cedula " +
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

        /// <summary>¿La cédula ya pertenece a otro cliente?</summary>
        public bool CedulaEnUso(string cedula, long? exceptoCodigo)
        {
            string sql = "SELECT COUNT(*) FROM HECLI_CLIENTE WHERE HECLI_CEDULA = @cedula";
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 10).Value = cedula ?? "";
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
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 10).Value = cliente.Cedula;
                comando.ExecuteNonQuery();
            }
        }

        public bool Actualizar(Cliente cliente)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlActualizar, conexion))
            {
                comando.Parameters.Add("@nombre", SqlDbType.VarChar, 60).Value = cliente.Nombre;
                comando.Parameters.Add("@apellido", SqlDbType.VarChar, 60).Value = cliente.Apellido;
                comando.Parameters.Add("@correo", SqlDbType.VarChar, 120).Value = cliente.Correo;
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 10).Value = cliente.Cedula;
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
        /// confirmar un pedido (dentro de la transacción del pedido,
        /// RF-HEL-018/RN-028: el propietario no cambia, solo sus datos).
        /// </summary>
        public static void ActualizarContacto(SqlConnection conexion, SqlTransaction transaccion,
                long codCliente, string nombre, string apellido, string correo, string cedula)
        {
            using (SqlCommand comando = new SqlCommand(
                "UPDATE HECLI_CLIENTE SET HECLI_NOMBRE = @nombre, HECLI_APELLI = @apellido, " +
                "HECLI_CORREO = @correo WHERE HECLI_CODIGO = @codigo AND HECLI_CEDULA = @cedula",
                conexion, transaccion))
            {
                comando.Parameters.Add("@nombre", SqlDbType.VarChar, 60).Value = nombre;
                comando.Parameters.Add("@apellido", SqlDbType.VarChar, 60).Value = apellido;
                comando.Parameters.Add("@correo", SqlDbType.VarChar, 120).Value = correo;
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codCliente;
                comando.Parameters.Add("@cedula", SqlDbType.VarChar, 10).Value = cedula;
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
                FechaRegistro = Convert.ToDateTime(lector["HECLI_FECREG"])
            };
        }

        private static string Leer(SqlDataReader lector, string columna)
        {
            object valor = lector[columna];
            return valor == DBNull.Value ? null : Convert.ToString(valor);
        }
    }
}
