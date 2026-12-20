/*
 * Validaciones del inicio de sesión (CU-001.02, CU-001 A4): los campos
 * deben estar presentes y dentro de la longitud permitida antes de enviar.
 */
function validarLogin() {
    "use strict";
    var usuario = document.getElementById("identificacion");
    var password = document.getElementById("password");
    if (!usuario || !password) { return true; }
    if (usuario.value.trim().length === 0) {
        usuario.focus();
        return false;
    }
    if (usuario.value.trim().length > 50) {
        alert("El usuario admite hasta 50 caracteres.");
        return false;
    }
    if (password.value.length === 0) {
        password.focus();
        return false;
    }
    if (password.value.length > 64) {
        alert("La contraseña admite hasta 64 caracteres.");
        return false;
    }
    return true;
}
