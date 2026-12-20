using System;
using System.IO;
using System.Web;

namespace WebMonster.Models
{
    /// <summary>
    /// Validación y almacenamiento de las fotografías de perfil de los
    /// clientes (resources/fotos_clientes). Comprueba extensión, tamaño
    /// máximo y contenido real de imagen (magic bytes), y guarda el archivo
    /// con un nombre seguro generado por el servidor.
    /// </summary>
    public static class GuardadorFotos
    {
        public const int MaxBytes = 5 * 1024 * 1024;

        /// <summary>
        /// Valida y guarda la fotografía. Devuelve true y la ruta relativa
        /// (fotos_clientes/xxx.ext), o false y el mensaje de rechazo.
        /// </summary>
        public static bool Guardar(HttpPostedFileBase archivo, HttpContextBase contexto,
            out string rutaRelativa, out string error)
        {
            rutaRelativa = null;
            error = null;
            if (archivo == null || archivo.ContentLength == 0)
            {
                return true; // opcional
            }

            string nombre = Path.GetFileName(archivo.FileName ?? "");
            string extension = (Path.GetExtension(nombre) ?? "").ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png" && extension != ".webp")
            {
                error = "La fotografía debe ser JPG, PNG o WEBP.";
                return false;
            }
            if (archivo.ContentLength > MaxBytes)
            {
                error = "La fotografía supera el tamaño máximo de 5 MB.";
                return false;
            }

            byte[] bytes;
            using (var memoria = new MemoryStream())
            {
                archivo.InputStream.Position = 0;
                archivo.InputStream.CopyTo(memoria);
                bytes = memoria.ToArray();
            }
            if (TipoDeImagen(bytes) == null)
            {
                error = "El archivo no contiene una imagen válida.";
                return false;
            }

            try
            {
                string carpeta = contexto.Server.MapPath("~/resources/fotos_clientes");
                Directory.CreateDirectory(carpeta);
                string nombreArchivo = "FOTO_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + extension;
                string destino = Path.Combine(carpeta, nombreArchivo);
                while (System.IO.File.Exists(destino))
                {
                    nombreArchivo = "FOTO_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_2" + extension;
                    destino = Path.Combine(carpeta, nombreArchivo);
                }
                System.IO.File.WriteAllBytes(destino, bytes);
                rutaRelativa = "fotos_clientes/" + nombreArchivo;
                return true;
            }
            catch (Exception)
            {
                error = "No fue posible guardar la fotografía. Intente nuevamente.";
                return false;
            }
        }

        /// <summary>Firma (magic bytes) del contenido real de la imagen.</summary>
        private static string TipoDeImagen(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 12)
            {
                return null;
            }
            if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            {
                return "image/jpeg";
            }
            if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            {
                return "image/png";
            }
            bool riff = bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46;
            bool webp = bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50;
            return riff && webp ? "image/webp" : null;
        }
    }
}
