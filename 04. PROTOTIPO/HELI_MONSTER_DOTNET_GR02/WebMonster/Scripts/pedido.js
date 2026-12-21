/*
 * Comportamiento del formulario de registro de pedidos con CARRITO:
 * 1) Combobox de helado/cono con vista previa de la imagen y precio.
 * 2) Precio del combo en vivo (helado + cono + extras marcados).
 * 3) Extras como casillas independientes con resaltado.
 * 4) Validación de la cantidad antes de agregar al carrito.
 * 5) Confirmación protegida: valida los datos de facturación y evita
 *    el doble clic durante el envío.
 */
(function () {
    "use strict";

    var comboHelado = document.getElementById("cmbHelado");
    var comboCono = document.getElementById("cmbCono");
    var imagenHelado = document.getElementById("imgHelado");
    var imagenCono = document.getElementById("imgCono");
    var nombreHelado = document.getElementById("lblHelado");
    var nombreCono = document.getElementById("lblCono");
    var etiquetaPrecio = document.getElementById("lblPrecioCombo");
    var campoCantidad = document.getElementById("txtCantidad");
    var botonAgregar = document.getElementById("btnAgregar");
    var mensajeCliente = document.getElementById("mensajeCliente");

    function decimal(texto) {
        var valor = parseFloat(texto);
        return isNaN(valor) ? 0 : valor;
    }

    function formatear(valor) {
        return "$ " + valor.toFixed(2);
    }

    /* ---------- 1) Combobox con imagen ---------- */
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

    /* ---------- 2) Precio del combo en vivo ---------- */
    function precioCombo() {
        var precio = 0;
        if (comboHelado && comboHelado.value) {
            precio += decimal(comboHelado.options[comboHelado.selectedIndex].dataset.precio);
        }
        if (comboCono && comboCono.value) {
            precio += decimal(comboCono.options[comboCono.selectedIndex].dataset.precio);
        }
        document.querySelectorAll(".extra-item input[type=\"checkbox\"]").forEach(function (casilla) {
            if (casilla.checked) {
                precio += decimal(casilla.dataset.precio || casilla.getAttribute("data-precio") || 0);
            }
        });
        return precio;
    }

    function refrescarPrecio() {
        var hayCombo = comboHelado && comboHelado.value && comboCono && comboCono.value;
        if (etiquetaPrecio) {
            etiquetaPrecio.textContent = hayCombo ? formatear(precioCombo()) : "—";
        }
    }

    document.querySelectorAll(".extra-item input[type=\"checkbox\"]").forEach(function (casilla) {
        var rutaPrecio = casilla.closest(".extra-item").querySelector(".precio-extra");
        if (rutaPrecio) {
            casilla.dataset.precio = parseFloat(rutaPrecio.textContent.replace(/[^0-9.]/g, "")) || 0;
        }
        var refrescar = function () {
            casilla.closest(".extra-item").classList.toggle("marcado", casilla.checked);
            refrescarPrecio();
        };
        casilla.addEventListener("change", refrescar);
        refrescar();
    });

    if (comboHelado) comboHelado.addEventListener("change", refrescarPrecio);
    if (comboCono) comboCono.addEventListener("change", refrescarPrecio);
    refrescarPrecio();

    function mostrarMensaje(texto, esError) {
        if (!mensajeCliente) return;
        mensajeCliente.textContent = texto;
        mensajeCliente.className = texto
            ? (esError ? "alerta-error" : "alerta-exito")
            : "oculto";
    }

    /* ---------- 3) Agregar al carrito: validación inmediata ---------- */
    var formAgregar = document.getElementById("formPedido");
    if (formAgregar) {
        formAgregar.addEventListener("submit", function () {
            var errores = [];
            if (!comboHelado || !comboHelado.value) {
                errores.push("Seleccione un sabor de helado.");
            }
            if (!comboCono || !comboCono.value) {
                errores.push("Seleccione un sabor de cono.");
            }
            var cantidad = campoCantidad ? parseInt(campoCantidad.value, 10) : 1;
            if (isNaN(cantidad) || cantidad < 1 || cantidad > 99) {
                errores.push("La cantidad debe estar entre 1 y 99.");
            }
            if (errores.length > 0) {
                mostrarMensaje(errores.join(" "), true);
                return false;
            }
            if (botonAgregar) {
                botonAgregar.disabled = true;
                botonAgregar.textContent = "Agregando...";
            }
            return true;
        });
    }

    /* ---------- 4) Confirmación: datos de facturación ---------- */
    function esDocumentoValido(documento) {
        if (documento.length === 0) return true; // opcional: Consumidor Final
        if (/^[0-9]+$/.test(documento)) {
            return documento.length === 10 && documento !== "0000000000";
        }
        return /^[A-Za-z0-9]{5,20}$/.test(documento);
    }

    var formConfirmar = document.getElementById("formConfirmar");
    if (formConfirmar) {
        formConfirmar.addEventListener("submit", function () {
            var errores = [];
            var nombre = document.getElementById("txtNombre");
            var apellido = document.getElementById("txtApellido");
            var correo = document.getElementById("txtCorreo");
            var documento = document.getElementById("txtCedula");

            if (nombre && nombre.value.trim().length < 2) {
                errores.push("El nombre es obligatorio (2 a 60 caracteres).");
            }
            if (apellido && apellido.value.trim().length < 2) {
                errores.push("El apellido es obligatorio (2 a 60 caracteres).");
            }
            if (correo && !/^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$/.test(correo.value.trim())) {
                errores.push("Ingrese un correo electrónico válido.");
            }
            if (documento && !esDocumentoValido(documento.value.trim())) {
                errores.push("El documento debe ser una cédula de 10 dígitos o un pasaporte válido.");
            }

            if (errores.length > 0) {
                mostrarMensaje(errores.join(" "), true);
                return false;
            }

            var botonConfirmar = document.getElementById("btnConfirmar");
            if (botonConfirmar) {
                botonConfirmar.disabled = true;
                botonConfirmar.textContent = "Confirmando...";
            }
            return true;
        });
    }
})();