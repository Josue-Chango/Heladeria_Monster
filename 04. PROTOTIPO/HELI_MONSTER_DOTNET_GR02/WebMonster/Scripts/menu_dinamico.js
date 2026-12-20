/*
 * Pantalla «Agregar opciones a perfil» del Menú Dinámico (opción 009):
 * carga el árbol Sistema -> Opción por AJAX, dibuja un acordeón por
 * sistema con interruptores por opción y guarda los cambios con el token
 * anti-falsificación (ValidateAntiForgeryToken) generado por
 * @Html.AntiForgeryToken() en la vista.
 */
(function () {
    "use strict";

    var contenedor = document.getElementById("arbolOpciones");
    if (!contenedor) return;

    var urlArbol = contenedor.dataset.urlArbol;
    var urlGuardar = contenedor.dataset.urlGuardar;
    var comboPerfil = document.getElementById("cmbPerfil");
    var botonGuardar = document.getElementById("btnGuardar");
    var mensaje = document.getElementById("mensajeEstado");

    var TOKEN = obtenerToken();
    if (!TOKEN) {
        mostrarEstado("No se encontró el token de protección; no se puede guardar.", "error");
    }

    function obtenerToken() {
        var campo = document.querySelector('input[name="__RequestVerificationToken"]');
        return campo ? campo.value : null;
    }

    function mostrarEstado(texto, tipo) {
        if (!mensaje) return;
        mensaje.textContent = texto;
        mensaje.className = tipo === "error" ? "error" : "exito";
    }

    function acordeon(sistema) {
        var panel = document.createElement("div");
        panel.className = "acordeon";

        var boton = document.createElement("button");
        boton.type = "button";
        boton.className = "cabecera-sistema";
        boton.innerHTML = "<span>" + escapar(sistema.nombre) +
            "</span><span class=\"menu-flecha\">&#9654;</span>";

        var cuerpo = document.createElement("div");
        cuerpo.className = "cuerpo-sistema oculto";

        boton.addEventListener("click", function () {
            var cerrado = cuerpo.classList.contains("oculto");
            document.querySelectorAll(".acordeon .cuerpo-sistema").forEach(function (otro) {
                otro.classList.add("oculto");
            });
            document.querySelectorAll(".cabecera-sistema .menu-flecha").forEach(function (f) {
                f.innerHTML = "&#9654;";
            });
            if (cerrado) {
                cuerpo.classList.remove("oculto");
                boton.querySelector(".menu-flecha").innerHTML = "&#9660;";
            }
        });

        (sistema.opciones || []).forEach(function (opcion) {
            var fila = document.createElement("div");
            fila.className = "opcion-interruptor";

            var etiqueta = document.createElement("label");
            etiqueta.className = "nombre-opcion";
            etiqueta.innerHTML = escapar(opcion.nombre) +
                " <span class=\"codigo-opcion\">" + escapar(opcion.codigo) + "</span>";

            var interruptor = document.createElement("label");
            interruptor.className = "interruptor";
            var casilla = document.createElement("input");
            casilla.type = "checkbox";
            casilla.checked = !!opcion.asignado;
            casilla.dataset.codigo = opcion.codigo;
            var deslizador = document.createElement("span");
            deslizador.className = "deslizador";
            interruptor.appendChild(casilla);
            interruptor.appendChild(deslizador);

            fila.appendChild(etiqueta);
            fila.appendChild(interruptor);
            cuerpo.appendChild(fila);
        });

        panel.appendChild(boton);
        panel.appendChild(cuerpo);
        return panel;
    }

    function escapar(texto) {
        var div = document.createElement("div");
        div.appendChild(document.createTextNode(texto == null ? "" : String(texto)));
        return div.innerHTML;
    }

    function cargarArbol(perfil) {
        contenedor.innerHTML = "<p class=\"texto-modulo\">Cargando opciones...</p>";
        fetch(urlArbol + "?idPerfil=" + encodeURIComponent(perfil), { credentials: "same-origin" })
            .then(function (respuesta) {
                if (!respuesta.ok) { throw new Error("sin datos"); }
                return respuesta.json();
            })
            .then(function (datos) {
                contenedor.innerHTML = "";
                if (!datos || datos.length === 0) {
                    contenedor.innerHTML = "<p class=\"texto-modulo\">No hay opciones registradas.</p>";
                    return;
                }
                datos.forEach(function (sistema) {
                    contenedor.appendChild(acordeon(sistema));
                });
                // Abrir el primer acordeón por comodidad.
                var primero = contenedor.querySelector(".acordeon .cabecera-sistema");
                if (primero) primero.click();
            })
            .catch(function () {
                contenedor.innerHTML = "<p class=\"texto-modulo\">No se pudieron cargar las opciones. "
                    + "Revise SQL Server y las tablas de Seguridad.</p>";
            });
    }

    if (comboPerfil) {
        comboPerfil.addEventListener("change", function () {
            if (comboPerfil.value) {
                cargarArbol(comboPerfil.value);
            } else {
                contenedor.innerHTML = "<p class=\"texto-modulo\">Seleccione un perfil para cargar sus opciones.</p>";
            }
        });
    }

    if (botonGuardar) {
        botonGuardar.addEventListener("click", function () {
            if (!comboPerfil || !comboPerfil.value) {
                mostrarEstado("Seleccione un perfil.", "error");
                return;
            }
            var marcados = [];
            contenedor.querySelectorAll(".cuerpo-sistema input[type=\"checkbox\"]:checked")
                .forEach(function (casilla) { marcados.push(casilla.dataset.codigo); });

            botonGuardar.disabled = true;
            var cuerpo = new URLSearchParams();
            cuerpo.append("idPerfil", comboPerfil.value);
            cuerpo.append("codigos", marcados.join(","));
            cuerpo.append("__RequestVerificationToken", TOKEN);

            fetch(urlGuardar, {
                method: "POST",
                credentials: "same-origin",
                headers: { "Content-Type": "application/x-www-form-urlencoded" },
                body: cuerpo.toString()
            })
                .then(function (respuesta) { return respuesta.json(); })
                .then(function (datos) {
                    botonGuardar.disabled = false;
                    mostrarEstado(datos.message || (datos.success
                        ? "Permisos guardados."
                        : "No se pudieron guardar los permisos."),
                        datos.success ? "exito" : "error");
                })
                .catch(function () {
                    botonGuardar.disabled = false;
                    mostrarEstado("No se pudieron guardar los cambios. Revise SQL Server.", "error");
                });
        });
    }
})();
