using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebMonster.Models
{
    /// <summary>
    /// Acceso a datos del catálogo del menú del pedido (M-04 / M-05).
    ///
    /// Las tres tablas del catálogo tienen la misma estructura (código,
    /// código de referencia, nombre, imagen, activo), así que un solo
    /// repositorio cubre HELADOS (HEHEL_HELADO), CONOS (HECON_CONO) y
    /// EXTRAS (HEEXT_EXTRA) con el tipo indicado:
    ///
    ///   "HEL" → Helado  |  "CON" → Cono  |  "EXT" → Extra
    ///
    /// El código de referencia se genera automáticamente a partir del nombre
    /// con el prefijo del tipo (GeneradorCodigos): el usuario nunca lo digita
    /// y el servidor garantiza que no se duplique.
    /// </summary>
    public class CatalogoRepository
    {
        private readonly string tabla;
        private readonly string columnaCodigo;
        private readonly string columnaCodref;
        private readonly string columnaNombre;
        private readonly string columnaImagen;
        private readonly string columnaActivo;
        private readonly string columnaPrecio;
        private readonly string prefijo;

        /// <summary>Crea el repositorio del tipo indicado ("HEL", "CON" o "EXT").</summary>
        public CatalogoRepository(string tipo)
        {
            tipo = (tipo ?? "").Trim().ToUpperInvariant();
            if (tipo == "HEL")
            {
                tabla = "HEHEL_HELADO"; columnaCodigo = "HEHEL_CODIGO";
                columnaCodref = "HEHEL_CODREF"; columnaNombre = "HEHEL_NOMBRE";
                columnaImagen = "HEHEL_IMAGEN"; columnaActivo = "HEHEL_ACTIVO";
                columnaPrecio = "HEHEL_PRECIO";
                prefijo = "HEL-";
            }
            else if (tipo == "CON")
            {
                tabla = "HECON_CONO"; columnaCodigo = "HECON_CODIGO";
                columnaCodref = "HECON_CODREF"; columnaNombre = "HECON_NOMBRE";
                columnaImagen = "HECON_IMAGEN"; columnaActivo = "HECON_ACTIVO";
                columnaPrecio = "HECON_PRECIO";
                prefijo = "CON-";
            }
            else if (tipo == "EXT")
            {
                tabla = "HEEXT_EXTRA"; columnaCodigo = "HEEXT_CODIGO";
                columnaCodref = "HEEXT_CODREF"; columnaNombre = "HEEXT_NOMBRE";
                columnaImagen = "HEEXT_IMAGEN"; columnaActivo = "HEEXT_ACTIVO";
                columnaPrecio = "HEEXT_PRECIO";
                prefijo = "EXT-";
            }
            else
            {
                throw new ArgumentException("Tipo de catálogo no válido: use HEL, CON o EXT.", "tipo");
            }
        }

        /// <summary>SELECT de la tabla del tipo con columnas genéricas.</summary>
        private string SqlSeleccion
        {
            get
            {
                return "SELECT " + columnaCodigo + " AS CODIGO, " + columnaCodref + " AS CODREF, " +
                       columnaNombre + " AS NOMBRE, " + columnaImagen + " AS IMAGEN, " +
                       columnaPrecio + " AS PRECIO, " +
                       columnaActivo + " AS ACTIVO FROM " + tabla;
            }
        }

        private string SqlInsertar
        {
            get
            {
                return "INSERT INTO " + tabla + " (" + columnaCodigo + ", " + columnaCodref + ", " +
                       columnaNombre + ", " + columnaImagen + ", " + columnaPrecio + ", " + columnaActivo + ") " +
                       "VALUES (@codigo, @codref, @nombre, @imagen, @precio, @activo)";
            }
        }

        private string SqlActualizar
        {
            get
            {
                return "UPDATE " + tabla + " SET " + columnaNombre + " = @nombre, " +
                       columnaImagen + " = @imagen, " + columnaPrecio + " = @precio, " +
                       columnaActivo + " = @activo " +
                       "WHERE " + columnaCodigo + " = @codigo";
            }
        }

        private string SqlEliminar
        {
            get
            {
                return "DELETE FROM " + tabla + " WHERE " + columnaCodigo + " = @codigo";
            }
        }

        private string SqlExisteCodref
        {
            get
            {
                return "SELECT COUNT(*) FROM " + tabla + " WHERE " + columnaCodref + " = @codref";
            }
        }

        private string SqlSiguienteCodigo
        {
            get
            {
                return "SELECT ISNULL(MAX(" + columnaCodigo + "), 0) + 1 FROM " + tabla;
            }
        }

        /// <summary>Lista todas las opciones del tipo (activas e inactivas).</summary>
        public List<OpcionCatalogo> Listar()
        {
            List<OpcionCatalogo> lista = new List<OpcionCatalogo>();
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlSeleccion + " ORDER BY CODIGO", conexion))
            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    lista.Add(Mapear(lector));
                }
            }
            return lista;
        }

        /// <summary>Lista solo las opciones activas (menú del pedido, RN-007).</summary>
        public List<OpcionCatalogo> ListarActivos()
        {
            List<OpcionCatalogo> lista = new List<OpcionCatalogo>();
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(
                SqlSeleccion + " WHERE " + columnaActivo + " = 1 ORDER BY CODIGO", conexion))
            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    lista.Add(Mapear(lector));
                }
            }
            return lista;
        }

        /// <summary>Busca una opción activa por su código (validación de RN-007/RN-017).</summary>
        public OpcionCatalogo BuscarActivo(int codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(
                SqlSeleccion + " WHERE " + columnaActivo + " = 1 AND " + columnaCodigo + " = @codigo ORDER BY CODIGO", conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Int).Value = codigo;
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    return lector.Read() ? Mapear(lector) : null;
                }
            }
        }

        /// <summary>¿Existe la opción con ese código numérico?</summary>
        public bool Existe(int codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(
                "SELECT COUNT(*) FROM " + tabla + " WHERE " + columnaCodigo + " = @codigo", conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Int).Value = codigo;
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }

        /// <summary>¿Ya está en uso ese código de referencia en el tipo?</summary>
        public bool ExisteCodref(string codref, int? exceptoCodigo)
        {
            string sql = SqlExisteCodref;
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@codref", SqlDbType.VarChar, 10).Value = codref ?? "";
                if (exceptoCodigo.HasValue)
                {
                    sql += " AND " + columnaCodigo + " <> @codigo";
                    comando.CommandText = sql;
                    comando.Parameters.Add("@codigo", SqlDbType.Int).Value = exceptoCodigo.Value;
                }
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }

        /// <summary>
        /// Vista previa del código de referencia que se asignará. El código
        /// definitivo lo vuelve a calcular Guardar en el servidor.
        /// </summary>
        public string GenerarCodref(string nombre)
        {
            try
            {
                return GeneradorCodigos.DesdeNombre(prefijo, nombre, 3,
                    candidato => ExisteCodref(candidato, null));
            }
            catch (Exception)
            {
                return "";
            }
        }

        /// <summary>Inserta una opción nueva con el siguiente código libre.</summary>
        public void Insertar(OpcionCatalogo opcion)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlInsertar, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Int).Value = SiguienteCodigo(conexion);
                comando.Parameters.Add("@codref", SqlDbType.VarChar, 10).Value = opcion.CodRef;
                comando.Parameters.Add("@nombre", SqlDbType.VarChar, 40).Value = opcion.Nombre;
                comando.Parameters.Add("@imagen", SqlDbType.VarChar, 255).Value = opcion.Imagen;
                comando.Parameters.Add("@precio", SqlDbType.Decimal).Value = opcion.Precio;
                comando.Parameters["@precio"].Precision = 10;
                comando.Parameters["@precio"].Scale = 2;
                comando.Parameters.Add("@activo", SqlDbType.Bit).Value = opcion.Activo;
                comando.ExecuteNonQuery();
            }
        }

        public bool Actualizar(int codigo, string nombre, string imagen, bool activo, decimal precio)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlActualizar, conexion))
            {
                comando.Parameters.Add("@nombre", SqlDbType.VarChar, 40).Value = nombre;
                comando.Parameters.Add("@imagen", SqlDbType.VarChar, 255).Value = imagen;
                comando.Parameters.Add("@precio", SqlDbType.Decimal).Value = precio;
                comando.Parameters["@precio"].Precision = 10;
                comando.Parameters["@precio"].Scale = 2;
                comando.Parameters.Add("@activo", SqlDbType.Bit).Value = activo;
                comando.Parameters.Add("@codigo", SqlDbType.Int).Value = codigo;
                return comando.ExecuteNonQuery() > 0;
            }
        }

        public bool Eliminar(int codigo)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(SqlEliminar, conexion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Int).Value = codigo;
                return comando.ExecuteNonQuery() > 0;
            }
        }

        private int SiguienteCodigo(SqlConnection conexion)
        {
            using (SqlCommand comando = new SqlCommand(SqlSiguienteCodigo, conexion))
            {
                return Convert.ToInt32(comando.ExecuteScalar());
            }
        }

        private static OpcionCatalogo Mapear(SqlDataReader lector)
        {
            return new OpcionCatalogo
            {
                Codigo = Convert.ToInt32(lector["CODIGO"]),
                CodRef = Convert.ToString(lector["CODREF"]).Trim(),
                Nombre = Convert.ToString(lector["NOMBRE"]),
                Imagen = Convert.ToString(lector["IMAGEN"]),
                Precio = Convert.ToDecimal(lector["PRECIO"]),
                Activo = Convert.ToBoolean(lector["ACTIVO"])
            };
        }
    }
}
