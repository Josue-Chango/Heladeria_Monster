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
    /// Un pedido es una cabecera (HEPED_PEDIDO) con una o varias líneas
    /// (HEPLD_PEDIDO_LINEA): cada línea es un combo (helado + cono) con
    /// cantidad y precio unitario congelado al confirmar, más sus extras
    /// (HEPXE_PEDIDO_EXTRA, atados a la línea y también con precio
    /// congelado). Así una compra con carrito genera UNA sola factura.
    ///
    /// Confirmación (CU-006): guarda en UNA transacción la actualización
    /// del cliente autenticado, el pedido, sus líneas, los extras de cada
    /// línea, la fotografía opcional y el evento de trazabilidad
    /// (RF-HEL-019 a RF-HEL-023, RN-029, RN-030). Si algo falla, se
    /// ejecuta ROLLBACK y no queda pedido parcial.
    ///
    /// Consulta (CU-007): el resumen se lee por identificador y SIEMPRE
    /// filtrando por el cliente de la cuenta autenticada (RF-HEL-034,
    /// RN-033, RN-035 a RN-038).
    /// </summary>
    public class PedidoRepository
    {
        private const string SqlSiguientePedido =
            "SELECT ISNULL(MAX(HEPED_CODIGO), 0) + 1 FROM HEPED_PEDIDO";
        private const string SqlSiguienteLinea =
            "SELECT ISNULL(MAX(HEPLD_CODIGO), 0) + 1 FROM HEPLD_PEDIDO_LINEA";

        /// <summary>Cantidad máxima de unidades por línea del carrito.</summary>
        public const int MaxCantidadLinea = 99;

        /// <summary>
        /// Confirma un pedido completo (cabecera + líneas + extras) en una
        /// única transacción. Devuelve el identificador del pedido.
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

            // 2. Validar y calcular cada línea en el SERVIDOR: los códigos
            //    deben existir y estar activos y los precios SIEMPRE se
            //    leen de la base, nunca del navegador (RF-HEL-016, RN-007,
            //    RN-017, RN-024).
            List<LineaConfirmada> lineas = new List<LineaConfirmada>();
            foreach (ItemCarrito item in datos.Lineas ?? new List<ItemCarrito>())
            {
                if (item == null)
                {
                    continue;
                }
                if (item.Cantidad < 1 || item.Cantidad > MaxCantidadLinea)
                {
                    throw new ExcepcionNegocio(
                        "La cantidad de cada ítem debe estar entre 1 y " + MaxCantidadLinea + ".");
                }

                decimal precioHelado = PrecioActivo(conexion, transaccion,
                    "HEHEL_HELADO", "HEHEL_CODIGO", "HEHEL_PRECIO", item.CodHelado,
                    "Uno de los sabores de helado del carrito ya no está disponible.");
                decimal precioCono = PrecioActivo(conexion, transaccion,
                    "HECON_CONO", "HECON_CODIGO", "HECON_PRECIO", item.CodCono,
                    "Uno de los sabores de cono del carrito ya no está disponible.");

                // Un extra no se registra dos veces en la misma línea (RN-005).
                Dictionary<int, decimal> extras = new Dictionary<int, decimal>();
                if (item.CodigosExtras != null)
                {
                    foreach (int codigo in item.CodigosExtras)
                    {
                        if (!extras.ContainsKey(codigo))
                        {
                            extras.Add(codigo, 0);
                        }
                    }
                }
                List<KeyValuePair<int, decimal>> extrasOrdenados =
                    new List<KeyValuePair<int, decimal>>(extras);
                foreach (KeyValuePair<int, decimal> extra in extrasOrdenados)
                {
                    decimal precioExtra = PrecioActivo(conexion, transaccion,
                        "HEEXT_EXTRA", "HEEXT_CODIGO", "HEEXT_PRECIO", extra.Key,
                        "Uno de los extras del carrito ya no está disponible.");
                    extras[extra.Key] = precioExtra;
                }

                lineas.Add(new LineaConfirmada
                {
                    CodHelado = item.CodHelado,
                    CodCono = item.CodCono,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = precioHelado + precioCono,
                    Extras = extras
                });
            }
            if (lineas.Count == 0)
            {
                throw new ExcepcionNegocio(
                    "El carrito está vacío: agregue al menos un helado antes de confirmar el pedido.");
            }

            // 3. Actualizar los datos de contacto del cliente autenticado
            //    (nombre, apellido, correo). La cédula no cambia.
            ClienteRepository.ActualizarContacto(conexion, transaccion, datos.CodCliente,
                datos.Nombre, datos.Apellido, datos.Correo, datos.Cedula);

            // 4. Insertar la cabecera del pedido con identificador y fecha
            //    del servidor (RF-HEL-019, RN-025, RN-026).
            long codigoPedido;
            using (SqlCommand comando = new SqlCommand(SqlSiguientePedido, conexion, transaccion))
            {
                codigoPedido = Convert.ToInt64(comando.ExecuteScalar());
            }
            using (SqlCommand comando = new SqlCommand(
                "INSERT INTO HEPED_PEDIDO (HEPED_CODIGO, HECLI_CODIGO, HEPED_FECCON, HEPED_OBSERV) " +
                "VALUES (@codigo, @cliente, GETDATE(), @observ)",
                conexion, transaccion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.BigInt).Value = codigoPedido;
                comando.Parameters.Add("@cliente", SqlDbType.BigInt).Value = datos.CodCliente;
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

            // 6. Insertar las líneas del carrito y los extras de cada una
            //    (RF-HEL-020). El precio queda congelado: cambios futuros
            //    del catálogo no alteran pedidos ya confirmados.
            int items = 0;
            foreach (LineaConfirmada linea in lineas)
            {
                long codigoLinea;
                using (SqlCommand comando = new SqlCommand(SqlSiguienteLinea, conexion, transaccion))
                {
                    codigoLinea = Convert.ToInt64(comando.ExecuteScalar());
                }
                using (SqlCommand comando = new SqlCommand(
                    "INSERT INTO HEPLD_PEDIDO_LINEA (HEPLD_CODIGO, HEPED_CODIGO, HEHEL_CODIGO, " +
                    "HECON_CODIGO, HEPLD_CANTIDAD, HEPLD_PRECIO) " +
                    "VALUES (@linea, @pedido, @helado, @cono, @cantidad, @precio)",
                    conexion, transaccion))
                {
                    comando.Parameters.Add("@linea", SqlDbType.BigInt).Value = codigoLinea;
                    comando.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                    comando.Parameters.Add("@helado", SqlDbType.Int).Value = linea.CodHelado;
                    comando.Parameters.Add("@cono", SqlDbType.Int).Value = linea.CodCono;
                    comando.Parameters.Add("@cantidad", SqlDbType.Int).Value = linea.Cantidad;
                    comando.Parameters.Add("@precio", SqlDbType.Decimal).Value = linea.PrecioUnitario;
                    comando.Parameters["@precio"].Precision = 10;
                    comando.Parameters["@precio"].Scale = 2;
                    comando.ExecuteNonQuery();
                }

                foreach (KeyValuePair<int, decimal> extra in linea.Extras)
                {
                    using (SqlCommand comando = new SqlCommand(
                        "INSERT INTO HEPXE_PEDIDO_EXTRA (HEEXT_CODIGO, HEPLD_CODIGO, HEPXE_PRECIO, HEPXE_FECREG) " +
                        "VALUES (@extra, @linea, @precio, GETDATE())",
                        conexion, transaccion))
                    {
                        comando.Parameters.Add("@extra", SqlDbType.Int).Value = extra.Key;
                        comando.Parameters.Add("@linea", SqlDbType.BigInt).Value = codigoLinea;
                        comando.Parameters.Add("@precio", SqlDbType.Decimal).Value = extra.Value;
                        comando.Parameters["@precio"].Precision = 10;
                        comando.Parameters["@precio"].Scale = 2;
                        comando.ExecuteNonQuery();
                    }
                }

                items += linea.Cantidad;
            }

            // 7. Evento de trazabilidad del registro (RF-HEL-031).
            RegistrarEvento(conexion, transaccion, codigoPedido, "CONFIRMADO",
                "Pedido " + codigoPedido + " confirmado por la cuenta autenticada"
                + (nombreFotografia != null ? " con fotografía " + nombreFotografia : "")
                + "; líneas: " + lineas.Count + "; items: " + items);

            return codigoPedido;
        }

        /// <summary>
        /// Comprueba que una opción del catálogo exista y esté activa, y
        /// devuelve su precio vigente (nunca se confía en el precio del
        /// navegador).
        /// </summary>
        private decimal PrecioActivo(SqlConnection conexion, SqlTransaction transaccion,
                string tabla, string columnaCodigo, string columnaPrecio, int codigo, string mensaje)
        {
            using (SqlCommand comando = new SqlCommand(
                "SELECT " + columnaPrecio + " FROM " + tabla +
                " WHERE " + columnaCodigo + " = @codigo AND " + columnaActivo(tabla) + " = 1",
                conexion, transaccion))
            {
                comando.Parameters.Add("@codigo", SqlDbType.Int).Value = codigo;
                object precio = comando.ExecuteScalar();
                if (precio == null)
                {
                    throw new ExcepcionNegocio(mensaje);
                }
                return Convert.ToDecimal(precio);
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
        /// Lee la cabecera del pedido por identificador, SIEMPRE filtrando
        /// por el cliente de la cuenta autenticada (RF-HEL-034). Devuelve
        /// null si el pedido no existe o no pertenece a la cuenta (RN-035).
        /// Las líneas se cargan aparte con LineasDePedido.
        /// </summary>
        public ResumenPedido BuscarResumen(long codigoPedido, long codClienteSesion)
        {
            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                string sql =
                    "SELECT p.HEPED_CODIGO, p.HEPED_FECCON, p.HEPED_OBSERV, " +
                    "       cl.HECLI_NOMBRE, cl.HECLI_APELLI, cl.HECLI_CORREO, cl.HECLI_CEDULA, cl.HECLI_FOTO, " +
                    "       f.HEFOT_CODIGO, f.HEFOT_NOMALM, f.HEFOT_RUTA, f.HEFOT_MIME, f.HEFOT_TAMBYT, f.HEFOT_FECCAR " +
                    "FROM HEPED_PEDIDO p " +
                    "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = p.HECLI_CODIGO " +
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
                Lineas = new List<LineaPedido>()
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
        /// Carga las líneas confirmadas de un pedido con sus extras
        /// (HEPLD_PEDIDO_LINEA + HEPXE_PEDIDO_EXTRA), con los precios
        /// congelados al momento de la confirmación.
        /// </summary>
        public List<LineaPedido> LineasDePedido(long codigoPedido)
        {
            List<LineaPedido> lineas = new List<LineaPedido>();
            Dictionary<long, LineaPedido> indice = new Dictionary<long, LineaPedido>();
            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                using (SqlCommand comando = new SqlCommand(
                    "SELECT l.HEPLD_CODIGO, l.HEPLD_CANTIDAD, l.HEPLD_PRECIO, " +
                    "       h.HEHEL_NOMBRE, h.HEHEL_CODREF, h.HEHEL_IMAGEN, " +
                    "       c.HECON_NOMBRE, c.HECON_CODREF, c.HECON_IMAGEN " +
                    "FROM HEPLD_PEDIDO_LINEA l " +
                    "INNER JOIN HEHEL_HELADO h ON h.HEHEL_CODIGO = l.HEHEL_CODIGO " +
                    "INNER JOIN HECON_CONO c ON c.HECON_CODIGO = l.HECON_CODIGO " +
                    "WHERE l.HEPED_CODIGO = @pedido " +
                    "ORDER BY l.HEPLD_CODIGO", conexion))
                {
                    comando.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                    using (SqlDataReader lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            LineaPedido linea = new LineaPedido
                            {
                                Codigo = Convert.ToInt64(lector["HEPLD_CODIGO"]),
                                Cantidad = Convert.ToInt32(lector["HEPLD_CANTIDAD"]),
                                PrecioUnitario = Convert.ToDecimal(lector["HEPLD_PRECIO"]),
                                HeladoNombre = Leer(lector, "HEHEL_NOMBRE"),
                                HeladoCodRef = Leer(lector, "HEHEL_CODREF"),
                                HeladoImagen = Leer(lector, "HEHEL_IMAGEN"),
                                ConoNombre = Leer(lector, "HECON_NOMBRE"),
                                ConoCodRef = Leer(lector, "HECON_CODREF"),
                                ConoImagen = Leer(lector, "HECON_IMAGEN"),
                                Extras = new List<OpcionCatalogo>()
                            };
                            lineas.Add(linea);
                            indice.Add(linea.Codigo, linea);
                        }
                    }
                }

                using (SqlCommand comando = new SqlCommand(
                    "SELECT px.HEPLD_CODIGO, e.HEEXT_CODIGO, e.HEEXT_CODREF, e.HEEXT_NOMBRE, " +
                    "       e.HEEXT_IMAGEN, px.HEPXE_PRECIO " +
                    "FROM HEPXE_PEDIDO_EXTRA px " +
                    "INNER JOIN HEEXT_EXTRA e ON e.HEEXT_CODIGO = px.HEEXT_CODIGO " +
                    "INNER JOIN HEPLD_PEDIDO_LINEA l ON l.HEPLD_CODIGO = px.HEPLD_CODIGO " +
                    "WHERE l.HEPED_CODIGO = @pedido " +
                    "ORDER BY px.HEPLD_CODIGO, e.HEEXT_CODIGO", conexion))
                {
                    comando.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                    using (SqlDataReader lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            long codigoLinea = Convert.ToInt64(lector["HEPLD_CODIGO"]);
                            LineaPedido linea;
                            if (indice.TryGetValue(codigoLinea, out linea))
                            {
                                linea.Extras.Add(new OpcionCatalogo
                                {
                                    Codigo = Convert.ToInt32(lector["HEEXT_CODIGO"]),
                                    CodRef = Leer(lector, "HEEXT_CODREF"),
                                    Nombre = Leer(lector, "HEEXT_NOMBRE"),
                                    Imagen = Leer(lector, "HEEXT_IMAGEN"),
                                    Precio = Convert.ToDecimal(lector["HEPXE_PRECIO"]),
                                    Activo = true
                                });
                            }
                        }
                    }
                }
            }
            return lineas;
        }

        /// <summary>Pedidos del cliente autenticado (consulta, CU-007).</summary>
        public List<PedidoListado> ListarPorCliente(long codCliente)
        {
            return ListarBase(
                "WHERE p.HECLI_CODIGO = @cliente",
                comando => comando.Parameters.Add("@cliente", SqlDbType.BigInt).Value = codCliente);
        }

        /// <summary>Todos los pedidos (reporte de pedidos / facturación).</summary>
        public List<PedidoListado> ListarTodos(int limite = 200)
        {
            List<PedidoListado> lista = ListarBase("");
            if (lista.Count > limite)
            {
                lista.RemoveRange(limite, lista.Count - limite);
            }
            return lista;
        }

        /// <summary>
        /// Lista de pedidos con el resumen agregado de sus líneas (detalle,
        /// cantidad de ítems y total), calculado en dos consultas simples.
        /// </summary>
        private List<PedidoListado> ListarBase(string filtro, Action<SqlCommand> agregarParametros = null)
        {
            List<PedidoListado> lista = new List<PedidoListado>();
            Dictionary<long, PedidoListado> indice = new Dictionary<long, PedidoListado>();
            string sql =
                "SELECT p.HEPED_CODIGO, p.HEPED_FECCON, p.HEPED_OBSERV, " +
                "       cl.HECLI_CODIGO, CONCAT(cl.HECLI_NOMBRE, ' ', cl.HECLI_APELLI) AS CLIENTE " +
                "FROM HEPED_PEDIDO p " +
                "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = p.HECLI_CODIGO " +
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
                        PedidoListado pedido = new PedidoListado
                        {
                            Codigo = Convert.ToInt64(lector["HEPED_CODIGO"]),
                            FechaConfirmacion = Convert.ToDateTime(lector["HEPED_FECCON"]),
                            CodCliente = Convert.ToInt64(lector["HECLI_CODIGO"]),
                            NombreCliente = Leer(lector, "CLIENTE"),
                            Observaciones = Leer(lector, "HEPED_OBSERV"),
                            LineasTexto = "",
                            CantidadItems = 0
                        };
                        lista.Add(pedido);
                        indice.Add(pedido.Codigo, pedido);
                    }
                }

                // Líneas de los pedidos listados con su precio de combo y
                // la suma de precios de extras de la línea.
                using (SqlCommand comandoLineas = new SqlCommand(
                    "SELECT l.HEPED_CODIGO, l.HEPLD_CANTIDAD, l.HEPLD_PRECIO, " +
                    "       h.HEHEL_NOMBRE, c.HECON_NOMBRE, " +
                    "       (SELECT ISNULL(SUM(px.HEPXE_PRECIO), 0) FROM HEPXE_PEDIDO_EXTRA px " +
                    "        WHERE px.HEPLD_CODIGO = l.HEPLD_CODIGO) AS EXTRAS_PRECIO, " +
                    "       (SELECT COUNT(*) FROM HEPXE_PEDIDO_EXTRA px " +
                    "        WHERE px.HEPLD_CODIGO = l.HEPLD_CODIGO) AS EXTRAS_N " +
                    "FROM HEPLD_PEDIDO_LINEA l " +
                    "INNER JOIN HEHEL_HELADO h ON h.HEHEL_CODIGO = l.HEHEL_CODIGO " +
                    "INNER JOIN HECON_CONO c ON c.HECON_CODIGO = l.HECON_CODIGO " +
                    "ORDER BY l.HEPLD_CODIGO", conexion))
                using (SqlDataReader lectorLineas = comandoLineas.ExecuteReader())
                {
                    StringBuilder texto;
                    while (lectorLineas.Read())
                    {
                        long codigoPedido = Convert.ToInt64(lectorLineas["HEPED_CODIGO"]);
                        PedidoListado pedido;
                        if (!indice.TryGetValue(codigoPedido, out pedido))
                        {
                            continue;
                        }
                        int cantidad = Convert.ToInt32(lectorLineas["HEPLD_CANTIDAD"]);
                        decimal precioExtras = Convert.ToDecimal(lectorLineas["EXTRAS_PRECIO"]);
                        int numeroExtras = Convert.ToInt32(lectorLineas["EXTRAS_N"]);
                        pedido.CantidadItems += cantidad;
                        pedido.Total += (Convert.ToDecimal(lectorLineas["HEPLD_PRECIO"]) + precioExtras) * cantidad;

                        texto = new StringBuilder();
                        if (pedido.LineasTexto.Length > 0)
                        {
                            texto.Append(pedido.LineasTexto).Append("; ");
                        }
                        texto.Append(cantidad).Append("× ").Append(Leer(lectorLineas, "HEHEL_NOMBRE"))
                             .Append(" con ").Append(Leer(lectorLineas, "HECON_NOMBRE"));
                        if (numeroExtras > 0)
                        {
                            texto.Append(" (").Append(numeroExtras).Append(" extras)");
                        }
                        pedido.LineasTexto = texto.ToString();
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

        /// <summary>Datos ya validados de una línea lista para insertar.</summary>
        private class LineaConfirmada
        {
            public int CodHelado { get; set; }
            public int CodCono { get; set; }
            public int Cantidad { get; set; }
            public decimal PrecioUnitario { get; set; }
            public Dictionary<int, decimal> Extras { get; set; }
        }
    }
}