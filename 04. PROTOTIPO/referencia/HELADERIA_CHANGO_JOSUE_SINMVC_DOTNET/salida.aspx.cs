using System;
using System.IO;
using System.Web;

namespace HELADERIA_CHANGO_JOSUE_SINMVC_DOTNET
{
    public partial class salida : System.Web.UI.Page
    {
        // Datos que se muestran en la página de salida
        public string Nombre = "";
        public string Apellido = "";
        public string Correo = "";
        public string Cedula = "";
        public string Foto = "";
        public string Cono = "";
        public string[] Helados = new string[0];
        public string[] Extras = new string[0];

        protected void Page_Load(object sender, EventArgs e)
        {
            // Leer los datos enviados desde index.aspx
            Nombre = LeerCampo("txtNombre");
            Apellido = LeerCampo("txtApellido");
            Correo = LeerCampo("txtCorreo");
            Cedula = LeerCampo("txtCedula");
            Cono = LeerCampo("radioCono");

            Helados = Request.Form.GetValues("chckHelados") ?? new string[0];
            Extras = Request.Form.GetValues("chckExtras") ?? new string[0];

            // Guardar la foto de perfil en la carpeta resource/fotos
            Foto = GuardarFoto();
        }

        // Lee un campo del formulario y quita los espacios de los extremos
        private string LeerCampo(string nombreCampo)
        {
            string valor = Request.Form[nombreCampo];

            if (valor == null)
            {
                return "";
            }

            return valor.Trim();
        }

        // Guarda la imagen subida y devuelve su ruta
        private string GuardarFoto()
        {
            HttpPostedFile archivo = Request.Files["foto"];

            if (archivo == null || archivo.ContentLength == 0)
            {
                return "";
            }

            string extension = Path.GetExtension(archivo.FileName).ToLower();

            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                return "";
            }

            string carpeta = Server.MapPath("~/resource/fotos/");

            if (!Directory.Exists(carpeta))
            {
                Directory.CreateDirectory(carpeta);
            }

            string nombreArchivo = "perfil_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + extension;
            archivo.SaveAs(Path.Combine(carpeta, nombreArchivo));

            return "resource/fotos/" + nombreArchivo;
        }

        // Devuelve la imagen del sabor de helado seleccionado
        public string ImagenHelado(string nombre)
        {
            switch (nombre.ToLower())
            {
                case "chicle":
                    return "resource/sabores/chicle.jpg";
                case "menta":
                    return "resource/sabores/menta.jpg";
                case "vainilla":
                    return "resource/sabores/vainilla.jpg";
                case "almendras":
                    return "resource/sabores/almendras.jpg";
                default:
                    return "";
            }
        }

        // Devuelve la imagen del sabor de cono seleccionado
        public string ImagenCono(string nombre)
        {
            switch (nombre.ToLower())
            {
                case "vainilla":
                    return "resource/conos/vainilla.jpg";
                case "chocolate":
                    return "resource/conos/chocolate.jpg";
                case "mixto":
                    return "resource/conos/mixto.jpg";
                default:
                    return "";
            }
        }

        // Devuelve la imagen del extra seleccionado
        public string ImagenExtra(string nombre)
        {
            switch (nombre.ToLower())
            {
                case "queso":
                    return "resource/extras/queso.jpg";
                case "pasas":
                    return "resource/extras/pasas.jpg";
                case "grageas":
                    return "resource/extras/grageas.jpg";
                case "galletas":
                    return "resource/extras/galleta.jpg";
                default:
                    return "";
            }
        }
    }
}
