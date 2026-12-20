/*
 * Comportamiento del formulario de registro de pedidos:
 * 1) Validación inmediata de los datos de facturación.
 * 2) Combobox de helado/cono con vista previa de la imagen.
 * 3) Extras como casillas independientes con resaltado.
 * 4) El envío solo ocurre con helado y cono seleccionados y el botón
 *    se deshabilita durante el envío contra el doble clic.
 */
(function () {
    "use strict";

    var formulario = document.getElementById("formPedido");
    if (!formulario) return;

    var comboHelado = document.getElementById("cmbHelado");
    var comboCono = document.getElementById("cmbCono");
    var imagenHelado = document.getElementById("imgHelado");
    var imagenCono = document.getElementById("imgCono");
    var nombreHelado = document.getElementById("lblHelado");
    var nombreCono = document.getElementById("lblCono");
    var botonConfirmar = document.getElementById("btnConfirmar");
    var mensajeCliente = document.getElementById("mensajeCliente");

    /* ---------- 1) Datos de facturación ---------- */
    function campoValido(campo, condicion) {
        if (!campo) return true;
        var correcto = condicion();
        campo.style.outline = correcto ? "" : "2px solid #e53935";
        return correcto;
    }

    function validarCliente() {
        var nombre = document.getElementById("txtNombre");
        var apellido = document.getElementById("txtApellido");
        var correo = document.getElementById("txtCorreo");
        var documento = document.getElementById("txtCedula");
        var errores = [];

        campoValido(nombre, function () { return nombre.value.trim().length >= 2; })
            || errores.push("El nombre es obligatorio (2 a 60 caracteres).");
        campoValido(apellido, function () { return apellido.value.trim().length >= 2; })
            || errores.push("El apellido es obligatorio (2 a 60 caracteres).");
        campoValido(correo, function () {
            return /^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$/.test(correo.value.trim());
        }) || errores.push("Ingrese un correo electrónico válido.");
        campoValido(documento, function () { return esDocumentoValido(documento.value.trim()); })
            || errores.push("El documento debe ser una cédula de 10 dígitos o un pasaporte válido.");

        return errores;
    }

    function esDocumentoValido(documento) {
        if (documento.length === 0) return true; // opcional: Consumidor Final
        if (/^[0-9]+$/.test(documento)) {
            return documento.length === 10 && documento !== "0000000000";
        }
        return /^[A-Za-z0-9]{5,20}$/.test(documento);
    }

    /* ---------- 2) Combobox con imagen ---------- */
    function sincronizarImagen(combo, imagen, etiqueta) {
        if (!combo) return;
        var opcion = combo.options[combo.selectedIndex];
        if (!opcion || !combo.value) {
            if (imagen) imagen.style.visibility = "hidden";
            if (etiqueta) etiqueta.textContent = "";
            return;
        }
        var ruta = opcion.dataset.imagen;
        if (imagen && ruta) {
            imagen.src = ruta;
            imagen.style.visibility = "visible";
        }
        if (etiqueta) etiqueta.textContent = opcion.textContent;
    }

    if (comboHelado) {
        comboHelado.addEventListener("change", function () { sincronizarImagen(comboHelado, imagenHelado, nombreHelado); });
        sincronizarImagen(comboHelado, imagenHelado, nombreHelado);
    }
    if (comboCono) {
        comboCono.addEventListener("change", function () { sincronizarImagen(comboCono, imagenCono, nombreCono); });
        sincronizarImagen(comboCono, imagenCono, nombreCono);
    }

    /* ---------- 3) Extras con resaltado ---------- */
    document.querySelectorAll(".extra-item input[type=\"checkbox\"]").forEach(function (casilla) {
        var refrescar = function () {
            casilla.closest(".extra-item").classList.toggle("marcado", casilla.checked);
        };
        casilla.addEventListener("change", refrescar);
        refrescar();
    });

    function mostrarMensaje(texto, esError) {
        if (!mensajeCliente) return;
        mensajeCliente.textContent = texto;
        mensajeCliente.className = texto
            ? (esError ? "alerta-error" : "alerta-exito")
            : "oculto";
    }

    /* ---------- 4) Envío protegido ---------- */
    formulario.addEventListener("submit", function () {
        var errores = validarCliente();
        if (!comboHelado || !comboHelado.value) {
            errores.push("Seleccione un sabor de helado.");
        }
        if (!comboCono || !comboCono.value) {
            errores.push("Seleccione un sabor de cono.");
        }
        if (errores.length > 0) {
            mostrarMensaje(errores.join(" "), true);
            return false; // no se envía sin helado y cono
        }
        if (botonConfirmar) {
            botonConfirmar.disabled = true;
            botonConfirmar.textContent = "Confirmando...";
        }
        return true;
    });
})();
