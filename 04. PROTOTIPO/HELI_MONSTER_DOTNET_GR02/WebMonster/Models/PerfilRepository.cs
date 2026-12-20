using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebMonster.Models
{
    /// <summary>
    /// Acceso a datos del catálogo de perfiles (XEPER_PERFI).
    /// </summary>
    public class PerfilRepository
    {
        private const string SqlListar =
            "SELECT XEPER_CODIGO, XEPER_DESCRI, XEPER_OBSER " +
            "FROM XEPER_PERFI ORDER BY XEPER_CODIGO";

        public List<Perfil> Listar()
        {
            List<Perfil> perfiles = new List<Perfil>();
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlListar, conexion))
            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    perfiles.Add(new Perfil(
                        LeerCodigo(lector, "XEPER_CODIGO"),
                        LeerTexto(lector, "XEPER_DESCRI")));
                }
            }
            return perfiles;
        }

        private const string SqlBuscar =
            "SELECT XEPER_CODIGO, XEPER_DESCRI, XEPER_OBSER " +
            "FROM XEPER_PERFI WHERE XEPER_CODIGO = @codigo";

        private const string SqlInsertar =
            "INSERT INTO XEPER_PERFI (XEPER_CODIGO, XEPER_DESCRI, XEPER_OBSER) " +
            "VALUES (@codigo, @descri, @obser)";

        private const string SqlActualizar =
            "UPDATE XEPER_PERFI SET XEPER_DESCRI = @descri, XEPER_OBSER = @obser " +
            "WHERE XEPER_CODIGO = @codigo";

        private const string SqlEliminar =
            "DELETE FROM XEPER_PERFI WHERE XEPER_CODIGO = @codigo";

        private const string SqlExiste =
            "SELECT COUNT(*) FROM XEPER_PERFI WHERE XEPER_CODIGO = @codigo";

        /// <summary>Busca un perfil por su código, o null si no existe.</summary>
        public Perfil BuscarPorCodigo(string codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlBuscar, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Char, 8).Value = codigo ?? "";
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    if (!lector.Read())
                    {
                        return null;
                    }
                    return new Perfil
                    {
                        CodPerfil = LeerCodigo(lector, "XEPER_CODIGO"),
                        DescPerfil = LeerTexto(lector, "XEPER_DESCRI"),
                        ObservacionesPerfil = LeerTexto(lector, "XEPER_OBSER")
                    };
                }
            }
        }

        public void Insertar(Perfil perfil)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlInsertar, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Char, 8).Value = perfil.CodPerfil;
                comando.Parameters.Add("@descri", SqlDbType.VarChar, 100).Value = perfil.DescPerfil;
                comando.Parameters.Add("@obser", SqlDbType.VarChar, 200).Value =
                    (object)perfil.ObservacionesPerfil ?? DBNull.Value;
                comando.ExecuteNonQuery();
            }
        }

        public bool Actualizar(string codigo, string descri, string obser)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlActualizar, conexion))
            {
                comando.Parameters.Add("@descri", SqlDbType.VarChar, 100).Value = descri;
                comando.Parameters.Add("@obser", SqlDbType.VarChar, 200).Value = (object)obser ?? DBNull.Value;
                comando.Parameters.Add("@codigo", SqlDbType.Char, 8).Value = codigo;
                return comando.ExecuteNonQuery() > 0;
            }
        }

        public bool Eliminar(string codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlEliminar, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Char, 8).Value = codigo;
                return comando.ExecuteNonQuery() > 0;
            }
        }

        public bool Existe(string codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlExiste, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Char, 8).Value = codigo ?? "";
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }

        /// <summary>¿El perfil tiene opciones o cuentas asignadas (FK)?</summary>
        public bool TieneAsignaciones(string codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(
                "SELECT (SELECT COUNT(*) FROM XEOXP_OPCPE WHERE XEPER_CODIGO = @codigo AND XEOXP_FECRET IS NULL) " +
                "+ (SELECT COUNT(*) FROM XEUXP_USUPE WHERE XEPER_CODIGO = @codigo AND XEUXP_FECRET IS NULL)", conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Char, 8).Value = codigo;
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }

        /// <summary>
        /// Genera el código del perfil a partir de la descripción
        /// (hasta 8 letras, sin duplicados), igual que el resto del catálogo.
        /// </summary>
        public string GenerarCodigo(string descri)
        {
            return GeneradorCodigos.DesdeNombre("", descri, 8,
                candidato => Existe(candidato));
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
