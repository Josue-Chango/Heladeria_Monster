using System;
using System.Security.Cryptography;

namespace WebMonster.Models
{
    /// <summary>
    /// Hash de contraseñas con PBKDF2 (RFC 2898) y sal aleatoria por cuenta
    /// (RNF-SEG-011). El formato almacenado en HECUE_HASH es:
    ///
    ///     PBKDF2$iteraciones$salt_base64$hash_base64
    ///
    /// Así la verificación puede comparar en tiempo constante sin almacenar
    /// la contraseña en texto claro y sin necesidad de columnas adicionales.
    /// </summary>
    public static class HashContrasena
    {
        private const int Iteraciones = 100000;
        private const int BytesSal = 16;
        private const int BytesHash = 32;
        private const string Prefijo = "PBKDF2";

        /// <summary>Genera el hash de una contraseña nueva.</summary>
        public static string Calcular(string contrasena)
        {
            byte[] sal = new byte[BytesSal];
            using (var generador = new RNGCryptoServiceProvider())
            {
                generador.GetBytes(sal);
            }
            byte[] hash;
            using (var derivador = new Rfc2898DeriveBytes(contrasena ?? "", sal, Iteraciones))
            {
                hash = derivador.GetBytes(BytesHash);
            }
            return Prefijo + "$" + Iteraciones + "$"
                + Convert.ToBase64String(sal) + "$" + Convert.ToBase64String(hash);
        }

        /// <summary>
        /// Verifica una contraseña contra el hash almacenado. Devuelve true
        /// solo si el formato y el hash coinciden.
        /// </summary>
        public static bool Verificar(string contrasena, string almacenado)
        {
            if (string.IsNullOrEmpty(contrasena) || string.IsNullOrEmpty(almacenado))
            {
                return false;
            }

            string[] partes = almacenado.Split('$');
            if (partes.Length != 4 || partes[0] != Prefijo)
            {
                return false;
            }

            int iteraciones;
            if (!int.TryParse(partes[1], out iteraciones) || iteraciones <= 0)
            {
                return false;
            }

            byte[] sal, hashAlmacenado;
            try
            {
                sal = Convert.FromBase64String(partes[2]);
                hashAlmacenado = Convert.FromBase64String(partes[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] hashCalculado;
            using (var derivador = new Rfc2898DeriveBytes(contrasena, sal, iteraciones))
            {
                hashCalculado = derivador.GetBytes(BytesHash);
            }

            return CompararFijo(hashAlmacenado, hashCalculado);
        }

        /// <summary>Comparación en tiempo constante para evitar ataques de temporización.</summary>
        private static bool CompararFijo(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }
            int diferencia = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diferencia |= a[i] ^ b[i];
            }
            return diferencia == 0;
        }
    }
}
