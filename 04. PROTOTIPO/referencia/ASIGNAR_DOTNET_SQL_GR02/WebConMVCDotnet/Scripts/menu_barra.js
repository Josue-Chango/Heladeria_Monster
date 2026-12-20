/*
    Menú Dinámico: comportamiento de la barra de navegación.
    Port del menu_barra.js del aplicativo Java: los desplegables se abren al
    hacer clic (compatible con táctil) y se cierran al hacer clic fuera o con
    la tecla Escape.
    Author     : josue
*/
(function () {
    "use strict";

    function cerrarTodos(excepto) {
        document.querySelectorAll(".menu-sistema.abierto").forEach(function (item) {
            if (item !== excepto) {
                item.classList.remove("abierto");
            }
        });
    }

    function iniciar() {
        var barras = document.querySelectorAll(".menu-dinamico");
        if (!barras.length) return;

        barras.forEach(function (barra) {
            barra.querySelectorAll(".menu-desplegable").forEach(function (boton) {
                boton.addEventListener("click", function (evento) {
                    evento.stopPropagation();
                    var sistema = boton.closest(".menu-sistema");
                    cerrarTodos(sistema);
                    sistema.classList.toggle("abierto");
                });
            });
        });

        document.addEventListener("click", function () {
            cerrarTodos(null);
        });

        document.addEventListener("keydown", function (evento) {
            if (evento.key === "Escape") {
                cerrarTodos(null);
            }
        });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", iniciar);
    } else {
        iniciar();
    }
})();
