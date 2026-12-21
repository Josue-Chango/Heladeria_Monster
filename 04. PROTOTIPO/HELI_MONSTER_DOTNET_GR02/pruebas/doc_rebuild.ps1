$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$docPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.docx").Path
$w = New-Object -ComObject Word.Application
$w.Visible = $true
$w.DisplayAlerts = 0
$w.ScreenUpdating = $false
$doc = $w.Documents.Open($docPath, $false, $false)

# ---------- 1. Limites: despues de la ultima entrada TDC (TOC) y antes de Bibliografia ----------
$finTDC = -1
$iniBibliografia = -1
$i = 0
foreach ($p in $doc.Paragraphs) {
    $i++
    $est = $p.Range.ParagraphStyle.NameLocal
    if ($est -like 'TDC*') { $finTDC = $i }
    if ($p.Range.Text.Trim() -eq 'Bibliografía') { $iniBibliografia = $i }
}
"limites: ultima TDC=$finTDC Bibliografia=$iniBibliografia total=$($doc.Paragraphs.Count)"; [IO.File]::WriteAllText("$env:TEMP\opencode\reb_fase1.txt", "ok")
if ($finTDC -lt 0 -or $iniBibliografia -lt 0) { throw 'limites no encontrados' }

# ---------- 2. Eliminar cuerpo viejo ----------
$rangoBorrar = $doc.Paragraphs.Item($finTDC + 1).Range
$rangoFin = $doc.Paragraphs.Item($iniBibliografia).Range
$rangoBorrar.End = $rangoFin.Start
while ($rangoBorrar.End -gt $rangoBorrar.Start) { $bloque = $rangoBorrar.Duplicate; $fin = [Math]::Min($bloque.Start + 4000, $rangoBorrar.End); if ($fin -le $bloque.Start) { break }; $bloque.End = $fin; try { [void]$bloque.Delete() } catch { $bloque2 = $bloque.Duplicate; $bloque2.Collapse(1); [void]$bloque2.Delete() } }
'cuerpo eliminado'; [IO.File]::WriteAllText('C:\Users\josue\AppData\Local\Temp\opencode\reb_fase2.txt', 'ok')

# ---------- 3. Punto de insercion ----------
$r = $null
foreach ($p in $doc.Paragraphs) {
    if ($p.Range.Text.Trim() -eq 'Bibliografía') { $r = $p.Range; break }
}
$r.Collapse(1) | Out-Null

# ---------- 4. Contenido ----------
$S1 = 'Título 1'; $S2 = 'Título 2'; $S3 = 'Título 3'; $SN = 'Normal (Web)'; $SD = 'Descripción'
$CAPS = "$env:TEMP\opencode\caps"

$contenido = @(
 @($SN, ''),
 @($S1, 'Introducción'),
 @($SN, 'El presente documento describe y documenta el desarrollo del Sistema Integral de la Heladería Master Monster (SIHM), un aplicativo web que permite a los clientes registrar pedidos personalizados de helados, administrar el catálogo del menú (sabores de helado, conos y extras), consultar sus pedidos y recibir facturas de impresión, con un control de acceso gobernado por perfiles que el administrador asigna en tiempo real.'),
 @($SN, 'El sistema fue desarrollado bajo el patrón de arquitectura Modelo-Vista-Controlador (MVC) con ASP.NET MVC 5 (C#), Vistas Razor y acceso a datos ADO.NET sobre SQL Server (base sihm_gr02). El proyecto se denomina WebMonster y su solución es HelMonster.sln.'),
 @($SN, 'Los módulos desarrollados son: registro de pedidos con transacción atómica, mantenimiento del catálogo con códigos automáticos y subida de imágenes, mantenimiento de cuentas con Tab Page, reportes de impresión con filtros, menú dinámico con permisos por perfil en árbol, asignación de perfiles en tiempo real y registro propio de cuentas desde el login.'),
 @($S1, 'Antecedentes'),
 @($SN, 'La Heladería Master Monster anotaba sus pedidos manualmente: los datos del cliente y las elecciones del menú se registraban por separado, lo que provocaba confusiones entre pedidos y extras olvidados. Cuando el pedido quedaba únicamente en el formulario, sus datos se perdían al cerrar la página y no existía un registro que permitiera comprobar qué se confirmó.'),
 @($SN, 'Para resolverlo se planteó una aplicación web con un formulario de entrada (index) donde el cliente completa sus datos de facturación, elige un sabor de helado, un sabor de cono y los extras que desee, y una vista de salida que muestra el resumen del pedido leído desde la base de datos, de modo que la información persista tras el cierre del formulario.'),
 @($SN, 'El proyecto toma como base metodológica el módulo de referencia desarrollado con ASP.NET MVC y SQL Server (asignación de perfiles, menú dinámico y cuentas de usuario), adaptando su arquitectura, sus patrones de repositorio y sus mecanismos de seguridad al dominio de la heladería.'),
 @($S1, 'Justificación'),
 @($SN, 'La implementación del sistema es fundamental para garantizar la integridad de los pedidos, el control del catálogo y la seguridad del acceso. Cada confirmación se guarda en una transacción atómica: si cualquier operación falla, se ejecuta rollback y no queda un pedido parcial, y el resumen posterior se construye consultando la base de datos por el identificador del pedido confirmado.'),
 @($SN, 'El control de acceso por perfiles permite que el administrador, el vendedor y los clientes vean únicamente los módulos que les corresponden: el menú dinámico se genera a partir de las asignaciones perfil-opción (XEOXP_OPCPE) y cuenta-perfil (XEUXP_USUPE), y cada controlador valida sus permisos en cada petición con un filtro fail-closed.'),
 @($SN, 'La arquitectura MVC con repositorios ADO.NET proporciona una estructura organizada y escalable: los controladores concentran la lógica de las peticiones, los repositorios el SQL parametrizado y las transacciones, y las vistas Razor la presentación. Así el sistema puede crecer con nuevos módulos del negocio sin comprometer su estabilidad.'),
 @($S1, 'Objetivos'),
 @($S2, 'Objetivo general'),
 @($SN, 'Desarrollar un sistema web integral para la Heladería Master Monster bajo el patrón MVC con ASP.NET (C#), Vistas Razor y ADO.NET sobre SQL Server (base sihm_gr02), que permita registrar pedidos personalizados con transacción atómica, administrar el catálogo del menú con códigos automáticos, imprimir reportes con filtros y controlar el acceso mediante perfiles asignados en tiempo real.'),
 @($S3, 'Objetivos Específicos'),
 @($SN, 'Diseñar el esquema sihm_gr02 con las tablas del negocio (HECLI_CLIENTE, HECUE_CUENTA, HEPED_PEDIDO, HEHEL_HELADO, HECON_CONO, HEEXT_EXTRA, HEPXE_PEDIDO_EXTRA, HEFOT_FOTOGRAFIA, HEEVE_EVENTO) y de seguridad del menú dinámico (XESIS_SISTE, XEOPC_OPCIO, XEOXP_OPCPE, XEPER_PERFI, XEUXP_USUPE).'),
 @($SN, 'Implementar la interfaz de pedidos con datos de facturación, combobox de sabores con imagen, casillas de extras independientes y un resumen de salida leído de la base de datos por el identificador del pedido.'),
 @($SN, 'Desarrollar la lógica del negocio con validación en el servidor, transacciones atómicas, generación automática de códigos (HEL-, CON-, EXT-), hash PBKDF2 para las contraseñas y eventos de trazabilidad.'),
 @($SN, 'Controlar el acceso mediante el menú dinámico, la pantalla de Asignación de Perfiles en tiempo real con asignación y retiro masivo, y el registro propio de cuentas desde el login con usuario generado automáticamente.'),
 @($S1, 'Marco teórico'),
 @($S3, 'Patrón de Arquitectura Modelo-Vista-Controlador (MVC)'),
 @($SN, 'El patrón MVC separa la representación de la información de la interacción del usuario. En WebMonster se implementa así: los Modelos (C#) contienen las entidades y los repositorios de acceso a datos; las Vistas (Razor .cshtml) presentan los datos y capturan la interacción; y los Controladores (C#) manejan las peticiones HTTP, invocan los repositorios y seleccionan la vista de respuesta.'),
 @($S3, 'ASP.NET MVC y C#'),
 @($SN, 'ASP.NET MVC 5 es el framework web del proyecto sobre .NET Framework 4.7.2. Ofrece el enrutamiento de URLs a acciones de controladores, el motor de plantillas Razor para incrustar C# en HTML (.cshtml) y las validaciones del servidor con tokens anti-falsificación ([ValidateAntiForgeryToken]).'),
 @($S3, 'ADO.NET y Repositorios'),
 @($SN, 'El acceso a datos se realiza con ADO.NET (SqlConnection, SqlCommand, SqlDataReader, SqlTransaction) mediante repositorios en la carpeta Models: cada módulo concentra su SQL parametrizado en una clase (CatalogoRepository, ClienteRepository, CuentaRepository, PedidoRepository, MenuRepository, UsuarioPerfilRepository, ReportesRepository), lo que mantiene el SQL organizado, seguro y reutilizable.'),
 @($S3, 'SQL Server (Sistema Gestor de Base de Datos)'),
 @($SN, 'La persistencia se realiza en SQL Server, base sihm_gr02. Las contraseñas se protegen con hash PBKDF2 (RFC 2898) y sal aleatoria por cuenta; la confirmación de pedidos y la asignación de perfiles operan dentro de transacciones para garantizar la atomicidad de las escrituras.'),
 @($S3, 'Integración y Conexión de Datos (ASP.NET con la BD)'),
 @($SN, 'La conexión se establece con System.Data.SqlClient mediante la cadena de conexión HelMonster configurada en Web.config (Data Source=localhost;Initial Catalog=sihm_gr02). La clase ConexionBD entrega conexiones abiertas que los repositorios cierran con using, garantizando la liberación de recursos.'),
 @($S1, 'Desarrollo'),
 @($S2, '1. Construcción de la base de datos del sistema (sihm_gr02)'),
 @($S3, '1.1 Ejecutar los scripts en SQL Server'),
 @($SN, 'Abrir SQL Server Management Studio y conectarse al servidor local (por ejemplo, localhost con la instancia MSSQLSERVER).'),
 @($SN, 'Ejecutar, en orden, los scripts de la carpeta database del proyecto:'),
 @($SN, '01_ddl_heladeria_sqlserver.sql: crea la base sihm_gr02 y las tablas del negocio y de seguridad, con sus llaves foráneas e índices.'),
 @($SN, '02_datos_catalogo_sqlserver.sql: carga el catálogo inicial del menú (helados, conos y extras) con sus imágenes.'),
 @($SN, '03_seguridad_datos_sqlserver.sql: registra los perfiles, las pestañas del menú, las opciones, las asignaciones por perfil y las cuentas de prueba con hash PBKDF2.'),
 @($SN, '04_datos_prueba_pedidos_sqlserver.sql: carga pedidos de prueba para poblar la consulta y los reportes.'),
 @($S3, '1.2 Definir las tablas necesarias'),
 @($SN, 'El DDL principal define las tablas del negocio con llaves foráneas hacia el cliente y el catálogo:'),
 @($SN, 'CREATE TABLE dbo.HECLI_CLIENTE ( HECLI_CODIGO BIGINT NOT NULL, HECLI_NOMBRE VARCHAR(60) NOT NULL, HECLI_APELLI VARCHAR(60) NOT NULL, HECLI_CORREO VARCHAR(120) NOT NULL, HECLI_CEDULA VARCHAR(30) NULL, HECLI_FECREG DATETIME NOT NULL, HECLI_FOTO VARCHAR(255) NULL, PRIMARY KEY (HECLI_CODIGO) );'),
 @($SN, 'CREATE TABLE dbo.HEPED_PEDIDO ( HEPED_CODIGO BIGINT NOT NULL, HECLI_CODIGO BIGINT NOT NULL, HEHEL_CODIGO INT NOT NULL, HECON_CODIGO INT NOT NULL, HEPED_FECCON DATETIME NOT NULL, HEPED_OBSERV VARCHAR(250) NULL, PRIMARY KEY (HEPED_CODIGO), CONSTRAINT FK_HECLI_HEPED FOREIGN KEY (HECLI_CODIGO) REFERENCES dbo.HECLI_CLIENTE (HECLI_CODIGO) );'),
 @($SN, 'La tabla HEPXE_PEDIDO_EXTRA registra la relación N:M entre pedidos y extras (una fila por extra seleccionado), HEFOT_FOTOGRAFIA conserva la referencia de la fotografía (nombre seguro, ruta, MIME y tamaño) y HEEVE_EVENTO registra la trazabilidad de confirmaciones y errores.'),
 @($S3, '1.3 Tablas de seguridad del menú dinámico'),
 @($SN, 'El árbol del menú se administra con cinco tablas: XESIS_SISTE (pestañas del menú: Pedidos, Catálogo, Seguridad, Reportes y Ayuda), XEOPC_OPCIO (opciones 001 a 014 alineadas a los módulos reales), XEPER_PERFI (perfiles ADMIN, CLIENTE y VENDE), XEOXP_OPCPE (opciones asignadas a cada perfil con fechas de asignación y retiro lógico) y XEUXP_USUPE (perfil activo de cada cuenta).'),
 @($S2, '2. Creación del proyecto web WebMonster (ASP.NET MVC)'),
 @($S3, '2.1 Crear la solución y el proyecto'),
 @($SN, 'Abrir Microsoft Visual Studio.'),
 @($SN, 'Seleccionar: File - New Project - Web - ASP.NET Web Application (.NET Framework) - MVC.'),
 @($SN, 'Asignar el nombre del proyecto: WebMonster (solución HelMonster.sln).'),
 @($SN, 'El proyecto referencia los paquetes Microsoft.AspNet.Mvc 5.2.9, Microsoft.AspNet.Razor 3.2.9 y Microsoft.AspNet.WebPages 3.2.9 (carpeta packages del prototipo), con destino .NET Framework 4.7.2.'),
 @($S3, '2.2 Configurar la estructura de carpetas'),
 @($SN, 'El proyecto organiza el código bajo el patrón MVC:'),
 @($SN, 'App_Start: RouteConfig, FiltroAutenticacion (protege las páginas privadas) y PermisoMenuAttribute (control de acceso por opción del menú dinámico, fail-closed).'),
 @($SN, 'Controllers: AccountController (login, registro, Mi cuenta), BienvenidaController, PedidoController, CatalogoControllerBase y sus herederos (HeladoController, ConoController, ExtraController), ClienteController, PerfilController, AsignarPerfilController, MenuDinamicoController y ReporteController.'),
 @($SN, 'Models: repositorios ADO.NET y entidades (ConexionBD, HashContrasena, GeneradorCodigos, GeneradorUsuario, GuardadorFotos, CatalogoRepository, ClienteRepository, CuentaRepository, PedidoRepository, MenuRepository, EnlacesMenu, UsuarioPerfilRepository, ReportesRepository).'),
 @($SN, 'Views: Razor por módulo con layout y menú dinámico compartido; Content: hojas de estilos del tema de la heladería; Scripts: JavaScript de login, barra de menú, tab page y formulario de pedidos; resources: logo, catálogo SVG/JPG y carpeta fotos_clientes para las fotografías subidas.'),
 @($SN, 'La cadena de conexión HelMonster en Web.config apunta a la base sihm_gr02 y es consumida por ConexionBD.Obtener().'),
 @($S1, 'Implementación de Login y Registro de cuentas'),
 @($SN, 'Con la finalidad de controlar el acceso a la heladería se implementó la pantalla de inicio de sesión contra la tabla HECUE_CUENTA: la contraseña se verifica contra un hash PBKDF2 (RFC 2898) con sal aleatoria por cuenta, la respuesta ante credenciales incorrectas es genérica (no revela qué dato falló) y la sesión guarda la cuenta autenticada con sus perfiles activos.'),
 @($SN, 'La misma pantalla incluye un apartado de registro: el cliente ingresa sus datos, una fotografía opcional y su contraseña; el sistema crea el cliente, su cuenta y le asigna el perfil de usuario por defecto en una única transacción, y al confirmar muestra el usuario de acceso generado automáticamente.'),
 @($S3, 'Codificación de la capa de datos (hash de contraseñas)'),
 @($SN, 'Models/HashContrasena.cs protege las contraseñas con PBKDF2 y sal. El formato almacenado en HECUE_HASH es PBKDF2$iteraciones$salt_base64$hash_base64, y la verificación compara en tiempo constante:'),
 @($SN, 'public static string Calcular(string contrasena) { byte[] sal = new byte[BytesSal]; using (var generador = new RNGCryptoServiceProvider()) { generador.GetBytes(sal); } byte[] hash; using (var derivador = new Rfc2898DeriveBytes(contrasena ?? "", sal, Iteraciones)) { hash = derivador.GetBytes(BytesHash); } return Prefijo + "$" + Iteraciones + "$" + Convert.ToBase64String(sal) + "$" + Convert.ToBase64String(hash); }'),
 @($SN, 'public static bool Verificar(string contrasena, string almacenado) { string[] partes = almacenado.Split("$"); if (partes.Length != 4 || partes[0] != Prefijo) return false; byte[] sal = Convert.FromBase64String(partes[2]); byte[] hashAlmacenado = Convert.FromBase64String(partes[3]); using (var derivador = new Rfc2898DeriveBytes(contrasena, sal, int.Parse(partes[1]))) { return CompararFijo(hashAlmacenado, derivador.GetBytes(BytesHash)); } }'),
 @($S3, 'Codificación del Controlador'),
 @($SN, 'Controllers/AccountController.cs autentica contra CuentaRepository, renueva el estado de la sesión, calcula la instantánea de permisos del menú dinámico y redirige al inicio:'),
 @($SN, '[HttpPost] [ValidateAntiForgeryToken] public ActionResult Index(string txtUsuario, string txtPassword) { CuentaAutenticada cuenta = cuentaRepository.Autenticar(Normalizar(txtUsuario), txtPassword ?? ""); if (cuenta == null) { ViewBag.Error = "No fue posible iniciar sesión con los datos ingresados."; return View(); } Session.Clear(); Session["Cuenta"] = cuenta; Session[PermisoMenuAttribute.AtributoPermisos] = permisosDeLaCuenta(cuenta); return RedirectToAction("Index", "Bienvenida"); }'),
 @($S3, 'Registro de cuenta propia'),
 @($SN, 'Models/GeneradorUsuario.cs genera el usuario de acceso con las dos primeras letras del nombre más el apellido, en minúsculas y sin tildes; si ya existe lo incrementa con un número (jucalero, jucalero2, jucalero3...).'),
 @($SN, 'La acción Registro del AccountController ejecuta una única transacción: inserta el cliente (HECLI_CLIENTE), crea la cuenta con el hash de la contraseña (HECUE_CUENTA), asigna el perfil CLIENTE en XEUXP_USUPE y acepta una fotografía opcional validada por GuardadorFotos (extensión, tamaño máximo de 5 MB y contenido real de imagen). Al confirmar redirige a la pantalla RegistroExitoso, que muestra el usuario generado.'),
 @($S3, 'Funcionamiento del módulo'),
 @($SD, 'IMAGEN:login.png'),
 @($SD, 'Ilustración. Pantalla de inicio de sesión del SIHM.'),
 @($SD, 'IMAGEN:registro.png'),
 @($SD, 'Ilustración. Registro de cuenta propia desde el login.'),
 @($SD, 'IMAGEN:registro_exitoso.png'),
 @($SD, 'Ilustración. Confirmación del registro con el usuario de acceso generado.'),
 @($S3, 'Mi cuenta (edición individual)'),
 @($SN, 'La opción Mi cuenta del menú del usuario permite a cada cuenta editar sus propios datos de facturación, reemplazar su fotografía de perfil y cambiar su contraseña. La foto queda referenciada en HECLI_CLIENTE.HECLI_FOTO y el resumen y la factura del pedido la utilizan cuando el pedido no tiene una propia.'),
 @($SD, 'IMAGEN:micuenta.png'),
 @($SD, 'Ilustración. Edición de la cuenta individual (Mi cuenta).'),
 @($S1, 'Implementación del Mantenimiento de Helados (SIHM GR02)'),
 @($SN, 'Con la finalidad de administrar el catálogo de sabores de helado (HEHEL_HELADO) del menú del pedido, se implementó el mantenimiento CRUD: la pantalla lista las opciones con su imagen, permite crear, editar y eliminar, y el código de referencia se genera automáticamente a partir del nombre con el prefijo HEL- (el usuario nunca lo digita). El combobox de imágenes muestra solo imágenes de helados y además permite subir una imagen nueva desde el equipo.'),
 @($S3, 'Estructura del proyecto bajo el patrón MVC'),
 @($SN, 'Models/OpcionCatalogo.cs: entidad compartida del catálogo (Codigo, CodRef, Nombre, Imagen, Activo).'),
 @($SN, 'Models/CatalogoRepository.cs: repositorio con las operaciones del CRUD (Listar, ListarActivos, BuscarActivo, Existe, ExisteCodref, GenerarCodref, Insertar, Actualizar, Eliminar) para las tres tablas del catálogo.'),
 @($SN, 'Controllers/CatalogoControllerBase.cs: controlador base abstracto con el flujo completo del CRUD (Index, Nuevo, Editar, Guardar, Eliminar, CodigoSugerido), mensajes flash con TempData y patrón POST-Redirect-GET.'),
 @($SN, 'Controllers/HeladoController.cs, ConoController.cs y ExtraController.cs: heredan la base configurando el tipo (HEL, CON o EXT) y la opción de menú que los autoriza.'),
 @($SN, 'Views/Shared/_CrudCatalogo.cshtml: vista parcial compartida por los tres mantenimientos, con el listado, el formulario y el selector/subida de imágenes.'),
 @($S3, 'Codificación de la capa Modelo'),
 @($SN, 'La entidad del catálogo es compartida por las tres tablas:'),
 @($SN, 'public class OpcionCatalogo { public int Codigo { get; set; } public string CodRef { get; set; } public string Nombre { get; set; } public string Imagen { get; set; } public bool Activo { get; set; } }'),
 @($S3, 'Codificación de la capa de Acceso a Datos'),
 @($SN, 'El repositorio resuelve la tabla y las columnas según el tipo indicado en el constructor y genera el código de referencia con GeneradorCodigos:'),
 @($SN, 'public CatalogoRepository(string tipo) { tipo = tipo.Trim().ToUpperInvariant(); if (tipo == "HEL") { tabla = "HEHEL_HELADO"; columnaCodigo = "HEHEL_CODIGO"; columnaCodref = "HEHEL_CODREF"; columnaNombre = "HEHEL_NOMBRE"; columnaImagen = "HEHEL_IMAGEN"; columnaActivo = "HEHEL_ACTIVO"; prefijo = "HEL-"; } else if (tipo == "CON") { /* HECON_CONO, prefijo CON- */ } else if (tipo == "EXT") { /* HEEXT_EXTRA, prefijo EXT- */ } }'),
 @($SN, 'public string GenerarCodref(string nombre) { return GeneradorCodigos.DesdeNombre(prefijo, nombre, 3, candidato => ExisteCodref(candidato, null)); }'),
 @($S3, 'Codificación del Controlador'),
 @($SN, 'La acción Guardar valida el nombre en el servidor, genera el código de referencia, acepta la subida de una imagen nueva (JPG, PNG o WEBP de hasta 5 MB, guardada con nombre seguro) y aplica el patrón POST-Redirect-GET:'),
 @($SN, '[HttpPost] [ValidateAntiForgeryToken] public ActionResult Guardar(string txtNombre, string cmbImagen, string chkActivo, string codigoOriginal, HttpPostedFileBase fotoNueva) { /* validaciones */ if (fotoNueva != null && fotoNueva.ContentLength > 0) { /* valida y guarda con nombre seguro: helado_mora_nueva.png */ imagen = nombreGuardado; } if (!esEdicion) { string codref = repositorio.GenerarCodref(nombre); repositorio.Insertar(new OpcionCatalogo { CodRef = codref, Nombre = nombre, Imagen = imagen, Activo = activo }); TempData[FlashExito] = "Helado " + codref + " creado correctamente."; } return RedirectToAction("Index"); }'),
 @($S3, 'Funcionamiento del módulo'),
 @($SD, 'IMAGEN:helados.png'),
 @($SD, 'Ilustración. Mantenimiento de helados: listado con imágenes y estado.'),
 @($SD, 'IMAGEN:helado_nuevo.png'),
 @($SD, 'Ilustración. Formulario de nueva opción con combobox de imágenes y subida de archivo.'),
 @($S1, 'Implementación del Mantenimiento de Conos (SIHM GR02)'),
 @($SN, 'El mantenimiento de conos (HECON_CONO) reutiliza la infraestructura del catálogo: el mismo repositorio base con el prefijo CON- en la generación de códigos y la vista parcial compartida con el filtro de imágenes propio de la pestaña (solo cono_*). Los conos iniciales del menú son Vainilla, Chocolate y Mixto.'),
 @($SD, 'IMAGEN:conos.png'),
 @($SD, 'Ilustración. Mantenimiento de conos.'),
 @($S1, 'Implementación del Mantenimiento de Extras (SIHM GR02)'),
 @($SN, 'El mantenimiento de extras (HEEXT_EXTRA) sigue el mismo patrón con el prefijo EXT- y el filtro de imágenes extra_*. Los extras (Queso, Pasas, Grageas y Galletas) se registran en los pedidos mediante la relación N:M HEPXE_PEDIDO_EXTRA, de modo que un pedido puede llevar cero, uno o varios extras sin duplicar ninguno.'),
 @($SD, 'IMAGEN:extras.png'),
 @($SD, 'Ilustración. Mantenimiento de extras.'),
 @($S1, 'Implementación del Mantenimiento de Cuentas con Tab Page (SIHM GR02)'),
 @($SN, 'Con la finalidad de organizar la información de los clientes, se implementó el mantenimiento de cuentas con Tab Page replicando el patrón del módulo de referencia: la pestaña 1 concentra los datos del cliente (HECLI_CLIENTE), la pestaña 2 la cuenta de usuario (usuario, contraseña con hash PBKDF2 y estado en HECUE_CUENTA) y la pestaña 3 el listado con el conteo de pedidos y cuentas.'),
 @($S3, 'Codificación del Controlador'),
 @($SN, 'Controllers/ClienteController.cs valida los datos (nombre y apellido de 2 a 60 caracteres, correo con formato válido, documento opcional de 10 dígitos o pasaporte alfanumérico) y verifica que la cédula no pertenezca a otro cliente antes de insertar o actualizar:'),
 @($SN, 'if (clientes.CedulaEnUso(cedula, esEdicion ? codigoOriginalNum : (long?)null)) { return DevolverFormulario(cliente, "Ya existe un cliente con la cédula " + cedula + "."); } if (!esEdicion) { clientes.Insertar(cliente); TempData[FlashExito] = "Cliente " + cedula + " creado correctamente."; }'),
 @($S3, 'Creación de la cuenta de usuario'),
 @($SN, 'La pestaña «Cuenta de usuario» crea la cuenta del cliente (CuentaRepository.Crear genera el código y guarda el hash PBKDF2) o actualiza su usuario, estado y contraseña (conservando el hash si se deja vacía). Tras crearla, el administrador le asigna el perfil desde la Asignación de Perfiles.'),
 @($S3, 'Funcionamiento del módulo'),
 @($SD, 'IMAGEN:cliente.png'),
 @($SD, 'Ilustración. Mantenimiento de cuentas con Tab Page (datos, cuenta de usuario y listado).'),
 @($S1, 'Implementación del Registro de Pedidos (SIHM GR02)'),
 @($SN, 'El registro de pedidos es el núcleo del sistema: el formulario index presenta los datos de facturación del cliente autenticado, el menú con combobox de helado y de cono (cada opción con su imagen), los extras como casillas independientes y observaciones opcionales. Al confirmar, el sistema valida todo en el servidor contra el catálogo activo y guarda el pedido en una transacción atómica.'),
 @($S3, 'Codificación de la capa Modelo'),
 @($SN, 'Models/Pedido.cs define los datos de la confirmación y del resumen:'),
 @($SN, 'public class PedidoNuevo { public long CodCliente { get; set; } /* SIEMPRE de la sesión */ public string Nombre { get; set; } public string Apellido { get; set; } public string Correo { get; set; } public string Cedula { get; set; } public int CodHelado { get; set; } public int CodCono { get; set; } public List<int> CodigosExtras { get; set; } public string Observaciones { get; set; } public byte[] FotoBytes { get; set; } public string FotoMime { get; set; } }'),
 @($SN, 'public class ResumenPedido { public long Codigo { get; set; } public DateTime FechaConfirmacion { get; set; } public string NombreCliente { get; set; } public string HeladoNombre { get; set; } public string ConoNombre { get; set; } public List<OpcionCatalogo> Extras { get; set; } }'),
 @($S3, 'Codificación de la capa de Acceso a Datos'),
 @($SN, 'Models/PedidoRepository.cs confirma el pedido en una única transacción: verifica el propietario contra la cuenta autenticada, valida el catálogo activo, actualiza los datos de contacto del cliente, inserta el pedido con fecha del servidor, registra los extras sin duplicados, guarda la fotografía y escribe el evento de trazabilidad. Cualquier falla ejecuta rollback:'),
 @($SN, 'public long Registrar(PedidoNuevo datos) { using (SqlConnection conexion = ConexionBD.Obtener()) { SqlTransaction transaccion = conexion.BeginTransaction(); try { long codigo = Registrar(conexion, transaccion, datos); transaccion.Commit(); return codigo; } catch (Exception) { try { transaccion.Rollback(); } catch (Exception) { } throw; } } }'),
 @($SN, 'Dentro de la transacción se valida el catálogo en el servidor (el helado, el cono y los extras deben existir y estar activos), se evita registrar el mismo extra dos veces (HashSet) y la fecha de confirmación la genera GETDATE() del servidor.'),
 @($S3, 'Codificación del Controlador'),
 @($SN, 'Controllers/PedidoController.cs presenta el formulario con el catálogo activo, aplica un token de una sola vez contra el doble envío y valida los datos antes de confirmar:'),
 @($SN, 'string tokenVigente = (Session[TokenPedido] as string) ?? ""; if (tokenVigente != (tokenPedido ?? "")) { /* doble envío: se devuelve el formulario sin crear otro pedido */ } List<string> errores = ValidarCliente(nombre, apellido, correo, cedula); /* documento opcional: cédula de 10 dígitos o pasaporte */'),
 @($SN, 'La acción Resumen lee el pedido por identificador filtrando SIEMPRE por el cliente de la cuenta autenticada: un identificador ajeno o inexistente produce el mensaje «El pedido consultado no existe», sin mostrar datos de otros pedidos. Recargar el resumen no crea registros.'),
 @($S3, 'Codificación de la Vista'),
 @($SN, 'Views/Pedido/Index.cshtml renderiza el combobox del catálogo con la imagen de cada opción, las casillas de extras y el token de una sola vez; Scripts/pedido.js valida en el navegador y deshabilita el botón durante el envío. La vista Resumen.cshtml muestra los datos del cliente (con su fotografía), la elección del menú, los extras seleccionados y la imagen del monster a la derecha en tamaño grande.'),
 @($S3, 'Funcionamiento del módulo'),
 @($SD, 'IMAGEN:pedido.png'),
 @($SD, 'Ilustración. Formulario index de pedidos (datos de facturación, menú y extras).'),
 @($SD, 'IMAGEN:pedido_resumen.png'),
 @($SD, 'Ilustración. Resumen del pedido confirmado leído de la base de datos.'),
 @($SD, 'IMAGEN:mispedidos.png'),
 @($SD, 'Ilustración. Consulta de los pedidos del cliente autenticado.'),
 @($S1, 'Implementación de los Reportes de Impresión (SIHM GR02)'),
 @($SN, 'El subsistema de reportes resuelve el equivalente de los PDF con vistas Razor de impresión: cada reporte abre una página con el diseño final y el PDF se obtiene con el diálogo del navegador (Ctrl+P, Guardar como PDF). Se generan tres reportes: la factura del pedido, el listado de pedidos con filtros y el catálogo del menú.'),
 @($S3, 'Codificación de la capa de datos'),
 @($SN, 'Models/ReportesRepository.cs concentra las consultas. La factura combina la cabecera del pedido con sus extras:'),
 @($SN, 'public DataSet Factura(long codigoPedido) { DataSet datos = new DataSet("Factura"); using (SqlConnection conexion = ConexionBD.Obtener()) { /* cabecera: HEPED_PEDIDO + HECLI_CLIENTE + HEHEL_HELADO + HECON_CONO + HEFOT_FOTOGRAFIA */ using (SqlDataAdapter adaptador = new SqlDataAdapter(sqlCabecera, conexion)) { adaptador.SelectCommand.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido; adaptador.Fill(datos, "Factura"); } /* extras: HEPXE_PEDIDO_EXTRA + HEEXT_EXTRA */ using (SqlDataAdapter adaptador2 = new SqlDataAdapter(sqlExtras, conexion)) { adaptador2.SelectCommand.Parameters.Add("@pedido", SqlDbType.BigInt).Value = codigoPedido; adaptador2.Fill(datos, "Extras"); } } return datos; }'),
 @($S3, 'Codificación del Controlador de reportes'),
 @($SN, 'Controllers/ReporteController.cs abre el portal de facturación a todos los perfiles (los clientes ven solo sus pedidos; los perfiles con reportes ven todos) y protege el listado de pedidos con la opción 011:'),
 @($SN, 'public ActionResult Index() { if (PermisoMenuAttribute.Puede(this, OpcionReportes)) { ViewBag.Pedidos = pedidoRepository.ListarTodos(); } else { CuentaAutenticada cuenta = Session["Cuenta"] as CuentaAutenticada; ViewBag.Pedidos = cuenta != null ? pedidoRepository.ListarPorCliente(cuenta.CodCliente) : new List<PedidoListado>(); } return View(); }'),
 @($S3, 'Filtros del reporte de pedidos'),
 @($SN, 'El reporte de pedidos confirmados admite filtrar por día, por documento (cédula o pasaporte), por tipo de helado, por tipo de cono y por cliente; los filtros viajan como parámetros y el repositorio construye el WHERE dinámico con consultas parametrizadas, de modo que el reporte impreso refleja exactamente la búsqueda. Los filtros se ocultan al imprimir.'),
 @($S3, 'Funcionamiento de los reportes'),
 @($SD, 'IMAGEN:facturacion_portal.png'),
 @($SD, 'Ilustración. Portal de facturación con combobox de pedidos.'),
 @($SD, 'IMAGEN:factura.png'),
 @($SD, 'Ilustración. Factura del pedido (tipo factura, lista para imprimir).'),
 @($SD, 'IMAGEN:pedidos_reporte.png'),
 @($SD, 'Ilustración. Reporte de pedidos con filtros de búsqueda.'),
 @($SD, 'IMAGEN:catalogo_reporte.png'),
 @($SD, 'Ilustración. Reporte del catálogo del menú.'),
 @($S1, 'Implementación del Menú Dinámico: Opciones de perfil (SIHM GR02)'),
 @($SN, 'La barra de menú del aplicativo se genera desde la base de datos: XESIS_SISTE define las pestañas (Pedidos, Catálogo, Seguridad, Reportes, Ayuda) y XEOPC_OPCIO las opciones. La pantalla «Opciones de perfil» dibuja un árbol por categorías (Administración de tablas, Procesos, Reportes y General) con un interruptor por opción, y guarda los permisos del perfil con retiro lógico por fechas.'),
 @($SN, 'Models/MenuRepository.cs lee el árbol y guarda los permisos en una transacción (retira con XEOXP_FECRET las opciones desmarcadas y agrega las nuevas); el filtro PermisoMenuAttribute verifica en cada petición que la opción esté asignada a algún perfil activo de la cuenta, denegando el acceso por precaución si la base no responde.'),
 @($SD, 'IMAGEN:opciones.png'),
 @($SD, 'Ilustración. Opciones de perfil en árbol por categorías con interruptores.'),
 @($S1, 'Implementación de la Asignación de Perfiles en tiempo real (SIHM GR02)'),
 @($SN, 'La asignación de perfiles trabaja sobre las tablas HECUE_CUENTA (cuenta), XEPER_PERFI (perfil) y XEUXP_USUPE (cuenta - perfil). La pantalla muestra dos tablas (cuentas asignadas y no asignadas) con búsqueda y paginación, botones centrales para mover la cuenta seleccionada y botones de movimiento masivo: cada movimiento se envía al servidor en el instante y las tablas se recargan, de modo que la cuenta pasa en tiempo real de una lista a la otra.'),
 @($SN, 'Reglas del módulo: cada cuenta conserva un único perfil activo (asignar uno nuevo cierra el anterior con fecha de retiro), retirar marca la fecha de retiro sin borrar la fila, y la cuenta en sesión no puede quitarse su propio perfil activo (protección contra el auto-bloqueo, validada también en el servidor).'),
 @($SN, 'Models/UsuarioPerfilRepository.cs guarda los cambios en una transacción y Controllers/AsignarPerfilController.cs expone ObtenerListas (JSON con búsqueda y paginación) y Guardar (add/remove con token anti-falsificación):'),
 @($SN, 'public bool GuardarCambiosAsignacion(string clavePerfil, List<string> agregar, List<string> retirar) { using (SqlConnection conexion = ConexionBD.Obtener()) using (SqlTransaction transaccion = conexion.BeginTransaction()) { try { foreach (string clave in retirar) { Ejecutar(conexion, transaccion, SqlRetirar, clave, clavePerfil); } foreach (string clave in agregar) { Asignar(conexion, transaccion, clave, clavePerfil); } transaccion.Commit(); return true; } catch { transaccion.Rollback(); throw; } } }'),
 @($SD, 'IMAGEN:asignar.png'),
 @($SD, 'Ilustración. Asignación de perfiles en tiempo real con dos tablas y botones de acción.'),
 @($S1, 'Implementación de los Códigos Automáticos (SIHM GR02)'),
 @($SN, 'Todo el aplicativo evita que el usuario digite códigos: el servidor los genera y garantiza que no se dupliquen. Models/GeneradorCodigos.cs produce el código de referencia con las primeras letras del nombre y avanza combinaciones si existe (Chicle - HEL-CHI; si existe, HEL-CHO...), y Models/GeneradorUsuario.cs aplica la misma idea a los usuarios de acceso (dos primeras letras del nombre + apellido, con contador incremental).'),
 @($SN, 'Los códigos de perfil se generan con cinco letras (Repartidor - REPAR) y el controlador muestra la vista previa por JSON mientras se escribe la descripción, aunque el código definitivo siempre lo recalcula el servidor al guardar.'),
 @($S1, 'Recomendaciones'),
 @($SN, 'Se recomienda mantener las consultas parametrizadas y las transacciones como estándar del proyecto, ampliar las pruebas del guardado en tiempo real de la asignación de perfiles y de la confirmación de pedidos, y mantener actualizado el catálogo de imágenes del menú.'),
 @($SN, 'Se recomienda registrar en la tabla HEEVE_EVENTO la auditoría completa de las operaciones del negocio (quién confirmó, quién asignó o retiró cada perfil, con fecha y acción) para fortalecer la trazabilidad.'),
 @($SN, 'Se recomienda continuar la evolución del sistema con nuevos módulos del negocio (por ejemplo, pagos y delivery) apoyándose en la arquitectura MVC con repositorios ADO.NET ya establecida, sin comprometer la estabilidad ni la seguridad del aplicativo.')
)

# ---------- 5. Insertar ----------
$total = $contenido.Count
for ($k = 0; $k -lt $total; $k++) {
    $estilo = $contenido[$k][0]
    $texto = $contenido[$k][1]
    $r.Text = $texto + [char]13
    try { $r.set_Style($estilo) } catch { }
    $r.Collapse(0) | Out-Null
}
"contenido insertado: $total parrafos"; [IO.File]::WriteAllText("$env:TEMP\opencode\reb_fase3.txt", "ok")

# ---------- 6. Imagenes ----------
$insertadas = 0
foreach ($p in $doc.Paragraphs) {
    $t = $p.Range.Text.Trim()
    if ($t.StartsWith('IMAGEN:')) {
        $archivo = $t.Substring(7).Trim()
        $ruta = Join-Path $CAPS $archivo
        if (Test-Path $ruta) {
            $r2 = $p.Range
            $r2.MoveEnd(1, -1) | Out-Null
            $r2.Text = ""
            $forma = $r2.InlineShapes.AddPicture($ruta, $false, $true)
            if ($forma.Width -gt 430) { $forma.Height = $forma.Height * (430 / $forma.Width); $forma.Width = 430 }
            $p.Range.ParagraphFormat.Alignment = 1
            $insertadas++
        } else {
            $r2 = $p.Range; $r2.MoveEnd(1, -1) | Out-Null; $r2.Text = '[captura no disponible]'
        }
    }
}
"imagenes insertadas: $insertadas"; [IO.File]::WriteAllText("$env:TEMP\opencode\reb_fase4.txt", "ok")

# ---------- 7. TOC y guardar ----------
foreach ($toc in $doc.TablesOfContents) { $toc.Update() | Out-Null }
$w.ScreenUpdating = $true
$doc.SaveAs2((Resolve-Path "05. DOCUMENTACION").Path + "\REPORTES_SIHM_WEBMONSTER_GR02.docx")
$doc.Close($true)
$w.Quit()
[IO.File]::WriteAllText("$env:TEMP\opencode\doc_rebuild_ok.txt", 'ok')
'DOC RECONSTRUIDO'
