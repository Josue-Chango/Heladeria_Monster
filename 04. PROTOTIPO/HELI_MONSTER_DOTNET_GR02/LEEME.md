# LEEME — WebMonster: Sistema Integral de la Heladería Master Monster (SIHM GR02)

Aplicativo web **ASP.NET MVC 5 (.NET Framework 4.7.2) + SQL Server** desarrollado a partir
del enunciado del caso, el ERS (`ERS_SIHM_GR02_CORREGIDO.docx`), el ECUD y los diagramas
UML del repositorio. La arquitectura y los módulos de Seguridad están portados del
proyecto de referencia `04. PROTOTIPO\referencia\ASIGNAR_DOTNET_SQL_GR02`
(ASP.NET MVC 5 + SQL Server), adaptados al dominio de la heladería.

## 1. Estructura

```
HELI_MONSTER_DOTNET_GR02\
├── HelMonster.sln               Solución (proyecto WebMonster)
├── packages\                    Paquetes NuGet (MVC 5.2.9, Razor 3.2.9...)
├── database\                    Scripts SQL de instalación (SQL Server)
└── WebMonster\                  Aplicativo MVC
    ├── App_Start\               RouteConfig, FiltroAutenticacion, PermisoMenu
    ├── Controllers\             Account, Bienvenida, Pedido, Helado, Cono,
    │                            Extra, Cliente, AsignarPerfil, MenuDinamico, Reporte
    ├── Models\                  Repositorios ADO.NET (ConexionBD, MenuRepository,
    │                            CuentaRepository, CatalogoRepository, PedidoRepository...)
    ├── Views\                   Razor (layout + menú dinámico + módulos)
    ├── Content\                 CSS (tema fresa/chocolate de la heladería)
    ├── Scripts\                 JS (login, barra de menú, tabpage, pedido, AJAX)
    └── resources\               Logo, marcador de foto y catálogo SVG
```

## 2. Instalación

1. **Base de datos** — Ejecutar en SQL Server (SSMS) en orden:
   1. `database\01_ddl_heladeria_sqlserver.sql` (crea la base `sihm_gr02` y las tablas HE\* y XE\*)
   2. `database\02_datos_catalogo_sqlserver.sql` (catálogo del menú)
   3. `database\03_seguridad_datos_sqlserver.sql` (perfiles, opciones, cuentas)
   4. `database\04_datos_prueba_pedidos_sqlserver.sql` (pedidos de prueba, opcional)
2. **Cadena de conexión** — `WebMonster\Web.config` → `HelMonster`
   (`Data Source=localhost;Initial Catalog=sihm_gr02;Integrated Security=True;`). Ajuste el servidor si corresponde.
3. **Compilar y ejecutar** — Abrir `HelMonster.sln` en Visual Studio y ejecutar `WebMonster`
   (IIS Express). También compila con MSBuild: `msbuild HelMonster.sln /p:Configuration=Debug`.
4. **Iniciar sesión** con las cuentas de prueba:

| Cuenta    | Contraseña | Perfil  | Puede                                            |
|-----------|-----------|---------|---------------------------------------------------|
| `admin`   | `Admin123`   | ADMIN   | Todo el sistema (CRUD, seguridad, reportes)       |
| `cliente1`| `Cliente123` | CLIENTE | Registrar pedido, mis pedidos, factura propia     |
| `vende1`  | `Vende123`   | VENDE   | Pedidos + reportes (sin CRUD de catálogo/seguridad)|

## 3. Módulos implementados

| Opción | Pestaña | Módulo | URL | Código de opción |
|--------|---------|--------|-----|------------------|
| 001 | Pedidos   | Inicio (bienvenida con accesos)        | `/Bienvenida`       |
| 002 | Pedidos   | **Registrar pedido** (formulario index)| `/Pedido`           |
| 003 | Pedidos   | Mis pedidos (consulta por cuenta)      | `/Pedido/MisPedidos`|
| 004 | Catálogo  | CRUD de helados                        | `/Helado`           |
| 005 | Catálogo  | CRUD de conos                          | `/Cono`             |
| 006 | Catálogo  | CRUD de extras                         | `/Extra`            |
| 007 | Catálogo  | Mantenimiento de cuentas (**tab page**: datos + cuenta de usuario; documento opcional: cédula o pasaporte) | `/Cliente` |
| 008 | Seguridad | **Asignar perfiles** (dos tablas con botones Asignar/Retirar) | `/AsignarPerfil`    |
| 009 | Seguridad | **Opciones de perfil** (acordeones con interruptores)  | `/MenuDinamico`     |
| 014 | Seguridad | CRUD de perfiles                       | `/Perfil`           |
| 010 | Reportes  | **Facturación del pedido** (accesible a todos los perfiles; los clientes ven sus pedidos) | `/Reporte` |
| 011 | Reportes  | Reporte de pedidos (con filtros: día, documento, helado, cono, cliente) | `/Reporte/Pedidos`  |
| 012 | Reportes  | Reporte de catálogo                    | `/Reporte/Catalogo` |
| 013 | Ayuda     | Ayuda en línea (módulo en desarrollo)  | —                   |

**Registro propio**: el login incluye «Regístrese aquí»: crea el cliente, su
cuenta y el perfil de usuario por defecto en una sola transacción, con foto de
perfil opcional. El usuario se genera con las dos primeras letras del nombre +
apellido (`jucalero`; si existe se incrementa: `jucalero2`, `jucalero3`...).

**Mi cuenta**: opción del menú del usuario (junto a «Cerrar sesión») para que
cada cuenta edite sus propios datos de facturación, su fotografía de perfil y
su contraseña. El resumen y la factura muestran la foto del pedido y, si no
tiene, la foto de perfil del cliente. Los códigos de perfil se generan con 5
letras y la pantalla «Opciones de perfil» organiza las opciones en árbol por
categorías (Administración de tablas, Procesos, Reportes).

Los reportes se imprimen a PDF con `Ctrl+P → "Guardar como PDF"`, igual que en el
proyecto de referencia (equivalente a las plantillas Jasper del proyecto Java).

## 4. Cumplimiento del ERS

- **CU-001/CU-008** Login y logout contra `HECUE_CUENTA` con hash **PBKDF2 + sal**
  (`Models\HashContrasena.cs`, RNF-SEG-011), respuesta genérica, renovación de sesión.
- **CU-002 a CU-006** Formulario `index` con datos del cliente, fotografía opcional
  (validación de extensión, MIME, 5 MB y *magic bytes*), combobox de helado/cono con
  imagen, extras independientes, token de una sola vez contra el doble envío,
  **transacción atómica** pedido + extras + fotografía + evento (RN-029/030).
- **CU-007** Resumen y factura leídos de la base **solo del cliente autenticado**
  (RF-HEL-034, RN-033/035/038); recargar no crea registros (RN-034).
- **Menú dinámico** — barra generada según los perfiles activos; el filtro
  `PermisoMenuAttribute` protege cada controlador (fail-closed). El administrador
  asigna opciones a perfiles (009) y perfiles a cuentas (008) con retiro lógico.
- **CRUD** con código de referencia generado por el servidor (HEL-/CON-/EXT- + letras
  del nombre), mensajes flash y POST-Redirect-GET (patrón del proyecto de referencia).
- **Trazabilidad** — tabla `HEEVE_EVENTO` registra confirmaciones, fotografías y errores.

## 5. Notas

- El prefijo de las tablas sigue el modelo físico del MER: `HE*` (heladería) y las
  tablas de Seguridad `XE*` del menú dinámico (`XESIS`, `XEOPC`, `XEOXP`, `XEPER`, `XEUXP`).
- Las imágenes del catálogo provienen del apartado de recursos del prototipo
  sin MVC (`referencia\HELADERIA_CHANGO_JOSUE_SINMVC_DOTNET\resource`) y siguen
  la nomenclatura del ERS 8.2.4 (`resources\catalogo\helado_chicle.jpg`,
  `cono_vainilla.jpg`, `extra_galletas.jpg`, ...). También hay ilustraciones SVG
  (`*.svg`) como alternativa; ambas aparecen en el combobox del CRUD.
- Las fotografías de perfil se almacenan en `resources\fotos_clientes\` con nombre
  seguro generado por el servidor y referencia en `HEFOT_FOTOGRAFIA` (RN-022/032).
