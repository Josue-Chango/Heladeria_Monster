using System;
using System.Text;

namespace WebMonster.Models
{
    /// <summary>
    /// Genera el usuario de acceso de una cuenta nueva a partir de los datos
    /// del cliente: las dos primeras letras del nombre seguidas del apellido
    /// (sin espacios, sin acentos, en minúsculas). Ejemplo: Juan Calero →
    /// "jucalero". Si el usuario ya existe se incrementa con un número:
    /// "jucalero2", "jucalero3"... hasta encontrar uno libre.
    /// </summary>
    public static class GeneradorUsuario
    {
        /// <summary>
        /// Devuelve el primer usuario disponible. La función <paramref name="existe"/>
        /// indica si un usuario ya está en uso.
        /// </summary>
        public static string Generar(string nombre, string apellido, Func<string, bool> existe)
        {
            if (existe == null)
            {
                throw new ArgumentNullException("existe");
            }

            string baseUsuario = Normalizar(nombre, 2) + SoloLetras(apellido);
            if (baseUsuario.Length == 0)
            {
                return "";
            }

            if (!existe(baseUsuario))
            {
                return baseUsuario;
            }

            for (int numero = 2; numero < 1000; numero++)
            {
                string candidato = baseUsuario + numero;
                if (!existe(candidato))
                {
                    return candidato;
                }
            }
            return "";
        }

        /// <summary>Primeras letras del nombre, en minúsculas y sin acentos.</summary>
        private static string Normalizar(string texto, int letras)
        {
            string solo = SoloLetras(texto);
            if (solo.Length == 0)
            {
                return "";
            }
            return solo.Length <= letras ? solo : solo.Substring(0, letras);
        }

        /// <summary>
        /// Deja solo letras A-Z en mayúsculas (luego se pasan a minúsculas):
        /// quita acentos y eñes (Á→A, Ñ→N...) y descarta números, espacios
        /// y símbolos.
        /// </summary>
        private static string SoloLetras(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return "";
            }
            string formaDescompuesta = texto.Trim().ToUpperInvariant()
                .Normalize(NormalizationForm.FormD);
            var letras = new StringBuilder(formaDescompuesta.Length);
            foreach (char caracter in formaDescompuesta)
            {
                if (caracter >= 'A' && caracter <= 'Z')
                {
                    letras.Append(caracter);
                }
            }
            return letras.ToString().ToLowerInvariant();
        }
    }
}
