// Validaciones del formulario de la Heladería Master Monster
document.addEventListener("DOMContentLoaded", function () {
    var form = document.getElementById("formularioPrincipal");

    if (!form) {
        return;
    }

    form.addEventListener("submit", function (event) {
        var nombre = document.getElementById("nombre").value.trim();
        var apellido = document.getElementById("apellido").value.trim();
        var correo = document.getElementById("correo").value.trim();
        var cedula = document.getElementById("cedula").value.trim();
        var foto = document.getElementById("foto");
        var helados = document.querySelectorAll("input[name='chckHelados']:checked");
        var cono = document.querySelector("input[name='radioCono']:checked");
        var formError = document.getElementById("formError");

        var mensajes = [];
        var soloLetras = /^[A-Za-zÁÉÍÓÚáéíóúÑñ\s]{2,}$/;
        var correoValido = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
        var cedulaValida = /^[0-9]{10}$/;

        if (!soloLetras.test(nombre)) {
            mensajes.push("El nombre solo debe tener letras (mínimo 2).");
        }

        if (!soloLetras.test(apellido)) {
            mensajes.push("El apellido solo debe tener letras (mínimo 2).");
        }

        if (!correoValido.test(correo)) {
            mensajes.push("Ingrese un correo electrónico válido.");
        }

        if (!cedulaValida.test(cedula)) {
            mensajes.push("La cédula debe tener exactamente 10 números.");
        }

        if (helados.length === 0) {
            mensajes.push("Seleccione al menos un sabor de helado.");
        }

        if (!cono) {
            mensajes.push("Seleccione un sabor de cono.");
        }

        if (foto.value) {
            var extension = foto.value.split(".").pop().toLowerCase();
            var permitidas = ["jpg", "jpeg", "png"];

            if (permitidas.indexOf(extension) === -1) {
                mensajes.push("La foto debe ser jpg, jpeg o png.");
            }
        }

        if (mensajes.length > 0) {
            event.preventDefault();
            formError.textContent = mensajes.join(" ");
        } else {
            formError.textContent = "";
        }
    });
});
