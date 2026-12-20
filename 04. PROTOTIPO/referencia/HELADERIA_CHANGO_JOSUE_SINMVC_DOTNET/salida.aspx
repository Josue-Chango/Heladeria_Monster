<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="salida.aspx.cs" Inherits="HELADERIA_CHANGO_JOSUE_SINMVC_DOTNET.salida" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title>Resumen del pedido</title>
    <link rel="stylesheet" href="css/style_JCH.css" />
</head>
<body>
    <header class="encabezado">
        <div class="titulo">Resumen del pedido</div>
        <div class="texto">Heladería Master Monster</div>
    </header>

    <main class="contenedor">
        <div class="resumen">

            <!-- DATOS DEL CLIENTE -->
            <section class="tarjeta">
                <h2>Datos del cliente</h2>

                <table class="tabla-datos">
                    <tbody>
                        <tr>
                            <th>Nombre:</th>
                            <td><%= Server.HtmlEncode(Nombre) %></td>
                        </tr>
                        <tr>
                            <th>Apellido:</th>
                            <td><%= Server.HtmlEncode(Apellido) %></td>
                        </tr>
                        <tr>
                            <th>Correo electrónico:</th>
                            <td><%= Server.HtmlEncode(Correo) %></td>
                        </tr>
                        <tr>
                            <th>Cédula:</th>
                            <td><%= Server.HtmlEncode(Cedula) %></td>
                        </tr>
                    </tbody>
                </table>
            </section>

            <!-- DATOS DEL PEDIDO -->
            <section class="tarjeta">
                <h2>Datos del pedido</h2>

                <table class="tabla-datos">
                    <tbody>
                        <tr>
                            <th>Sabor de Helado:</th>
                            <td>
                                <% if (Helados.Length == 0) { %>
                                    No seleccionó helado
                                <% } else { %>
                                    <div class="pedido-opciones">
                                        <% foreach (string helado in Helados) { %>
                                            <div class="pedido-item">
                                                <img src="<%= ImagenHelado(helado) %>" alt="<%= Server.HtmlEncode(helado) %>" />
                                                <span><%= Server.HtmlEncode(helado) %></span>
                                            </div>
                                        <% } %>
                                    </div>
                                <% } %>
                            </td>
                        </tr>
                        <tr>
                            <th>Sabor de Cono:</th>
                            <td>
                                <% if (string.IsNullOrEmpty(Cono)) { %>
                                    No seleccionó cono
                                <% } else { %>
                                    <div class="pedido-opciones">
                                        <div class="pedido-item">
                                            <img src="<%= ImagenCono(Cono) %>" alt="<%= Server.HtmlEncode(Cono) %>" />
                                            <span><%= Server.HtmlEncode(Cono) %></span>
                                        </div>
                                    </div>
                                <% } %>
                            </td>
                        </tr>
                        <tr>
                            <th>Extras:</th>
                            <td>
                                <% if (Extras.Length == 0) { %>
                                    Sin extras
                                <% } else { %>
                                    <div class="pedido-opciones">
                                        <% foreach (string extra in Extras) { %>
                                            <div class="pedido-item">
                                                <img src="<%= ImagenExtra(extra) %>" alt="<%= Server.HtmlEncode(extra) %>" />
                                                <span><%= Server.HtmlEncode(extra) %></span>
                                            </div>
                                        <% } %>
                                    </div>
                                <% } %>
                            </td>
                        </tr>
                    </tbody>
                </table>
            </section>
        </div>

        <!-- FOTO DE PERFIL -->
        <section class="tarjeta">
            <h2>Foto de perfil</h2>

            <% if (!string.IsNullOrEmpty(Foto)) { %>
                <img class="foto-perfil" src="<%= Foto %>" alt="Foto de perfil del cliente" />
            <% } else { %>
                <p class="texto-vacio">No se seleccionó foto de perfil.</p>
            <% } %>
        </section>

        <div class="acciones">
            <form action="index.aspx" method="get">
                <input type="submit" value="Volver al formulario" />
            </form>
        </div>
    </main>
</body>
</html>
