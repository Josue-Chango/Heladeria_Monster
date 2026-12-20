/*
 * Comportamiento del formulario index de pedidos (RF-HEL-001 a RF-HEL-024):
 * 1) Validación inmediata de los datos del cliente (CU-002.04, MSG-001 a MSG-003).
 * 2) Combobox de helado/cono con vista previa de la imagen (CU-004, RN-004).
 * 3) Extras como casillas independientes con resaltado (CU-005, RN-003/RN-005).
 * 4) Previsualización de la fotografía de perfil (RF-HEL-009).
 * 5) El envío solo ocurre con helado y cono seleccionados (RN-024) y el botón
 *    se deshabilita durante el envío contra el doble clic (RF-HEL-022).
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

    /* ---------- 1) Datos del cliente ---------- */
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
        var cedula = document.getElementById("txtCedula");
        var errores = [];

        campoValido(nombre, function () { return nombre.value.trim().length >= 2; })
            || errores.push("El nombre es obligatorio (2 a 60 caracteres) (MSG-001).");
        campoValido(apellido, function () { return apellido.value.trim().length >= 2; })
            || errores.push("El apellido es obligatorio (2 a 60 caracteres) (MSG-001).");
        campoValido(correo, function () {
            return /^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$/.test(correo.value.trim());
        }) || errores.push("Ingrese un correo electrónico válido (MSG-002).");
        campoValido(cedula, function () { return /^[1-9][0-9]{9}$/.test(cedula.value.trim()); })
            || errores.push("La cédula debe tener 10 dígitos numéricos (MSG-003).");

        return errores;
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

    /* ---------- 4) Previsualización de la fotografía ---------- */
    var entradaFoto = document.getElementById("fotoPerfilInput");
    if (entradaFoto) {
        entradaFoto.addEventListener("change", function () {
            var imagen = document.getElementById("fotoPerfilImg");
            var marcador = document.getElementById("fotoPerfilSf");
            if (!entradaFoto.files || !entradaFoto.files[0]) return;

            var archivo = entradaFoto.files[0];
            var maxBytes = 5 * 1024 * 1024;
            if (archivo.size > maxBytes) {
                mostrarMensaje("La imagen supera el tamaño máximo de 5 MB (MSG-006).", true);
                entradaFoto.value = "";
                return;
            }
            var lector = new FileReader();
            lector.onload = function (evento) {
                if (imagen) {
                    imagen.src = evento.target.result;
                    imagen.style.display = "inline-block";
                    imagen.style.visibility = "visible";
                }
                if (marcador) marcador.style.display = "none";
                mostrarMensaje("", false);
            };
            lector.readAsDataURL(archivo);
        });
    }

    function mostrarMensaje(texto, esError) {
        if (!mensajeCliente) return;
        mensajeCliente.textContent = texto;
        mensajeCliente.className = texto
            ? (esError ? "alerta-error" : "alerta-exito")
            : "oculto";
        if (texto) mensajeCliente.classList.add("en-formulario");
    }

    /* ---------- 5) Envío protegido ---------- */
    formulario.addEventListener("submit", function () {
        var errores = validarCliente();
        if (!comboHelado || !comboHelado.value) {
            errores.push("Seleccione un sabor de helado (MSG-004).");
        }
        if (!comboCono || !comboCono.value) {
            errores.push("Seleccione un sabor de cono (MSG-005).");
        }
        if (errores.length > 0) {
            mostrarMensaje(errores.join(" "), true);
            return false; // RN-024: no se envía sin helado y cono.
        }
        if (botonConfirmar) {
            botonConfirmar.disabled = true;
            botonConfirmar.textContent = "Confirmando...";
        }
        return true;
    });
})();
