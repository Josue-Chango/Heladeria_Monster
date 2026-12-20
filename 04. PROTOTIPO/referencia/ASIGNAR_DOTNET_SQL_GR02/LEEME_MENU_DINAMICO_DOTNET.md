# LEEME — Módulo Menú Dinámico (.NET + SQL Server)

Port del módulo **Menú Dinámico** del aplicativo **ASIGNAR_JAVA_MySQL_GR02**
(Java EE + MySQL) al aplicativo **ASIGNAR_DOTNET_SQL_GR02**
(`WebConMVCDotnet`, ASP.NET MVC 5 + SQL Server), implementado como un
**módulo nuevo**: no se modificó el comportamiento de ninguna clase, vista o
script ya existente (solo integraciones puntuales listadas en la sección 5).

Incluye además el módulo **Cuentas de Usuario** (port del `CuentaDAO.java` /
`CuentaEmpleadoController.java`): la pestaña «Cuenta de Usuario» del Tab Page
de Empleados y el login por usuario generado (`XEUSU_LOGIN`, Ej.: `jchango`,
`amcalero`). Ver la sección 6.

## 1. Equivalencia Java → .NET

| Java (ASIGNAR_JAVA_MySQL_GR02)                    | .NET (este módulo)                                        |
| ------------------------------------------------- | --------------------------------------------------------- |
| `MenuDAO.obtenerArbol(clavePerfil)`               | `MenuRepository.ObtenerArbol(clavePerfil)`                |
| `MenuDAO.guardarPermisos(clavePerfil, seleccion)` | `MenuRepository.GuardarPermisos(clavePerfil, seleccion)`  |
| `SistemaMenu` / `OpcionMenu`                      | `SistemaMenu` / `OpcionMenu` (paquete `Models`)           |
| `EnlacesMenu` (util)                              | `EnlacesMenu` (static class en `Models`)                  |
| `PermisosMenu.denegar(...)`                       | Filtro `[PermisoMenu("NNN")]` en `App_Start`              |
| `MenuDinamicoController` (Servlet)                | `MenuDinamicoController` (MVC)                            |
| Vista `menu_dinamico.jsp` + `js/menu_dinamico.js` | Vista `MenuDinamico/Gestionar.cshtml` + `Scripts/menu_dinamico.js` |
| Vista `menu_principal.jsp`                        | Vista `MenuDinamico/MenuUsuario.cshtml`                   |
| Vista `en_desarrollo.jsp`                         | Vista `MenuDinamico/EnDesarrollo.cshtml`                  |
| Fragmento `menu_barra.jsp` + `js/menu_barra.js`   | Parcial `Views/Shared/_MenuDinamico.cshtml` + `Scripts/menu_barra.js` |
| Login guarda `permisosMenu`                       | `AccountController` guarda `Session["PermisosMenu"]`      |

Las **tablas son las mismas del diagrama de Seguridad** que ya usaba el
proyecto .NET: `XESIS_SISTE`, `XEOPC_OPCIO`, `XEOXP_OPCPE`, `XEPER_PERFI` y
`XEUXP_USUPE`. No se creó ninguna tabla nueva.

## 2. Archivos agregados

```
Models/SistemaMenu.cs                      DTO sistema del menú
Models/OpcionMenu.cs                       DTO opción del menú
Models/MenuRepository.cs                   Árbol, permisos y menú del usuario
Models/EnlacesMenu.cs                      Código de opción -> módulo del aplicativo
Models/GeneradorLogin.cs                   Usuario de acceso: iniciales + apellido
Models/CuentaUsuario.cs                    Estado de la cuenta del empleado
Models/CuentaRepository.cs                 Crear cuenta / cambiar contraseña
Controllers/MenuDinamicoController.cs      Controlador del módulo
Controllers/CuentaEmpleadoController.cs    Endpoint de la pestaña «Cuenta de Usuario»
App_Start/PermisoMenuAttribute.cs          Control de acceso por opción (fail-closed)
Views/MenuDinamico/Gestionar.cshtml        Pantalla de permisos por perfil
Views/MenuDinamico/MenuUsuario.cshtml      Menú generado según el usuario
Views/MenuDinamico/EnDesarrollo.cshtml     Pantalla «Módulo en desarrollo»
Views/Shared/_MenuDinamico.cshtml          Parcial de la barra de menú (navbar)
Content/menu_dinamico.css                  Estilos del módulo
Scripts/menu_dinamico.js                   AJAX de la pantalla de permisos
Scripts/menu_barra.js                      Desplegables de la barra
database/08_menu_dinamico_datos_sqlserver.sql   Datos del menú (idempotente)
database/10_menu_pestannas_sqlserver.sql        Pestañas del menú (idempotente)
database/11_login_usuarios_sqlserver.sql        Tabla XEUSU_LOGIN + usuarios generados
```

## 3. Instalación

1. (Ya aplicado si usó los scripts 01-07) Asegurar las tablas de Seguridad.
2. Ejecutar en SQL Server: `database/08_menu_dinamico_datos_sqlserver.sql`
   y luego `database/10_menu_pestannas_sqlserver.sql`.
   - El 08 registra los sistemas (S/P/R) y las opciones 005-008 de los
     módulos reales, y asigna permisos de prueba (ADMIN / MEDICO / USUARIO).
   - El 10 reorganiza el menú en **pestañas** como la maqueta:
     **Archivo / Personal / Finanzas / Seguridad / Gestión Hospitalaria /
     Ayuda**, cada una con secciones (Administración de tablas básicas,
     Procesos, Reportes) y sus opciones.
   - Renombra el apartado de permisos a **Opciones (Asignar a Perfil)**
     (Seguridad) y asigna las opciones nuevas al ADMIN. Ambos son
     idempotentes; se pueden volver a ejecutar.
3. Compilar y ejecutar `WebConMVCDotnet` (Visual Studio / IIS Express).

## 4. Uso

- **Agregar opciones a perfil:** iniciar sesión como `P000000001 / Admin123`
  y abrir `http://localhost:<puerto>/MenuDinamico/Index`
  (también en Seguridad ▸ Administración de tablas básicas ▸
  Opciones (Asignar a Perfil)).
  - Seleccionar un perfil → se cargan por AJAX los acordeones por sistema con
    un interruptor por opción (marcadas = ya asignadas).
  - «Guardar opciones» envía `POST /MenuDinamico/GuardarPermisos` con el
    token anti-falsificación, `idPerfil` y `codigos` (coma separada):
    - lo desmarcado se retira con fecha (`UPDATE XEOXP_FECRET`, borrado
      lógico),
    - lo nuevo se inserta con `XEOXP_FECASI = hoy`,
    - todo dentro de una transacción (rollback si algo falla).
- **Menú del usuario:** abrir `.../MenuDinamico/Menu`
  (o el enlace «Ver menú del usuario»). La barra superior y las tarjetas de
  accesos se generan con la **unión de los permisos vigentes de todos los
  perfiles activos** del usuario (`XEUXP_USUPE` ↔ `XEOXP_OPCPE`).
- **Reutilizar la barra en otras páginas:** en la vista Razor:

```razor
@Html.Partial("_MenuDinamico")
```

  más `Content/menu_dinamico.css` y `Scripts/menu_barra.js`. La página debe
  exigir sesión (`FiltroAutenticacion`). **Integrado ya en las vistas**
  privadas del aplicativo (bienvenida, asignar_perfiles, cargo,
  departamento, empleado y reportes), que además quedaron protegidas con el
  atributo de permiso de su opción de menú (`002`, `005`, `006`, `007`, `008`).

## 5. Integraciones mínimas en lo existente

- `AccountController.Index` (POST): tras autenticar guarda la **instantánea**
  `Session["PermisosMenu"]` (unión de opciones vigentes de los perfiles del
  usuario). Si la base no responde no se guarda y la barra consulta en vivo.
- Controladores existentes: se agregó `[PermisoMenu("NNN")]` (02 Asignación
  de Perfiles, 05 Cargos, 06 Departamentos, 07 Empleados, 08 Reportes).
  Sesiones abiertas antes del módulo se resuelven consultando la base
  (fail-closed si no responde).
- Vistas existentes: incluye de la barra de menú parcial y su CSS/JS.

## 6. Seguridad

- Todas las acciones del módulo exigen sesión (`FiltroAutenticacion`) y la
  opción `003` del menú (`PermisoMenu`).
- El `POST GuardarPermisos` valida el token anti-falsificación de MVC
  (`[ValidateAntiForgeryToken]`), equivalente al token
  `menuDinamicoCsrf` del proyecto Java.
- Sin la opción asignada se redirige a `MenuDinamico/Menu?sinPermiso=1`
  con el aviso correspondiente.

## 7. Cuentas de Usuario (port de CuentaDAO.java)

- **Pestaña «Cuenta de Usuario»** en el Tab Page de Empleados (visible solo
  con la opción `002` del menú): crea el acceso del empleado o cambia su
  contraseña. Endpoint: `CuentaEmpleadoController/Guardar` (POST con token
  anti-falsificación y `PermisoMenu("002")`).
- **Usuario de acceso:** se genera automáticamente al crear la cuenta con
  las iniciales de los nombres + el primer apellido, en minúsculas y sin
  tildes (`Adonny Mateo` / `Calero Arguello` → `amcalero`); si ya existe se
  agrega contador (`amcalero2`, `amcalero3...`). Se guarda en
  `XEUSU_LOGIN` (tabla del script `11_login_usuarios_sqlserver.sql`, que
  también genera el usuario de las cuentas anteriores).
- **Login:** acepta el usuario generado o el código de persona clásico
  (`PEPER_CODIGO`).
- **Contraseña:** 6 a 16 caracteres, letras y números; no puede repetirse
  entre cuentas (es la PK de `XEUSU_USUAR`; el servidor lo valida).
- **Cambiar contraseña:** transacción que re-crea la fila del usuario
  conservando estado, fecha de creación y firma, y traslada sus perfiles con
  sus fechas; el usuario de acceso se conserva.
- **Eliminar empleado:** borra también su cuenta (XEUXP_USUPE + XEUSU_USUAR,
  y XEUSU_LOGIN por cascada) en una transacción con rollback.
- **Bienvenida:** muestra el usuario de acceso de la persona en sesión; los
  módulos se navegan con la barra del Menú Dinámico.

Archivos: `Models/GeneradorLogin.cs`, `Models/CuentaUsuario.cs`,
`Models/CuentaRepository.cs`, `Controllers/CuentaEmpleadoController.cs` e
integraciones en `UsuarioRepository` (login), `EmpleadoRepository`
(eliminar), `EmpleadoController` (carga de la cuenta) y las vistas
`Account/Index`, `Bienvenida/Index` y `Empleado/Index`.
