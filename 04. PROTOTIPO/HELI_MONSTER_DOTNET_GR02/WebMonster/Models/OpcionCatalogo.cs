namespace WebMonster.Models
{
    /// <summary>
    /// Opción del menú del pedido (catálogo): helado, cono o extra.
    /// Compartida por las tres tablas del diagrama físico
    /// (HEHEL_HELADO / HECON_CONO / HEEXT_EXTRA).
    /// </summary>
    public class OpcionCatalogo
    {
        public int Codigo { get; set; }
        public string CodRef { get; set; }
        public string Nombre { get; set; }
        public string Imagen { get; set; }
        public bool Activo { get; set; }

        /// <summary>Precio unitario de la opción en USD (HE*_PRECIO).</summary>
        public decimal Precio { get; set; }
    }
}
