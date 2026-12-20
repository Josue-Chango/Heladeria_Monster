/*
 * Desplegables de la barra del Menú Dinámico: al hacer clic en una pestaña
 * se abre su lista de opciones; clic fuera cierra todas.
 */
(function () {
    "use strict";

    var barra = document.querySelector(".menu-dinamico");
    if (!barra) return;

    barra.querySelectorAll(".menu-desplegable").forEach(function (boton) {
        boton.addEventListener("click", function (evento) {
            evento.stopPropagation();
            var sistema = boton.parentElement;
            var estabaAbierto = sistema.classList.contains("menu-abierto");
            barra.querySelectorAll(".menu-sistema.menu-abierto")
                .forEach(function (otro) { otro.classList.remove("menu-abierto"); });
            if (!estabaAbierto) sistema.classList.add("menu-abierto");
        });
    });

    document.addEventListener("click", function () {
        barra.querySelectorAll(".menu-sistema.menu-abierto")
            .forEach(function (sistema) { sistema.classList.remove("menu-abierto"); });
    });

    document.addEventListener("keydown", function (evento) {
        if (evento.key === "Escape") {
            barra.querySelectorAll(".menu-sistema.menu-abierto")
                .forEach(function (sistema) { sistema.classList.remove("menu-abierto"); });
        }
    });
})();
