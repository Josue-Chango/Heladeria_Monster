using System;
using System.Text;

namespace WebMonster.Models
{
    /// <summary>
    /// Generación automática de códigos cortos a partir del nombre.
    ///
    /// Regla del módulo de catálogo: el código de referencia son las
    /// primeras letras del nombre con el prefijo del tipo (por ejemplo,
    /// "Chicle" → HEL-CHI). Si el código ya existe, se avanza a la
    /// siguiente letra que le sigue en el nombre ("Pasas" → EXT-PAS, si
    /// existe → EXT-PAAS...) hasta encontrar uno libre.
    /// Así nunca hay duplicados y el código siempre "se parece" al nombre.
    ///
    /// El código definitivo lo calcula el SERVIDOR al guardar; en el
    /// formulario el campo se muestra de solo lectura.
    /// </summary>
    public static class GeneradorCodigos
    {
        /// <summary>
        /// Devuelve el primer código libre con el prefijo indicado formado
        /// con letras del nombre. Devuelve cadena vacía si el nombre no
        /// tiene letras o si ya existen todas las combinaciones posibles.
        /// </summary>
        /// <param name="prefijo">Prefijo del tipo: HEL-, CON- o EXT-.</param>
        /// <param name="nombre">Nombre o descripción de la entidad.</param>
        /// <param name="longitud">Tamaño de la parte alfabética (3).</param>
        /// <param name="existe">Función que indica si un código ya está en uso.</param>
        public static string DesdeNombre(string prefijo, string nombre, int longitud, Func<string, bool> existe)
        {
            if (longitud < 1)
            {
                throw new ArgumentOutOfRangeException("longitud");
            }
            if (existe == null)
            {
                throw new ArgumentNullException("existe");
            }

            string letras = SoloLetras(nombre);
            if (letras.Length == 0)
            {
                return "";
            }
            // Nombres más cortos que el código se rellenan con X (ej.: "Ki" → KIX).
            var ajustado = new StringBuilder(letras);
            while (ajustado.Length < longitud)
            {
                ajustado.Append('X');
            }
            letras = ajustado.ToString();

            return Prefijado(prefijo, PrimeraCombinacionLibre(letras, longitud, existe));
        }

        /// <summary>Une el prefijo con la parte alfabética (HEL-CHI).</summary>
        private static string Prefijado(string prefijo, string alfabetico)
        {
            return alfabetico.Length == 0 ? "" : prefijo + alfabetico;
        }

        /// <summary>
        /// Recorre las combinaciones de letras en orden lexicográfico de
        /// índices crecientes: la primera combinación son las primeras
        /// letras del nombre y las siguientes van "corriendo" la última
        /// letra hacia adelante (la siguiente letra que le sigue).
        /// </summary>
        private static string PrimeraCombinacionLibre(
            string letras, int longitud, Func<string, bool> existe)
        {
            if (letras.Length < longitud)
            {
                return "";
            }

            int[] indices = new int[longitud];
            for (int i = 0; i < longitud; i++)
            {
                indices[i] = i;
            }

            while (true)
            {
                var candidato = new StringBuilder(longitud);
                for (int i = 0; i < longitud; i++)
                {
                    candidato.Append(letras[indices[i]]);
                }
                string codigo = candidato.ToString();
                if (!existe(codigo))
                {
                    return codigo;
                }

                // Siguiente combinación de índices crecientes: (0,1,2) →
                // (0,1,3) → ... → (0,2,3) → ... hasta agotar.
                int posicion = longitud - 1;
                while (posicion >= 0
                       && indices[posicion] == letras.Length - longitud + posicion)
                {
                    posicion--;
                }
                if (posicion < 0)
                {
                    return ""; // Ya no quedan combinaciones por probar.
                }
                indices[posicion]++;
                for (int i = posicion + 1; i < longitud; i++)
                {
                    indices[i] = indices[i - 1] + 1;
                }
            }
        }

        /// <summary>
        /// Deja solo letras A-Z en mayúsculas: quita acentos y eñes
        /// (Á→A, Ñ→N, Ü→U...) y descarta números, espacios y símbolos.
        /// </summary>
        public static string SoloLetras(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
            {
                return "";
            }
            string formaDescompuesta = nombre.Trim().ToUpperInvariant()
                .Normalize(NormalizationForm.FormD);
            var letras = new StringBuilder(formaDescompuesta.Length);
            foreach (char caracter in formaDescompuesta)
            {
                if (caracter >= 'A' && caracter <= 'Z')
                {
                    letras.Append(caracter);
                }
                // Las letras con tilde se descomponen en "letra base + marca";
                // la letra base ya es A-Z y la marca se descarta.
            }
            return letras.ToString();
        }
    }
}
