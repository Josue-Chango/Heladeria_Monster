using System;
using System.Text;

namespace WebConMVCDotnet.Models
{
    /// <summary>
    /// Generación del USUARIO de acceso por defecto de una cuenta.
    ///
    /// Port del GeneradorLogin.java del aplicativo Java. Regla: la primera
    /// letra de cada una de las primeras dos palabras de los nombres + el
    /// primer apellido completo, en minúsculas y sin tildes (Ñ → N). Ejemplos:
    ///
    ///   «Adonny Mateo» / «Calero Arguello»  -> amcalero
    ///   «Josue» / «Chango»                  -> jchango
    ///   «Maria Jose» / «Chango»             -> mjchango
    ///
    /// Si el usuario ya existe se agrega un contador: amcalero2, amcalero3...
    /// (el contador lo aplica CuentaRepository al buscar el primer usuario
    /// libre).
    /// </summary>
    public static class GeneradorLogin
    {
        /// <summary>
        /// Arma la base del usuario de acceso: iniciales de las dos primeras
        /// palabras de los nombres + primer apellido completo, en minúsculas.
        /// </summary>
        public static string Base(string nombres, string apellidos)
        {
            var baseLogin = new StringBuilder();

            // Primera letra de las primeras dos palabras de los nombres.
            string[] palabrasNombre = Palabras(nombres);
            for (int i = 0; i < palabrasNombre.Length && i < 2; i++)
            {
                string letras = GeneradorCodigos.SoloLetras(palabrasNombre[i]).ToLowerInvariant();
                if (letras.Length > 0)
                {
                    baseLogin.Append(letras[0]);
                }
            }

            // Primer apellido completo.
            string[] palabrasApellido = Palabras(apellidos);
            if (palabrasApellido.Length > 0)
            {
                baseLogin.Append(
                    GeneradorCodigos.SoloLetras(palabrasApellido[0]).ToLowerInvariant());
            }

            // Si por nombres solos no hay letras, se rellena con 'x'.
            while (baseLogin.Length < 2)
            {
                baseLogin.Append('x');
            }
            return baseLogin.ToString();
        }

        /// <summary>Separa un texto en palabras (por espacios).</summary>
        private static string[] Palabras(string texto)
        {
            return string.IsNullOrWhiteSpace(texto)
                ? new string[0]
                : texto.Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
