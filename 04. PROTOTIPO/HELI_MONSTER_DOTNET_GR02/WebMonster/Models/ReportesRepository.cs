using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace WebMonster.Models
{
    /// <summary>
    /// Datos para los reportes de impresión del aplicativo (M-08):
    /// la factura del pedido (resumen tipo factura con cliente, helado,
    /// cono, extras y fotografía) y los listados de pedidos y catálogo.
    ///
    /// Igual que en el proyecto de referencia, el equivalente de los PDF se
    /// resuelve con vistas Razor de impresión: cada reporte abre una página
    /// con el diseño final y se obtiene el PDF con el diálogo del navegador
    /// (Ctrl+P → "Guardar como PDF").
    /// </summary>
    public class ReportesRepository
    {
        /// <summary>
        /// Datos completos de un pedido para la factura. La clave del primer
        /// DataTable es "Factura" (cabecera), y "Extras" las filas de los
        /// extras del pedido.
        /// </summary>
        public DataSet Factura(long codigoPedido)
        {
            DataSet datos = new DataSet("Factura");

            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                string sqlCabecera =
                    "SELECT p.HEPED_CODIGO, p.HEPED_FECCON, p.HEPED_OBSERV, " +
                    "       cl.HECLI_CODIGO, cl.HECLI_NOMBRE, cl.HECLI_APELLI, " +
                    "       cl.HECLI_CORREO, cl.HECLI_CEDULA, " +
                    "       h.HEHEL_NOMBRE, h.HEHEL_CODREF, h.HEHEL_IMAGEN, " +
                    "       c.HECON_NOMBRE, c.HECON_CODREF, c.HECON_IMAGEN, " +
                    "       f.HEFOT_NOMALM, f.HEFOT_RUTA, f.HEFOT_MIME, f.HEFOT_TAMBYT, " +
                    "       (SELECT COUNT(*) FROM HEPXE_PEDIDO_EXTRA px WHERE px.HEPED_CODIGO = p.HEPED_CODIGO) AS EXTRAS_N " +
                    "FROM HEPED_PEDIDO p " +
                    "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = p.HECLI_CODIGO " +
                    "INNER JOIN HEHEL_HELADO h ON h.HEHEL_CODIGO = p.HEHEL_CODIGO " +
                    "INNER JOIN HECON_CONO c ON c.HECON_CODIGO = p.HECON_CODIGO " +
                    "LEFT JOIN HEFOT_FOTOGRAFIA f ON f.HEPED_CODIGO = p.HEPED_CODIGO " +
                    "WHERE p.HEPED_CODIGO = @pedido";

                using (SqlDataAdapter adaptador = new SqlDataAdapter(sqlCabecera, conexion))
                {
                    adaptador.SelectCommand.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                    adaptador.Fill(datos, "Factura");
                }

                string sqlExtras =
                    "SELECT e.HEEXT_CODREF, e.HEEXT_NOMBRE, e.HEEXT_IMAGEN " +
                    "FROM HEPXE_PEDIDO_EXTRA px " +
                    "INNER JOIN HEEXT_EXTRA e ON e.HEEXT_CODIGO = px.HEEXT_CODIGO " +
                    "WHERE px.HEPED_CODIGO = @pedido " +
                    "ORDER BY e.HEEXT_CODIGO";

                using (SqlDataAdapter adaptador = new SqlDataAdapter(sqlExtras, conexion))
                {
                    adaptador.SelectCommand.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido;
                    adaptador.Fill(datos, "Extras");
                }
            }

            if (datos.Tables["Factura"].Rows.Count == 0)
            {
                throw new InvalidOperationException(
                    "El pedido " + codigoPedido + " no existe.");
            }
            return datos;
        }

        /// <summary>
        /// Reporte de pedidos confirmados con filtros opcionales: día
        /// (yyyy-MM-dd), documento (cédula/pasaporte), sabor de helado y de
        /// cono (código del catálogo) y nombre del cliente.
        /// </summary>
        public DataSet Pedidos(string dia, string documento, string helado, string cono, string cliente)
        {
            DataSet datos = new DataSet("Pedidos");
            var condiciones = new List<string>();
            var parametros = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(dia))
            {
                DateTime fechaFiltro;
                if (DateTime.TryParse(dia, out fechaFiltro))
                {
                    condiciones.Add("CAST(p.HEPED_FECCON AS DATE) = @dia");
                    parametros.Add(new SqlParameter("@dia", SqlDbType.Date) { Value = fechaFiltro.Date });
                }
            }
            if (!string.IsNullOrWhiteSpace(documento))
            {
                condiciones.Add("cl.HECLI_CEDULA = @documento");
                parametros.Add(new SqlParameter("@documento", SqlDbType.VarChar, 30) { Value = documento });
            }
            if (!string.IsNullOrWhiteSpace(helado))
            {
                int codHelado;
                if (int.TryParse(helado, out codHelado))
                {
                    condiciones.Add("p.HEHEL_CODIGO = @helado");
                    parametros.Add(new SqlParameter("@helado", SqlDbType.Int) { Value = codHelado });
                }
            }
            if (!string.IsNullOrWhiteSpace(cono))
            {
                int codCono;
                if (int.TryParse(cono, out codCono))
                {
                    condiciones.Add("p.HECON_CODIGO = @cono");
                    parametros.Add(new SqlParameter("@cono", SqlDbType.Int) { Value = codCono });
                }
            }
            if (!string.IsNullOrWhiteSpace(cliente))
            {
                condiciones.Add("CONCAT(cl.HECLI_NOMBRE, ' ', cl.HECLI_APELLI) LIKE @cliente");
                parametros.Add(new SqlParameter("@cliente", SqlDbType.VarChar, 130) { Value = "%" + cliente + "%" });
            }

            string filtro = condiciones.Count > 0
                ? "WHERE " + string.Join(" AND ", condiciones.ToArray())
                : "";

            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                string sql =
                    "SELECT p.HEPED_CODIGO, p.HEPED_FECCON, " +
                    "       CONCAT(cl.HECLI_NOMBRE, ' ', cl.HECLI_APELLI) AS CLIENTE, " +
                    "       cl.HECLI_CEDULA, " +
                    "       h.HEHEL_NOMBRE, c.HECON_NOMBRE, " +
                    "       (SELECT COUNT(*) FROM HEPXE_PEDIDO_EXTRA px WHERE px.HEPED_CODIGO = p.HEPED_CODIGO) AS EXTRAS_N, " +
                    "       p.HEPED_OBSERV " +
                    "FROM HEPED_PEDIDO p " +
                    "INNER JOIN HECLI_CLIENTE cl ON cl.HECLI_CODIGO = p.HECLI_CODIGO " +
                    "INNER JOIN HEHEL_HELADO h ON h.HEHEL_CODIGO = p.HEHEL_CODIGO " +
                    "INNER JOIN HECON_CONO c ON c.HECON_CODIGO = p.HECON_CODIGO " +
                    filtro +
                    " ORDER BY p.HEPED_FECCON DESC, p.HEPED_CODIGO DESC";

                using (SqlDataAdapter adaptador = new SqlDataAdapter(sql, conexion))
                {
                    foreach (SqlParameter parametro in parametros)
                    {
                        adaptador.SelectCommand.Parameters.Add(parametro);
                    }
                    adaptador.Fill(datos, "Pedidos");
                }
            }
            return datos;
        }

        /// <summary>Reporte del catálogo del menú (helados, conos y extras).</summary>
        public DataSet Catalogo()
        {
            DataSet datos = new DataSet("Catalogo");
            using (SqlConnection conexion = ConexionBD.Obtener())
            {
                string sql =
                    "SELECT 'Helado' AS TIPO, HEHEL_CODREF AS CODREF, HEHEL_NOMBRE AS NOMBRE, " +
                    "       HEHEL_IMAGEN AS IMAGEN, HEHEL_ACTIVO AS ACTIVO " +
                    "FROM HEHEL_HELADO " +
                    "UNION ALL " +
                    "SELECT 'Cono' AS TIPO, HECON_CODREF AS CODREF, HECON_NOMBRE AS NOMBRE, " +
                    "       HECON_IMAGEN AS IMAGEN, HECON_ACTIVO AS ACTIVO " +
                    "FROM HECON_CONO " +
                    "UNION ALL " +
                    "SELECT 'Extra' AS TIPO, HEEXT_CODREF AS CODREF, HEEXT_NOMBRE AS NOMBRE, " +
                    "       HEEXT_IMAGEN AS IMAGEN, HEEXT_ACTIVO AS ACTIVO " +
                    "FROM HEEXT_EXTRA " +
                    "ORDER BY TIPO, NOMBRE";

                using (SqlDataAdapter adaptador = new SqlDataAdapter(sql, conexion))
                {
                    adaptador.Fill(datos, "Catalogo");
                }
            }
            return datos;
        }
    }
}
