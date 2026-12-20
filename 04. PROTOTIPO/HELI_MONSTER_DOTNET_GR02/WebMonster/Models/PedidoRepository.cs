using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text;

namespace WebMonster.Models
{
    /// <summary>
    /// Acceso a datos de los PEDIDOS (HEPED_PEDIDO) del SIHM.
    ///
    /// Confirmación (CU-006): guarda en UNA transacción la actualización del
    /// cliente autenticado, el pedido, sus extras, la fotografía opcional y
    /// el evento de trazabilidad (RF-HEL-019 a RF-HEL-023, RN-029, RN-030).
    /// Si algo falla, se ejecuta ROLLBACK y no queda pedido parcial.
    ///
    /// Consulta (CU-007): el resumen se lee por identificador y SIEMPRE
    /// filtrando por el cliente de la cuenta autenticada (RF-HEL-034,
    /// RN-033, RN-035 a RN-038).
    /// </summary>
    public class PedidoRepository
    {
        private const string SqlSiguienteCodigo =
            "SELECT ISNULL(MAX(HEPED_CODIGO), 0) + 1 FROM HEPED_PEDIDO";

        /// <summary>
        /// Confirma un pedido completo en una única transacción.
        /// Devuelve el identificador del pedido confirmado.
        /// </summary>
        public long Registrar(PedidoNuevo datos)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    long codigo = Registrar(conexion, transaccion, datos);
                    transaccion.Commit();
                    return codigo;
                }
                catch (Exception)
                {
                    try { transaccion.Rollback(); } catch (Exception) { /* conexión rota */ }
                    throw;
                }
            }
        }

        private long Registrar(SqlConnection conexion, SqlTransaction transaccion, PedidoNuevo datos)
        {
            // 1. El propietario es el cliente de la cuenta autenticada
            //    (RF-HEL-018, RN-038). Nunca se acepta un propietario enviado
            //    por el navegador. Si el cliente tiene cédula/pasaporte
            //    registrado debe coincidir; si no tiene, se acepta el que
            //    escriba (facturación) o se queda como Consumidor Final.
            using (SqlCommand comando = new SqlCommand(
                "SELECT HECLI_CEDULA FROM HECLI_CLIENTE WHERE HECLI_CODIGO = @cliente",
                conexion, transaccion))
            {
                comando.Parameters.Add("@cliente", SqlDbType.BigInt).Value = datos.CodCliente;
                object cedulaRegistrada = comando.ExecuteScalar();
                bool clienteExiste = cedulaRegistrada != null;
                bool sinDocumentoRegistrado = cedulaRegistrada == null || cedulaRegistrada == DBNull.Value
                    || string.IsNullOrWhiteSpace(Convert.ToString(cedulaRegistrada));
                if (!clienteExiste)
                {
                    throw new ExcepcionNegocio(
                        "No se encontró el cliente de la cuenta autenticada. Inicie sesión nuevamente.");
                }
                string cedulaCliente = sinDocumentoRegistrado ? "" : Convert.ToString(cedulaRegistrada).Trim();
                bool pedidoSinDocumento = string.IsNullOrWhiteSpace(datos.Cedula);
                if (!sinDocumentoRegistrado && !pedidoSinDocumento
                    && !string.Equals(cedulaCliente, datos.Cedula.Trim(), StringComparison.Ordinal))
                {
                    throw new ExcepcionNegocio(
                        "El documento de facturación no corresponde a la cuenta autenticada; "
                        + "el pedido debe confirmarse con su propio documento.");
                }
            }

            // 2. Validar el catálogo en el SERVIDOR: helado, cono y extras
            //    deben existir y estar activos (RF-HEL-016, RN-007, RN-017).
            ValidarCatalogo(conexion, transaccion, "HEHEL_HELADO", "HEHEL_CODIGO", datos.CodHelado,
                "El sabor de helado seleccionado ya no está disponible.");
            ValidarCatalogo(conexion, transaccion, "HECON_CONO", "HECON_CODIGO", datos.CodCono,
                "El sabor de cono seleccionado ya no está disponible.");

            HashSet<int> extras = new HashSet<int>();
            if (datos.CodigosExtras != null)
            {
                foreach (int codigo in datos.CodigosExtras)
                {
                    extras.Add(codigo); // Un extra no se registra dos veces (RN-005).
                }
            }
            foreach (int codigo in extras)
            {
                ValidarCatalogo(conexion, transaccion, "HEEXT_EXTRA", "HEEXT_CODIGO", codigo,
                    "Uno de los extras seleccionados ya no está disponible.");
            }

            // 3. Actualizar los datos de contacto del cliente autenticado
            //    (nombre, apellido, correo). La cédula no cambia.
            ClienteRepository.ActualizarContacto(conexion, transaccion, datos.CodCliente,
                datos.Nombre, datos.Apellido, datos.Correo, datos.Cedula);

            // 4. Insertar el pedido con identificador y fecha del servidor
            //    (RF-HEL-019, RN-025, RN-026).
            long codigoPedido;
            using (SqlCommand comando = new SqlCommand(SqlSiguienteCodigo, conexion, transaccion))
            {
                codigoPedido = Convert.ToInt64(comando.ExecuteScalar());
            }
            using (SqlCommand comando = new SqlCommand(
                "INSERT INTO HEPED_PEDIDO (HEPED_CODIGO, HECLI_CODIGO, HEHEL_CODIGO, HECON_CODIGO, " +
                "HEPED_FECCON, HEPED_OBSERV) VALUES (@codigo, @cliente, @helado, @cono, GETDATE(), @observ)",
                conexion, transaccion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codigoPedido;
                comando.Parameters.Add("@cliente", SqlDbType.BigInt).Value = datos.CodCliente;
                comando.Parameters.Add("@helado", SqlDbType.Int).Value = datos.CodHelado;
                comando.Parameters.Add("@cono", SqlDbType.Int).Value = datos.CodCono;
                comando.Parameters.Add("@observ", SqlDbType.VarChar, 250).Value =
                    (object)datos.Observaciones ?? DBNull.Value;
                comando.ExecuteNonQuery();
            }

            // 5. Insertar la fotografía opcional y su referencia (RF-HEL-008,
            //    RN-022, RN-032). El archivo físico lo escribe el controlador
            //    DESPUÉS del commit para no dejar huérfanos si falla.
            string nombreFotografia = null;
            string rutaFotografia = null;
            if (datos.FotoBytes != null && datos.FotoBytes.Length > 0)
            {
                nombreFotografia = GenerarNombreFotografia(conexion, transaccion, datos.FotoMime);
                rutaFotografia = "fotos_clientes/" + nombreFotografia;
                using (SqlCommand comando = new SqlCommand(
                    "INSERT INTO HEFOT_FOTOGRAFIA (HEFOT_CODIGO, HEPED_CODIGO, HEFOT_NOMALM, HEFOT_RUTA, " +
                    "HEFOT_MIME, HEFOT_TAMBYT, HEFOT_FECCAR) " +
                    "VALUES ((SELECT ISNULL(MAX(HEFOT_CODIGO), 0) + 1 FROM HEFOT_FOTOGRAFIA), " +
                    "@pedido, @nomalm, @ruta, @mime, @tam, GETDATE())",
                    conexion, transaccion))
                {
                    comando.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                    comando.Parameters.Add("@nomalm", SqlDbType.VarChar, 120).Value = nombreFotografia;
                    comando.Parameters.Add("@ruta", SqlDbType.VarChar, 255).Value = rutaFotografia;
                    comando.Parameters.Add("@mime", SqlDbType.VarChar, 50).Value = datos.FotoMime;
                    comando.Parameters.Add("@tam", SqlDbType.BigInt).Value = datos.FotoBytes.Length;
                    comando.ExecuteNonQuery();
                }
            }

            // 6. Insertar los extras seleccionados, una fila por extra (RF-HEL-020).
            foreach (int codigoExtra in extras)
            {
                using (SqlCommand comando = new SqlCommand(
                    "INSERT INTO HEPXE_PEDIDO_EXTRA (HEEXT_CODIGO, HEPED_CODIGO, HEPXE_FECREG) " +
                    "VALUES (@extra, @pedido, GETDATE())",
                    conexion, transaccion))
                {
                    comando.Parameters.Add("@extra", SqlDbType.Int).Value = codigoExtra;
                    comando.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                    comando.ExecuteNonQuery();
                }
            }

            // 7. Evento de trazabilidad del registro (RF-HEL-031).
            RegistrarEvento(conexion, transaccion, codigoPedido, "CONFIRMADO",
                "Pedido " + codigoPedido + " confirmado por la cuenta autenticada"
                + (nombreFotografia != null ? " con fotografía " + nombreFotografia : "")
                + "; extras: " + extras.Count);

            return codigoPedido;
        }

        /// <summary>Comprueba que una opción del catálogo exista y esté activa.</summary>
        private void ValidarCatalogo(SqlConnection conexion, SqlTransaction transaccion,
                string tabla, string columnaCodigo, int codigo, string mensaje)
        {
            using (SqlCommand comando = new SqlCommand(
                "SELECT COUNT(*) FROM " + tabla +
                " WHERE " + columnaCodigo + " = @codigo AND " + columnaActivo(tabla) + " = 1",
                conexion, transaccion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Int).Value = codigo;
                if (Convert.ToInt32(comando.ExecuteScalar()) == 0)
                {
                    throw new ExcepcionNegocio(mensaje);
                }
            }
        }

        private static string columnaActivo(string tabla)
        {
            switch (tabla)
            {
                case "HEHEL_HELADO": return "HEHEL_ACTIVO";
                case "HECON_CONO": return "HECON_ACTIVO";
                default: return "HEEXT_ACTIVO";
            }
        }

        /// <summary>
        /// Nombre seguro de la fotografía: generado por el servidor, sin usar
        /// el nombre original del archivo (RN-022).
        /// </summary>
        private string GenerarNombreFotografia(SqlConnection conexion, SqlTransaction transaccion, string mime)
        {
            string extension;
            switch (mime)
            {
                case "image/png": extension = ".png"; break;
                case "image/webp": extension = ".webp"; break;
                default: extension = ".jpg"; break;
            }
            string nombre;
            using (SqlCommand comando = new SqlCommand(
                "SELECT COUNT(*) FROM HEFOT_FOTOGRAFIA WHERE HEFOT_NOMALM = @nombre",
                conexion, transaccion))
            {
                int intento = 0;
                do
                {
                    intento++;
                    nombre = "FOTO_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + intento + extension;
                    comando.Parameters.Clear();
                    comando.Parameters.Add("@nombre", SqlDbType.VarChar, 120).Value = nombre;
                }
                while (Convert.ToInt32(comando.ExecuteScalar()) > 0 && intento < 1000);
            }
            return nombre;
        }

        /// <summary>
        /// Lee el resumen del pedido por identificador, SIEMPRE filtrando por
        /// el cliente de la cuenta autenticada (RF-HEL-034). Devuelve null si
        /// el pedido no existe o no pertenece a la cuenta (RN-035).
        /// </summary>
        public ResumenPedido BuscarResumen(long codigoPedido, long codClienteSesion)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                string sql =
                    "SELECT p.HEPED_CODIGO, p.HEPED_FECCON, p.HEPED_OBSERV, " +
                    "       cl.HECLI_NOMBRE, cl.HECLI_APELLI, cl.HECLI_CORREO, cl.HECLI_CEDULA, cl.HECLI_FOTO, " +
                    "       h.HEHEL_NOMBRE, h.HEHEL_CODREF, h.HEHEL_IMAGEN, " +
                    "       c.HECON_NOMBRE, c.HECON_CODREF, c.HECON_IMAGEN, " +
                    "       f.HEFOT_CODIGO, f.HEFOT_NOMALM, f.HEFOT_RUTA, f.HEFOT_MIME, f.HEFOT_TAMBYT, f.HEFOT_FECCAR " +
                    "FROM HEPED_PEDIDO p " +
                    "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = p.HECLI_CODIGO " +
                    "INNER JOIN HEHEL_HELADO h ON h.HEHEL_CODIGO = p.HEHEL_CODIGO " +
                    "INNER JOIN HECON_CONO c ON c.HECON_CODIGO = p.HECON_CODIGO " +
                    "LEFT JOIN HEFOT_FOTOGRAFIA f ON f.HEPED_CODIGO = p.HEPED_CODIGO " +
                    "WHERE p.HEPED_CODIGO = @pedido AND p.HECLI_CODIGO = @cliente";

                using (SqlCommand comando = new SqlCommand(sql, conexion))
                {
                    comando.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                    comando.Parameters.Add("@cliente", SqlDbType.BigInt).Value = codClienteSesion;
                    using (SqlDataReader lector = comando.ExecuteReader())
                    {
                        if (!lector.Read())
                        {
                            return null; // Pedido ajeno o inexistente: mismo mensaje (RN-035).
                        }
                        return MapearResumen(lector);
                    }
                }
            }
        }

        private ResumenPedido MapearResumen(SqlDataReader lector)
        {
            ResumenPedido resumen = new ResumenPedido
            {
                Codigo = Convert.ToInt64(lector["HEPED_CODIGO"]),
                FechaConfirmacion = Convert.ToDateTime(lector["HEPED_FECCON"]),
                Observaciones = Leer(lector, "HEPED_OBSERV"),
                NombreCliente = Leer(lector, "HECLI_NOMBRE"),
                ApellidoCliente = Leer(lector, "HECLI_APELLI"),
                CorreoCliente = Leer(lector, "HECLI_CORREO"),
                CedulaCliente = Leer(lector, "HECLI_CEDULA"),
                FotoCliente = Leer(lector, "HECLI_FOTO"),
                HeladoNombre = Leer(lector, "HEHEL_NOMBRE"),
                HeladoCodRef = Leer(lector, "HEHEL_CODREF"),
                HeladoImagen = Leer(lector, "HEHEL_IMAGEN"),
                ConoNombre = Leer(lector, "HECON_NOMBRE"),
                ConoCodRef = Leer(lector, "HECON_CODREF"),
                ConoImagen = Leer(lector, "HECON_IMAGEN"),
                Extras = new List<OpcionCatalogo>()
            };

            object codigoFoto = lector["HEFOT_CODIGO"];
            if (codigoFoto != DBNull.Value)
            {
                resumen.Foto = new FotoPedido
                {
                    Codigo = Convert.ToInt32(codigoFoto),
                    NombreAlmacen = Leer(lector, "HEFOT_NOMALM"),
                    Ruta = Leer(lector, "HEFOT_RUTA"),
                    Mime = Leer(lector, "HEFOT_MIME"),
                    TamBytes = Convert.ToInt64(lector["HEFOT_TAMBYT"]),
                    FechaCarga = Convert.ToDateTime(lector["HEFOT_FECCAR"])
                };
            }
            return resumen;
        }

        /// <summary>
        /// Carga los extras del pedido (RN-006: solo los seleccionados).
        /// Se llama después de MapearResumen con la misma conexión.
        /// </summary>
        public List<OpcionCatalogo> ExtrasDePedido(long codigoPedido)
        {
            List<OpcionCatalogo> extras = new List<OpcionCatalogo>();
            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(
                "SELECT e.HEEXT_CODIGO, e.HEEXT_CODREF, e.HEEXT_NOMBRE, e.HEEXT_IMAGEN " +
                "FROM HEPXE_PEDIDO_EXTRA px " +
                "INNER JOIN HEEXT_EXTRA e ON e.HEEXT_CODIGO = px.HEEXT_CODIGO " +
                "WHERE px.HEPED_CODIGO = @pedido " +
                "ORDER BY e.HEEXT_CODIGO", conexion))
            {
                comando.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        extras.Add(new OpcionCatalogo
                        {
                            Codigo = Convert.ToInt32(lector["HEEXT_CODIGO"]),
                            CodRef = Leer(lector, "HEEXT_CODREF"),
                            Nombre = Leer(lector, "HEEXT_NOMBRE"),
                            Imagen = Leer(lector, "HEEXT_IMAGEN"),
                            Activo = true
                        });
                    }
                }
            }
            return extras;
        }

        /// <summary>Pedidos del cliente autenticado (consulta, CU-007).</summary>
        public List<PedidoListado> ListarPorCliente(long codCliente)
        {
            return ListarBase(
                "WHERE p.HECLI_CODIGO = @cliente",
                comando => comando.Parameters.Add("@cliente", SqlDbType.BigInt).Value = codCliente);
        }

        /// <summary>Todos los pedidos (reporte de pedidos).</summary>
        public List<PedidoListado> ListarTodos(int limite = 200)
        {
            List<PedidoListado> lista = ListarBase("");
            if (lista.Count > limite)
            {
                lista.RemoveRange(limite, lista.Count - limite);
            }
            return lista;
        }

        private List<PedidoListado> ListarBase(string filtro, Action<SqlCommand> agregarParametros = null)
        {
            List<PedidoListado> lista = new List<PedidoListado>();
            string sql =
                "SELECT p.HEPED_CODIGO, p.HEPED_FECCON, p.HEPED_OBSERV, " +
                "       cl.HECLI_CODIGO, CONCAT(cl.HECLI_NOMBRE, ' ', cl.HECLI_APELLI) AS CLIENTE, " +
                "       h.HEHEL_NOMBRE, c.HECON_NOMBRE, " +
                "       (SELECT COUNT(*) FROM HEPXE_PEDIDO_EXTRA px WHERE px.HEPED_CODIGO = p.HEPED_CODIGO) AS EXTRAS_N " +
                "FROM HEPED_PEDIDO p " +
                "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = p.HECLI_CODIGO " +
                "INNER JOIN HEHEL_HELADO h ON h.HEHEL_CODIGO = p.HEHEL_CODIGO " +
                "INNER JOIN HECON_CONO c ON c.HECON_CODIGO = p.HECON_CODIGO " +
                filtro +
                " ORDER BY p.HEPED_FECCON DESC, p.HEPED_CODIGO DESC";

            using (SqlConnection conexion = ConexionBD.Obtener())
            using (SqlCommand comando = new SqlCommand(sql, conexion))
            {
                if (agregarParametros != null)
                {
                    agregarParametros(comando);
                }
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                    {
                        lista.Add(new PedidoListado
                        {
                            Codigo = Convert.ToInt64(lector["HEPED_CODIGO"]),
                            FechaConfirmacion = Convert.ToDateTime(lector["HEPED_FECCON"]),
                            CodCliente = Convert.ToInt64(lector["HECLI_CODIGO"]),
                            NombreCliente = Leer(lector, "CLIENTE"),
                            HeladoNombre = Leer(lector, "HEHEL_NOMBRE"),
                            ConoNombre = Leer(lector, "HECON_NOMBRE"),
                            CantidadExtras = Convert.ToInt32(lector["EXTRAS_N"]),
                            Observaciones = Leer(lector, "HEPED_OBSERV")
                        });
                    }
                }
            }
            return lista;
        }

        /// <summary>
        /// Registra un evento de trazabilidad (RF-HEL-031). Se usa dentro de
        /// transacciones y también fuera (errores de consulta).
        /// </summary>
        public static void RegistrarEvento(SqlConnection conexion, SqlTransaction transaccion,
                long? codigoPedido, string tipo, string descripcion)
        {
            using (SqlCommand comando = new SqlCommand(
                "INSERT INTO HEEVE_EVENTO (HEEVE_CODIGO, HEPED_CODIGO, HEEVE_TIPO, HEEVE_DESCRI, HEEVE_FECEVE) " +
                "VALUES ((SELECT ISNULL(MAX(HEEVE_CODIGO), 0) + 1 FROM HEEVE_EVENTO), " +
                "@pedido, @tipo, @descri, GETDATE())",
                conexion, transaccion))
            {
                comando.Parameters.Add("@pedido", SqlDbType.BigInt).Value = (object)codigoPedido ?? DBNull.Value;
                comando.Parameters.Add("@tipo", SqlDbType.VarChar, 30).Value = tipo;
                comando.Parameters.Add("@descri", SqlDbType.VarChar, 255).Value = descripcion;
                comando.ExecuteNonQuery();
            }
        }

        /// <summary>Evento fuera de transacción (trazabilidad de errores).</summary>
        public void RegistrarEvento(long? codigoPedido, string tipo, string descripcion)
        {
            try
            {
                using (SqlConnection conexion = ConexionBD.Obtener())
                {
                    RegistrarEvento(conexion, null, codigoPedido, tipo, descripcion);
                }
            }
            catch (Exception)
            {
                // La trazabilidad no debe romper la operación del usuario.
            }
        }

        private static string Leer(SqlDataReader lector, string columna)
        {
            object valor = lector[columna];
            return valor == DBNull.Value ? null : Convert.ToString(valor);
        }
    }
}
