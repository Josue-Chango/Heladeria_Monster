$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$docPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.docx").Path
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$w.DisplayAlerts = 0
$w.ScreenUpdating = $false
$doc = $w.Documents.Open($docPath)

# ============ PASADA 1: reemplazos globales por parrafo ============
$globales = @(
    @("SIGH GR02", "SIHM GR02"),
    @("SIGH_GR02", "SIHM_GR02"),
    @("SIGH", "SIHM"),
    @("sigh_gr02", "sihm_gr02"),
    @("SighGrab02", "HelMonster"),
    @("WebConMVCDotnet", "WebMonster"),
    @("Gr1.MonsterUniversity.login", "WebMonster"),
    @("Monster University", "Heladeria Master Monster"),
    @("Sistema de Matrículas", "Sistema Integral de Heladería"),
    @("matrículas universitarias", "pedidos de la heladería"),
    @("proceso de matriculación universitaria", "registro de pedidos"),
    @("proceso de matriculación", "registro de pedidos"),
    @("bd_sys", "sihm_gr02"),
    @("MySQL", "SQL Server"),
    @("Entity Framework", "ADO.NET"),
    @("PEDEP_DEPAR", "HEHEL_HELADO"),
    @("PEDEP", "HEHEL"),
    @("PECAR_CARGO", "HECON_CONO"),
    @("PECAR", "HECON"),
    @("PEPER_PERSO", "HECLI_CLIENTE"),
    @("PEPER", "HECLI"),
    @("PEACA_ACADE", "HEFOT_FOTOGRAFIA"),
    @("PEACA", "HEFOT"),
    @("PEFAM_FAMIL", "HECUE_CUENTA"),
    @("PEFAM", "HECUE"),
    @("PEGEN_GENERO", "XESIS_SISTE"),
    @("PEGEN", "XESIS"),
    @("PEESC_ESTCIV", "XEOPC_OPCIO"),
    @("PEESC", "XEOPC"),
    @("XEUSU_USUAR", "HECUE_CUENTA"),
    @("XEUSU_PASWD", "HECUE_USUARI"),
    @("XEUSU_LOGIN", "HECUE_CUENTA"),
    @("XEUSU", "HECUE"),
    @("XEEST_ESTAD", "HECUE_CUENTA"),
    @("JasperReports", "vistas Razor de impresión"),
    @("Crystal Reports", "vistas Razor de impresión"),
    @("FastReport", "vistas Razor de impresión"),
    @(".frx", ".cshtml de impresión"),
    @("DEPARTAMENTO", "HEHEL_HELADO"),
    @("Departamento", "Helado"),
    @("departamento", "helado"),
    @("Departamentos", "Helados"),
    @("departamentos", "helados"),
    @("CARGO", "HECON_CONO"),
    @("Cargo", "Cono"),
    @("cargo", "cono"),
    @("Cargos", "Conos"),
    @("cargos", "conos"),
    @("Empleado", "Cliente"),
    @("empleado", "cliente"),
    @("Empleados", "Clientes"),
    @("empleados", "clientes")
)

$total = $doc.Paragraphs.Count
$modificados = 0
$i = 0
foreach ($parrafo in $doc.Paragraphs) {
    $i++
    $rango = $parrafo.Range
    $texto = $rango.Text
    if ([string]::IsNullOrWhiteSpace($texto)) { continue }
    if ($rango.InlineShapes.Count -gt 0) { continue }  # no tocar parrafos con imagenes incrustadas

    $nuevo = $texto
    foreach ($par in $globales) {
        if ($nuevo.IndexOf($par[0], [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
            $nuevo = $nuevo.Replace($par[0], $par[1]).Replace($par[0].ToLower(), $par[1]).Replace($par[0].ToUpper(), $par[1].ToUpper())
        }
    }
    if ($nuevo -ne $texto) {
        $r2 = $parrafo.Range
        $r2.MoveEnd(1, -1) | Out-Null
        $r2.Text = $nuevo
        $modificados++
    }
    if (($i % 1000) -eq 0) { Write-Host "progreso: $i / $total" }
}
"W1b: parrafos modificados: $modificados de $total"

# ============ PASADA 2: reescritura narrativa por indice ============
$mapa = @{
    103 = "El presente documento tiene como prop�sito describir y documentar el proceso de desarrollo e implementaci�n del Sistema Integral de la Helader�a Master Monster (SIHM), enfoc�ndose en el registro y consulta de pedidos personalizados, la administraci�n del cat�logo del men� y la seguridad de acceso por perfiles."
    104 = "El registro y la consulta de pedidos constituyen el n�cleo del negocio de la helader�a: cada confirmaci�n guarda qui�n pidi�, qu� sabor de helado y de cono eligi� y qu� extras a�adi�, y la administraci�n del cat�logo mantiene vigente el men� que alimenta el formulario de pedidos."
    105 = "Este sistema web ha sido desarrollado bajo el patr�n de arquitectura Modelo-Vista-Controlador (MVC), utilizando ASP.NET MVC 5 (C#), Vistas Razor y acceso a datos ADO.NET sobre SQL Server (base sihm_gr02). Sus m�dulos principales son el registro de pedidos, el mantenimiento del cat�logo (helados, conos y extras), el mantenimiento de cuentas con Tab Page, los reportes de impresi�n, la asignaci�n de perfiles en tiempo real y la gesti�n de cuentas de usuario."
    106 = "El desarrollo integr� varias capas:"
    107 = "Capa de Presentaci�n (Vistas Razor): formulario index de pedidos con datos de facturaci�n, combobox de sabores con imagen, casillas de extras independientes, pantallas de registro y edici�n de cuenta (Mi cuenta), y tablas de listado en los mantenimientos."
    108 = "Capa de Control (Controladores C#): implementaci�n de la l�gica que procesa las peticiones HTTP (GET/POST), valida los datos en el servidor y coordina las transacciones."
    109 = "Capa de Acceso a Datos (Repositorios ADO.NET y Modelos): consultas SQL parametrizadas y transacciones at�micas contra SQL Server, con generaci�n autom�tica de c�digos y hash PBKDF2 para las contrase�as."
    110 = "Se concluye que la correcta implementaci�n de estos m�dulos garantiza la integridad, trazabilidad y disponibilidad de la informaci�n del negocio: cada pedido confirmado queda registrado con su cliente, su helado, su cono y sus extras, y el acceso queda gobernado por perfiles administrados en tiempo real."
    112 = "En el desarrollo de aplicaciones web orientadas al comercio, los mecanismos de autenticaci�n y de gesti�n de perfiles han desempe�ado un papel esencial para garantizar la seguridad de los sistemas y la protecci�n de los datos de los clientes. En una helader�a que toma pedidos personalizados, el acceso seguro a las funcionalidades internas es indispensable para preservar la integridad y confidencialidad de la informaci�n del negocio."
    113 = "Con la adopci�n de arquitecturas modernas basadas en formularios de acceso y validaci�n en el servidor, los sistemas web incorporaron progresivamente buenas pr�cticas como la separaci�n por capas y el patr�n Modelo-Vista-Controlador (MVC). El aplicativo WebMonster sigue esas pr�cticas con ASP.NET MVC 5, C# y ADO.NET conectado a SQL Server, donde se almacenan cuentas, perfiles, cat�logo del men� y pedidos."
    114 = "En este proyecto, el m�dulo de acceso se construye siguiendo dichas pr�cticas: valida las credenciales de las cuentas registradas contra el hash almacenado, asigna los perfiles que determinan los m�dulos visibles y gestiona las sesiones. Adem�s, los clientes pueden registrarse por s� mismos: el sistema genera su usuario de acceso, crea su cuenta con su perfil por defecto y acepta una fotograf�a opcional."
    115 = "Previo a la implementaci�n de los m�dulos se defini� la estructura general del sistema bajo la arquitectura MVC, separando la interfaz de usuario (Vistas Razor), la l�gica de negocio (Controladores C#) y el acceso a datos (Repositorios ADO.NET). Esta organizaci�n permiti� construir un sistema escalable y adaptable al cat�logo y a los perfiles de la helader�a."
    117 = "La implementaci�n del control de acceso dentro del proyecto es fundamental para garantizar la seguridad, el control de los pedidos y la correcta administraci�n de las cuentas que interact�an con el sistema. El administrador asigna en tiempo real los perfiles que determinan los m�dulos visibles, y los clientes solo ven los suyos."
    118 = "Este m�dulo permite verificar la identidad de los usuarios mediante el usuario de acceso y el hash de la contrase�a almacenado en la base de datos, y habilita los perfiles que determinan las acciones permitidas dentro de la plataforma. Gracias a este control, la helader�a administra de forma selectiva el acceso a los mantenimientos, los reportes y los pedidos."
    119 = "La construcci�n del sistema bajo el patr�n MVC, con tecnolog�as del entorno .NET (ASP.NET MVC, Vistas Razor, Controladores C# y ADO.NET), proporciona una estructura organizada y escalable que facilita el mantenimiento y la evoluci�n del aplicativo: separa la presentaci�n, la l�gica de negocio y el acceso a datos, y permite integrar nuevos m�dulos del negocio sin comprometer la estabilidad ni la seguridad."
    121 = "Desarrollar un sistema web integral para la Helader�a Master Monster implementado bajo el patr�n Modelo-Vista-Controlador (MVC) y utilizando ASP.NET MVC (C#), Vistas Razor y ADO.NET con SQL Server (base sihm_gr02), con el fin de registrar pedidos personalizados, administrar el cat�logo del men�, imprimir reportes y controlar el acceso mediante perfiles asignados en tiempo real."
    123 = "Dise�o y Estructuraci�n de la Base de Datos: dise�ar el esquema sihm_gr02 con las tablas del negocio (HECLI_CLIENTE, HECUE_CUENTA, HEPED_PEDIDO, HEHEL_HELADO, HECON_CONO, HEEXT_EXTRA, HEPXE_PEDIDO_EXTRA, HEFOT_FOTOGRAFIA, HEEVE_EVENTO) y de seguridad del men� din�mico (XESIS_SISTE, XEOPC_OPCIO, XEOXP_OPCPE, XEPER_PERFI, XEUXP_USUPE)."
    124 = "Implementaci�n de la Interfaz: formulario index de pedidos con datos de facturaci�n, combobox de sabores con imagen, casillas de extras independientes, fotograf�a opcional y pantalla de registro de cuentas con usuario generado autom�ticamente."
    125 = "Desarrollo de la L�gica del Negocio: controladores C# con validaci�n en el servidor, transacciones at�micas para la confirmaci�n de pedidos, generaci�n autom�tica de c�digos (HEL-, CON-, EXT-), hash PBKDF2 para las contrase�as y registro de eventos de trazabilidad."
    126 = "Control de Acceso por Perfil: men� din�mico generado desde las asignaciones perfil-opci�n (XEOXP_OPCPE) y cuenta-perfil (XEUXP_USUPE), con el filtro PermisoMenu y la pantalla de Asignaci�n de Perfiles en tiempo real con botones de asignaci�n y retiro masivo."
    140 = "ADO.NET y Repositorios"
    141 = "ADO.NET es la tecnolog�a nativa de acceso a datos de .NET. El proyecto la utiliza mediante repositorios en la carpeta Models que concentran las consultas SQL parametrizadas (SqlConnection, SqlCommand, SqlDataReader y SqlTransaction) y traducen cada m�dulo a operaciones claras sobre SQL Server."
    142 = "Repositorios: cada m�dulo tiene su clase de acceso a datos (CatalogoRepository, ClienteRepository, CuentaRepository, PedidoRepository, MenuRepository, UsuarioPerfilRepository, ReportesRepository), lo que mantiene el SQL organizado, seguro y reutilizable."
    143 = "Transacciones: la confirmaci�n de un pedido guarda cliente, pedido, extras, fotograf�a y evento de trazabilidad en una �nica SqlTransaction; si alguna operaci�n falla se revierte todo y no queda un pedido parcial."
    144 = "SQL Server (Sistema Gestor de Base de Datos)"
    145 = "El sistema utiliza SQL Server como Sistema Gestor de Bases de Datos Relacional para la persistencia de los datos en la base sihm_gr02, elegido por su:"
    147 = "Integraci�n con .NET: la conexi�n se establece con System.Data.SqlClient mediante la cadena de conexi�n HelMonster configurada en el archivo Web.config del proyecto."
    149 = "Cadena de Conexi�n: definida en Web.config, apunta a la base sihm_gr02 (Data Source=localhost;Initial Catalog=sihm_gr02) y permite a los repositorios ejecutar las operaciones del sistema de forma directa y segura."
    150 = "Repositorios y transacciones: act�an como capa de abstracci�n entre los controladores y la base, garantizando que las escrituras cr�ticas sean at�micas."
    151 = "Esta integraci�n es fundamental para la autenticaci�n de las cuentas (contrase�as protegidas con hash PBKDF2 y sal) y para la ejecuci�n de las operaciones del negocio."
    159 = "1. Construcci�n de la base de datos del sistema (sihm_gr02)"
    161 = "Ejecutar SQL Server Management Studio y conectarse al servidor local (por ejemplo, localhost con la instancia MSSQLSERVER)."
    163 = "Asignar el nombre sihm_gr02 a la base de datos."
    165 = "Confirmar la creaci�n y ejecutar despu�s los scripts 01 a 04 de la carpeta database del proyecto (DDL, cat�logo del men�, seguridad del men� din�mico y datos de prueba)."
    446 = "2. Creaci�n del proyecto web WebMonster (ASP.NET MVC)"
    449 = "Seleccionar: File - New Project - Web - ASP.NET Web Application (.NET Framework) - MVC."
    450 = "Asignar el nombre del proyecto: WebMonster."
    451 = "Seleccionar la base de datos a usar: sihm_gr02, referenciada por la cadena de conexi�n HelMonster de Web.config."
    472 = "Implementaci�n de Login y Registro de cuentas"
    473 = "Con la finalidad de controlar el acceso a la helader�a se implement� la pantalla de inicio de sesi�n contra la tabla HECUE_CUENTA, con verificaci�n de la contrase�a mediante hash PBKDF2 con sal y respuesta gen�rica ante credenciales incorrectas; adem�s, la pantalla incluye un apartado de registro con el que un cliente crea su cuenta, su perfil por defecto y una fotograf�a opcional en una �nica transacci�n, y al confirmar el sistema le muestra el usuario de acceso generado."
    1634 = "Implementaci�n del Mantenimiento de Helados (SIHM GR02)"
    1635 = "Con la finalidad de administrar el cat�logo de sabores de helado (HEHEL_HELADO) del men� del pedido, se implement� el mantenimiento CRUD dentro del aplicativo web ASP.NET MVC desarrollado con C# (WebMonster). La pantalla lista las opciones con su imagen, permite crear, editar y eliminar, y el c�digo de referencia se genera autom�ticamente a partir del nombre con el prefijo HEL-. El combobox de im�genes muestra solo im�genes de helados y adem�s permite subir una imagen nueva desde el equipo."
    1637 = "El script database\02_datos_catalogo_sqlserver.sql registra el cat�logo inicial del men� (Chicle, Menta, Vainilla y Almendras como helados; Vainilla, Chocolate y Mixto como conos; Queso, Pasas, Grageas y Galletas como extras) �nicamente si no existe, por lo que puede ejecutarse varias veces sin duplicar datos."
    1654 = "Models/OpcionCatalogo.cs: entidad compartida del cat�logo con los atributos Codigo, CodRef, Nombre, Imagen y Activo."
    1655 = "Models/CatalogoRepository.cs: repositorio con las operaciones del CRUD (Listar, ListarActivos, BuscarActivo, Existe, ExisteCodref, GenerarCodref, Insertar, Actualizar, Eliminar) para las tres tablas del cat�logo."
    2374 = "Implementaci�n del Mantenimiento de Conos (SIHM GR02)"
    2375 = "Con la finalidad de administrar el cat�logo de sabores de cono (HECON_CONO) del men� del pedido, se desarroll� el mantenimiento de conos reutilizando la infraestructura del cat�logo: el mismo repositorio base cubre la tabla HECON_CONO con el prefijo CON- en la generaci�n de c�digos, y la vista comparte el parcial _CrudCatalogo con el filtro de im�genes propio de la pesta�a."
    2377 = "El script database\02_datos_catalogo_sqlserver.sql tambi�n carga los conos iniciales (Vainilla, Chocolate y Mixto) �nicamente si no existen, sin modificar los datos cargados previamente."
    3128 = "Implementaci�n del Mantenimiento de Cuentas con Tab Page (SIHM GR02)"
    3129 = "Con la finalidad de organizar la informaci�n de los clientes de la helader�a, se implement� el mantenimiento de cuentas con Tab Page (p�ginas de pesta�as) replicando el m�dulo del proyecto de referencia: la pesta�a 1 concentra los datos del cliente (HECLI_CLIENTE), la pesta�a 2 la cuenta de usuario (usuario, contrase�a con hash PBKDF2 y estado en HECUE_CUENTA) y la pesta�a 3 el listado con el conteo de pedidos."
    3132 = "El script database\01_ddl_heladeria_sqlserver.sql crea las tablas del m�dulo en la base sihm_gr02; la columna HECLI_CEDULA admite c�dula de 10 d�gitos o pasaporte, es opcional y tiene un �ndice �nico filtrado que ignora los valores nulos."
    3160 = "Siguiendo la arquitectura MVC del aplicativo, el m�dulo se agreg� a las carpetas existentes del proyecto WebMonster:"
    4563 = "Implementaci�n de los Reportes de Impresi�n (SIHM GR02)"
    4564 = "Finalizado el mantenimiento de cuentas, la misma soluci�n se ampli� con el subsistema de reportes de impresi�n del aplicativo. El equivalente de los PDF se resolvi� con vistas Razor de impresi�n: cada reporte abre una p�gina con el dise�o final (factura del pedido, listado de pedidos y cat�logo) y el PDF se obtiene con el di�logo de impresi�n del navegador (Ctrl+P, Guardar como PDF)."
    4566 = "Los reportes no necesitan tablas nuevas: consultan HECLI_CLIENTE, HEPED_PEDIDO, HEHEL_HELADO, HECON_CONO, HEPXE_PEDIDO_EXTRA y HEFOT_FOTOGRAFIA. El portal de facturaci�n lista los pedidos en un combobox (los clientes ven solo los suyos y los perfiles con reportes ven todos) y el reporte de pedidos incluye filtros por d�a, documento, tipo de helado, tipo de cono y cliente."
    4608 = "La soluci�n WebMonster conserva el mismo proyecto ASP.NET MVC 5 (.NET Framework 4.7.2) con System.Data.SqlClient; no se agregaron paquetes adicionales, ya que los reportes son vistas Razor con una hoja de estilos de impresi�n propia (Content\reportes.css)."
    5767 = "Implementaci�n de la Asignaci�n de Perfiles en tiempo real (SIHM GR02)"
    5768 = "Con la finalidad de administrar los perfiles de las cuentas del Subsistema de Seguridad, se implement� una pantalla de asignaci�n en tiempo real que trabaja sobre las tablas HECUE_CUENTA (cuenta), XEPER_PERFI (perfil) y XEUXP_USUPE (cuenta - perfil): al pulsar Asignar o Retirar, el cambio se guarda de inmediato y la cuenta pasa en el momento de una lista a la otra. Tambi�n existen los botones Asignar todas y Retirar todas, y la cuenta en sesi�n no puede quitarse su perfil activo (protecci�n contra el auto-bloqueo)."
    6840 = "Implementaci�n del Registro de Cuentas y Mi Cuenta (SIHM GR02)"
    6841 = "Para que los clientes accedan por s� mismos al sistema, el login incluye un apartado de registro: crea el cliente (HECLI_CLIENTE), su cuenta con la contrase�a protegida como hash PBKDF2 con sal (HECUE_CUENTA), le asigna el perfil de usuario por defecto en XEUXP_USUPE y acepta una fotograf�a de perfil opcional, todo en una �nica transacci�n. Tras confirmar, el sistema muestra al usuario el usuario de acceso generado."
    6845 = "Models/GeneradorUsuario.cs: genera el usuario de acceso con las dos primeras letras del nombre m�s el apellido, en min�sculas y sin tildes (jucalero); si ya existe lo incrementa con un n�mero (jucalero2, jucalero3...)."
    6936 = "Se concluye que la gesti�n de cuentas y perfiles constituye un proceso fundamental para verificar la identidad de quienes acceden a la helader�a (clientes, vendedores y administradores), y que el men� din�mico garantiza que cada rol utilice �nicamente los m�dulos que el administrador le asign�."
    6938 = "El desarrollo de la pr�ctica permiti� comprender de manera m�s clara el funcionamiento de las transacciones at�micas de SQL Server, empleadas para que la confirmaci�n de un pedido (cliente, extras, fotograf�a y evento de trazabilidad) se guarde completa o no se guarde, sin dejar registros parciales."
    6940 = "La implementaci�n del men� din�mico basado en perfiles mejora significativamente la seguridad del sistema, pues restringe los m�dulos visibles por rol y centraliza los permisos en las tablas XEOXP_OPCPE y XEUXP_USUPE, con asignaci�n en tiempo real, retiro l�gico por fechas y protecci�n contra el auto-bloqueo."
}

$aplicados = 0
foreach ($indice in ($mapa.Keys | Sort-Object { [int]$_ })) {
    if ([int]$indice -gt $doc.Paragraphs.Count) { continue }
    $rango = $doc.Paragraphs.Item([int]$indice).Range
    $rango.MoveEnd(1, -1) | Out-Null
    $rango.Text = $mapa[$indice]
    $aplicados++
}
"W2: parrafos narrativos reescritos: $aplicados"

foreach ($toc in $doc.TablesOfContents) { $toc.Update() | Out-Null }
$w.ScreenUpdating = $true
$doc.Save()
$doc.Close($true)
$w.Quit()
[IO.File]::WriteAllText("$env:TEMP\opencode\doc_ok.txt", "ok")
"DOC TERMINADO"
