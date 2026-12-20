/*
 * Comportamiento del Tab Page del mantenimiento de clientes:
 * 1) Cambio de pestañas (menú vertical de píldoras).
 * 2) Previsualización de la foto del marco al elegir el archivo.
 */
(function () {
    "use strict";

    /* ---------- 1) Pestañas ---------- */
    var pildoras = document.querySelectorAll(".tp-pill");
    function activarPestana(pildora) {
        pildoras.forEach(function (otra) { otra.classList.remove("tp-activa"); });
        document.querySelectorAll(".tp-panel").forEach(function (panel) {
            panel.classList.remove("tp-activa");
        });
        pildora.classList.add("tp-activa");
        var panel = document.getElementById(pildora.dataset.panel);
        if (panel) panel.classList.add("tp-activa");
    }
    pildoras.forEach(function (pildora) {
        pildora.addEventListener("click", function () { activarPestana(pildora); });
    });

    /* ---------- 2) Previsualización de la fotografía ---------- */
    var entradaFoto = document.getElementById("fotoPerfilInput");
    if (entradaFoto) {
        entradaFoto.addEventListener("change", function () {
            var imagen = document.getElementById("fotoPerfilImg");
            var marcador = document.getElementById("fotoPerfilSf");
            if (!entradaFoto.files || !entradaFoto.files[0]) return;
            var lector = new FileReader();
            lector.onload = function (evento) {
                if (imagen) {
                    imagen.src = evento.target.result;
                    imagen.style.display = "inline-block";
                }
                if (marcador) marcador.style.display = "none";
            };
            lector.readAsDataURL(entradaFoto.files[0]);
        });
    }
})();
