using System;
using System.Collections.Generic;

namespace WebMonster.Models
{
    /// <summary>
    /// Excepción de reglas de negocio del pedido (datos inválidos,
    /// catálogo manipulado, cédula ajena...). El controlador la convierte
    /// en mensaje funcional (MSG-001 a MSG-009) sin exponer detalles
    /// técnicos (RN-023).
    /// </summary>
    public class ExcepcionNegocio : Exception
    {
        public ExcepcionNegocio(string mensaje) : base(mensaje)
        {
        }
    }

    /// <summary>
    /// Ítem del carrito de compras (M-06): un combo (helado + cono) con
    /// sus extras opcionales y la cantidad de unidades. Los códigos son
    /// los datos de negocio; los nombres/imagenes/precios solo decoran
    /// la vista del carrito y SIEMPRE se revalidan contra la base al
    /// confirmar (RF-HEL-016).
    /// </summary>
    public class ItemCarrito
    {
        public int CodHelado { get; set; }
        public int CodCono { get; set; }
        public int Cantidad { get; set; }
        public List<int> CodigosExtras { get; set; }

        // Datos de presentación (podrían quedar desfasados; la base manda).
        public string HeladoNombre { get; set; }
        public string HeladoImagen { get; set; }
        public string ConoNombre { get; set; }
        public string ConoImagen { get; set; }
        public List<OpcionCatalogo> Extras { get; set; }

        /// <summary>Precio unitario del combo (helado + cono) para la vista
        /// del carrito; al confirmar SIEMPRE se recalcula en el servidor.</summary>
        public decimal PrecioUnitario { get; set; }

        /// <summary>La opción del catálogo ya no existe o quedó inactiva.</summary>
        public bool NoDisponible { get; set; }

        /// <summary>Clave que identifica el combo: mismo helado, cono y
        /// extras = un solo ítem del carrito (se suma la cantidad).</summary>
        public string Clave()
        {
            List<int> extras = CodigosExtras ?? new List<int>();
            extras.Sort();
            return CodHelado + "|" + CodCono + "|" + string.Join(",", extras.ToArray());
        }
    }

    /// <summary>Datos listos para confirmar un pedido (M-06, CU-006).</summary>
    public class PedidoNuevo
    {
        /// <summary>Cliente propietario: SIEMPRE tomado de la sesión (RF-HEL-018).</summary>
        public long CodCliente { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Correo { get; set; }
        public string Cedula { get; set; }

        /// <summary>Líneas del pedido (ítems del carrito confirmados).</summary>
        public List<ItemCarrito> Lineas { get; set; }

        public string Observaciones { get; set; }

        /// <summary>Fotografía opcional validada antes de la transacción (CU-003).</summary>
        public byte[] FotoBytes { get; set; }
        public string FotoMime { get; set; }
    }

    /// <summary>Fotografía de perfil asociada al pedido (HEFOT_FOTOGRAFIA).</summary>
    public class FotoPedido
    {
        public int Codigo { get; set; }
        public string NombreAlmacen { get; set; }
        public string Ruta { get; set; }
        public string Mime { get; set; }
        public long TamBytes { get; set; }
        public DateTime FechaCarga { get; set; }
    }

    /// <summary>
    /// Línea confirmada de un pedido (HEPLD_PEDIDO_LINEA) leída de la base:
    /// un combo con cantidad, su precio unitario congelado y sus extras.
    /// </summary>
    public class LineaPedido
    {
        public long Codigo { get; set; }
        public int Cantidad { get; set; }

        public string HeladoNombre { get; set; }
        public string HeladoCodRef { get; set; }
        public string HeladoImagen { get; set; }

        public string ConoNombre { get; set; }
        public string ConoCodRef { get; set; }
        public string ConoImagen { get; set; }

        /// <summary>Precio unitario del combo (helado + cono) al confirmar.</summary>
        public decimal PrecioUnitario { get; set; }

        public List<OpcionCatalogo> Extras { get; set; }

        /// <summary>Suma de los precios de los extras de la línea.</summary>
        public decimal PrecioExtras
        {
            get
            {
                decimal suma = 0;
                if (Extras != null)
                {
                    foreach (OpcionCatalogo extra in Extras)
                    {
                        suma += extra.Precio;
                    }
                }
                return suma;
            }
        }

        /// <summary>Importe de la línea: (combo + extras) × cantidad.</summary>
        public decimal Subtotal
        {
            get { return (PrecioUnitario + PrecioExtras) * Cantidad; }
        }
    }

    /// <summary>
    /// Resumen del pedido leído de la base por identificador (M-07, CU-007,
    /// RF-HEL-024 a RF-HEL-030). Ningún dato viene de la sesión.
    /// </summary>
    public class ResumenPedido
    {
        public long Codigo { get; set; }
        public DateTime FechaConfirmacion { get; set; }
        public string Observaciones { get; set; }

        public string NombreCliente { get; set; }
        public string ApellidoCliente { get; set; }
        public string CorreoCliente { get; set; }
        public string CedulaCliente { get; set; }
        public FotoPedido Foto { get; set; }

        /// <summary>Fotografía de perfil del cliente (HECLI_FOTO), usada si el pedido no tiene una.</summary>
        public string FotoCliente { get; set; }

        /// <summary>Líneas confirmadas del pedido (uno o varios combos).</summary>
        public List<LineaPedido> Lineas { get; set; }

        /// <summary>Total del pedido: suma de los importes de las líneas.</summary>
        public decimal Total
        {
            get
            {
                decimal suma = 0;
                if (Lineas != null)
                {
                    foreach (LineaPedido linea in Lineas)
                    {
                        suma += linea.Subtotal;
                    }
                }
                return suma;
            }
        }

        /// <summary>Cantidad total de unidades (ítems) del pedido.</summary>
        public int CantidadItems
        {
            get
            {
                int suma = 0;
                if (Lineas != null)
                {
                    foreach (LineaPedido linea in Lineas)
                    {
                        suma += linea.Cantidad;
                    }
                }
                return suma;
            }
        }
    }

    /// <summary>Pedido resumido para la lista de consulta y los reportes.</summary>
    public class PedidoListado
    {
        public long Codigo { get; set; }
        public DateTime FechaConfirmacion { get; set; }
        public long CodCliente { get; set; }
        public string NombreCliente { get; set; }

        /// <summary>Resumen legible de las líneas: «2× Menta con Chocolate; 1× Chicle con Vainilla».</summary>
        public string LineasTexto { get; set; }

        /// <summary>Cantidad total de unidades del pedido.</summary>
        public int CantidadItems { get; set; }

        /// <summary>Total del pedido en USD (combos + extras).</summary>
        public decimal Total { get; set; }

        public string Observaciones { get; set; }
    }
}