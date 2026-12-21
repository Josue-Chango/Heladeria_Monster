using System.Globalization;

namespace WebMonster.Models
{
    /// <summary>
    /// Utilidades de formato compartidas por las vistas: montos en
    /// dólares (USD) con dos decimales y el separador decimal con punto,
    /// independiente de la cultura del servidor.
    /// </summary>
    public static class Formateador
    {
        /// <summary>Formatea un monto como "$ 1.50" (USD, dos decimales).</summary>
        public static string Dinero(decimal monto)
        {
            return "$ " + monto.ToString("N2", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Normaliza el texto de precio escrito por el usuario: admite
        /// coma decimal ("1,50") y punto ("1.50"); devuelve el decimal o
        /// null si no es un monto válido.
        /// </summary>
        public static decimal? Precio(string texto)
        {
            string normalizado = (texto ?? "").Trim().Replace(",", ".");
            decimal valor;
            if (decimal.TryParse(normalizado, NumberStyles.Number,
                    CultureInfo.InvariantCulture, out valor))
            {
                return valor;
            }
            return null;
        }
    }
}