using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Acceso a datos de la tabla PERFIL (XEPER_PERFI del diagrama de
    /// Seguridad) para la pantalla de Asignación de Perfiles.
    /// Equivalente al PerfilDAO del proyecto Java contra SQL Server.
    /// </summary>
    public class PerfilRepository
    {
        private const string SqlListar =
            "SELECT XEPER_CODIGO, XEPER_DESCRI, XEPER_OBSER " +
            "FROM XEPER_PERFI ORDER BY XEPER_DESCRI";

        /// <summary>
        /// Lista todos los perfiles registrados, ordenados por descripción.
        /// </summary>
        public List<Perfil> Listar()
        {
            List<Perfil> perfiles = new List<Perfil>();
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlListar, conexion))
            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    perfiles.Add(new Perfil
                    {
                        // XEPER_CODIGO es CHAR(8): se recorta el relleno.
                        CodPerfil = Leer(lector, "XEPER_CODIGO"),
                        DescPerfil = Leer(lector, "XEPER_DESCRI"),
                        ObservacionesPerfil = Leer(lector, "XEPER_OBSER")
                    });
                }
            }
            return perfiles;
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
