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
