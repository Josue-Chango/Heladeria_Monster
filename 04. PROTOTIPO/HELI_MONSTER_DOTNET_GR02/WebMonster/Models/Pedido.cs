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

    /// <summary>Datos listos para confirmar un pedido (M-06, CU-006).</summary>
    public class PedidoNuevo
    {
        /// <summary>Cliente propietario: SIEMPRE tomado de la sesión (RF-HEL-018).</summary>
        public long CodCliente { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Correo { get; set; }
        public string Cedula { get; set; }
        public int CodHelado { get; set; }
        public int CodCono { get; set; }
        public List<int> CodigosExtras { get; set; }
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

        public string HeladoNombre { get; set; }
        public string HeladoCodRef { get; set; }
        public string HeladoImagen { get; set; }

        public string ConoNombre { get; set; }
        public string ConoCodRef { get; set; }
        public string ConoImagen { get; set; }

        public List<OpcionCatalogo> Extras { get; set; }
    }

    /// <summary>Pedido resumido para la lista de consulta y los reportes.</summary>
    public class PedidoListado
    {
        public long Codigo { get; set; }
        public DateTime FechaConfirmacion { get; set; }
        public long CodCliente { get; set; }
        public string NombreCliente { get; set; }
        public string HeladoNombre { get; set; }
        public string ConoNombre { get; set; }
        public string ExtrasTexto { get; set; }
        public int CantidadExtras { get; set; }
        public string Observaciones { get; set; }
    }
}
