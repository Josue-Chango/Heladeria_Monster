/*
 * Pantalla «Opciones de perfil» (Seguridad): carga las opciones por AJAX y
 * las dibuja como un TREEVIEW de tres categorías (Administración de tablas,
 * Procesos y Reportes; las opciones sueltas van en «General») con
 * interruptores por opción. Guarda los cambios con el token
 * anti-falsificación (ValidateAntiForgeryToken) de la vista.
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

    // Categorías del árbol en el orden en que deben aparecer.
    var CATEGORIAS = [
        { clave: "General", nombre: "General" },
        { clave: "Administración de tablas básicas", nombre: "Administración de tablas" },
        { clave: "Procesos", nombre: "Procesos" },
        { clave: "Reportes", nombre: "Reportes" }
    ];

    function obtenerToken() {
        var campo = document.querySelector('input[name="__RequestVerificationToken"]');
        return campo ? campo.value : null;
    }

    function mostrarEstado(texto, tipo) {
        if (!mensaje) return;
        mensaje.textContent = texto;
        mensaje.className = tipo === "error" ? "error" : "exito";
    }

    function escapar(texto) {
        var div = document.createElement("div");
        div.appendChild(document.createTextNode(texto == null ? "" : String(texto)));
        return div.innerHTML;
    }

    /* ---------- Treeview ---------- */
    function categoria(codigo, nombre, opciones, abierta) {
        var nodo = document.createElement("div");
        nodo.className = "tv-categoria" + (abierta ? " tv-abierta" : "");

        var cabecera = document.createElement("button");
        cabecera.type = "button";
        cabecera.className = "tv-cabecera";
        cabecera.innerHTML = "<span class=\"tv-flecha\">&#9654;</span> " + escapar(nombre) +
            " <span class=\"tv-contador\">" + opciones.length + "</span>";

        var cuerpo = document.createElement("div");
        cuerpo.className = "tv-cuerpo" + (abierta ? "" : " oculto");

        cabecera.addEventListener("click", function () {
            nodo.classList.toggle("tv-abierta");
            cuerpo.classList.toggle("oculto");
            cabecera.querySelector(".tv-flecha").innerHTML =
                cuerpo.classList.contains("oculto") ? "&#9654;" : "&#9660;";
        });

        (opciones || []).forEach(function (opcion) {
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

        nodo.appendChild(cabecera);
        nodo.appendChild(cuerpo);
        return nodo;
    }

    function construirArbol(sistemas) {
        contenedor.innerHTML = "";

        // Aplanar todas las opciones de todos los sistemas/pestañas.
        var porCategoria = {};
        CATEGORIAS.forEach(function (cat) { porCategoria[cat.clave] = []; });
        (sistemas || []).forEach(function (sistema) {
            (sistema.opciones || []).forEach(function (opcion) {
                var clave = porCategoria[opcion.seccion] ? opcion.seccion : "General";
                porCategoria[clave].push(opcion);
            });
        });

        CATEGORIAS.forEach(function (cat, indice) {
            if (porCategoria[cat.clave].length === 0) return;
            contenedor.appendChild(categoria(cat.clave, cat.nombre, porCategoria[cat.clave], indice === 1));
        });
    }

    function cargarArbol(perfil) {
        contenedor.innerHTML = "<p class=\"texto-modulo\">Cargando opciones...</p>";
        fetch(urlArbol + "?idPerfil=" + encodeURIComponent(perfil), { credentials: "same-origin" })
            .then(function (respuesta) {
                if (!respuesta.ok) { throw new Error("sin datos"); }
                return respuesta.json();
            })
            .then(function (datos) {
                if (!datos || datos.length === 0) {
                    contenedor.innerHTML = "<p class=\"texto-modulo\">No hay opciones registradas.</p>";
                    return;
                }
                construirArbol(datos);
            })
            .catch(function () {
                contenedor.innerHTML = "<p class=\"texto-modulo\">No se pudieron cargar las opciones. "
                    + "Revise la conexión con la base de datos.</p>";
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
            contenedor.querySelectorAll(".tv-cuerpo input[type=\"checkbox\"]:checked")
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
                    mostrarEstado("No se pudieron guardar los cambios. Revise la conexión.", "error");
                });
        });
    }
})();
