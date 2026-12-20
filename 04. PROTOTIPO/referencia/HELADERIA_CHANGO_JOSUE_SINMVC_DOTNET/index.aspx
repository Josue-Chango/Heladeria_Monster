<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="index.aspx.cs" Inherits="HELADERIA_CHANGO_JOSUE_SINMVC_DOTNET.index" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title>Heladería Master Monster</title>
    <link rel="stylesheet" href="css/style_JCH.css" />
</head>
<body>
    <header class="encabezado">
        <div class="bienvenida">¡BIENVENIDO SEAN A ÉSTE FORMULARIO!</div>
        <div class="titulo">Heladería Master Monster</div>
        <div class="texto">Seleccione sus datos y arme su pedido</div>
    </header>

    <main class="contenedor">
        <form id="formularioPrincipal" action="salida.aspx" method="post" enctype="multipart/form-data" novalidate>

            <!-- DATOS DEL USUARIO -->
            <section class="tarjeta">
                <h2>Datos del usuario</h2>

                <div class="campos">
                    <label for="nombre">Nombre:</label>
                    <input type="text" id="nombre" name="txtNombre" placeholder="Ingrese su nombre" autocomplete="given-name" />

                    <label for="apellido">Apellido:</label>
                    <input type="text" id="apellido" name="txtApellido" placeholder="Ingrese su apellido" autocomplete="family-name" />

                    <label for="correo">Correo electrónico:</label>
                    <input type="email" id="correo" name="txtCorreo" placeholder="ejemplo@correo.com" autocomplete="email" />

                    <label for="cedula">Cédula:</label>
                    <input type="text" id="cedula" name="txtCedula" placeholder="Ej: 1708856701" maxlength="10" inputmode="numeric" />

                    <label for="foto">Selecciona tu foto de perfil:</label>
                    <input type="file" id="foto" name="foto" accept=".jpg, .jpeg, .png" />
                </div>
            </section>

            <!-- SABORES DE HELADO -->
            <section class="tarjeta">
                <h2>Sabores de Helado</h2>

                <div class="opciones">
                    <label class="opcion">
                        <img src="resource/sabores/chicle.jpg" alt="Helado de chicle" />
                        <span class="opcion-texto">
                            <input type="checkbox" id="heladoChicle" name="chckHelados" value="Chicle" />
                            Chicle
                        </span>
                    </label>

                    <label class="opcion">
                        <img src="resource/sabores/menta.jpg" alt="Helado de menta" />
                        <span class="opcion-texto">
                            <input type="checkbox" id="heladoMenta" name="chckHelados" value="Menta" />
                            Menta
                        </span>
                    </label>

                    <label class="opcion">
                        <img src="resource/sabores/vainilla.jpg" alt="Helado de vainilla" />
                        <span class="opcion-texto">
                            <input type="checkbox" id="heladoVainilla" name="chckHelados" value="Vainilla" />
                            Vainilla
                        </span>
                    </label>

                    <label class="opcion">
                        <img src="resource/sabores/almendras.jpg" alt="Helado de almendras" />
                        <span class="opcion-texto">
                            <input type="checkbox" id="heladoAlmendras" name="chckHelados" value="Almendras" />
                            Almendras
                        </span>
                    </label>
                </div>
            </section>

            <!-- SABORES DE CONO -->
            <section class="tarjeta ">
                <h2>Sabores de Cono</h2>

                <div class="opciones " style="justify-content: center;">
                    <label class="opcion conos">
                        <img src="resource/conos/vainilla.jpg" alt="Cono de vainilla"/>
                        <span class="opcion-texto">
                            <input type="radio" id="conoVainilla" name="radioCono" value="Vainilla" />
                            Vainilla
                        </span>
                    </label>

                    <label class="opcion conos">
                        <img src="resource/conos/chocolate.jpg" alt="Cono de chocolate" />
                        <span class="opcion-texto">
                            <input type="radio" id="conoChocolate" name="radioCono" value="Chocolate" />
                            Chocolate
                        </span>
                    </label>

                    <label class="opcion conos">
                        <img src="resource/conos/mixto.jpg" alt="Cono mixto" />
                        <span class="opcion-texto">
                            <input type="radio" id="conoMixto" name="radioCono" value="Mixto" />
                            Mixto
                        </span>
                    </label>
                </div>
            </section>

            <!-- EXTRAS -->
            <section class="tarjeta">
                <h2>Extras</h2>

                <div class="opciones">
                    <label class="opcion">
                        <img src="resource/extras/queso.jpg" alt="Extra de queso" />
                        <span class="opcion-texto">
                            <input type="checkbox" id="extraQueso" name="chckExtras" value="Queso" />
                            Queso
                        </span>
                    </label>

                    <label class="opcion">
                        <img src="resource/extras/pasas.jpg" alt="Extra de pasas" />
                        <span class="opcion-texto">
                            <input type="checkbox" id="extraPasas" name="chckExtras" value="Pasas" />
                            Pasas
                        </span>
                    </label>

                    <label class="opcion">
                        <img src="resource/extras/grageas.jpg" alt="Extra de grageas" />
                        <span class="opcion-texto">
                            <input type="checkbox" id="extraGrageas" name="chckExtras" value="Grageas" />
                            Grageas
                        </span>
                    </label>

                    <label class="opcion">
                        <img src="resource/extras/galleta.jpg" alt="Extra de galletas" />
                        <span class="opcion-texto">
                            <input type="checkbox" id="extraGalletas" name="chckExtras" value="Galletas" />
                            Galletas
                        </span>
                    </label>
                </div>
            </section>

            <div class="acciones">
                <div id="formError" class="form-error"></div>
                <input type="submit" value="Confirmar Pedido" />
            </div>
        </form>
    </main>

    <script src="js/validaciones.js"></script>
</body>
</html>
