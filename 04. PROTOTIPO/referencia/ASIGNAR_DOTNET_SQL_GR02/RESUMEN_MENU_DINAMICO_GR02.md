# RESUMEN — MÓDULO MENÚ DINÁMICO Y AGREGAR OPCIONES A PERFIL

**Proyecto:** ASIGNAR_JAVA_MySQL_GR02 (Aplicativo Web Java · Jakarta EE 10 · Payara · MySQL)
**Grupo:** GR02 — SIGH
**Fecha:** diciembre 2026

---

## 1. Objetivo del trabajo

Portar el apartado de **Menú Dinámico** del proyecto .NET (P2.3. Menú Dinámico_DOTNET_GR02, Monster University) al aplicativo Java con MySQL, como **módulos nuevos integrados** al proyecto existente, sin modificar el diseño ni la estructura de lo que ya estaba:

- **Menú Dinámico**: barra de navegación del aplicativo generada desde la base de datos según los permisos del perfil del usuario en sesión.
- **Agregar Opciones a Perfil**: pantalla de administración donde el administrador define qué opciones del menú puede ver cada perfil.

---

## 2. Base de datos (tablas de Seguridad existentes)

No se creó ninguna tabla nueva para el menú; se usó el diagrama de Seguridad del proyecto:

| Tabla | Rol en el módulo |
|---|---|
| `XESIS_SISTE` | Sistemas = **pestañas** del menú (A=Archivo, P=Personal, F=Finanzas, S=Seguridad, G=Gestión Hospitalaria, Y=Ayuda) |
| `XEOPC_OPCIO` | **Opciones** de cada pestaña (código, sistema, descripción) |
| `XEOXP_OPCPE` | **Permisos**: opción-perfil con `XEOXP_FECASI` (asignación) y `XEOXP_FECRET` (retiro lógico) |
| `XEPER_PERFI` | Perfiles del sistema (ADMIN, MEDICO, USUARIO, ...) |
| `XEUXP_USUPE` | Perfiles activos de cada usuario |
| `XEUSU_LOGIN` | **Usuario de acceso** generado por cuenta (creada por el módulo de cuentas) |

**Scripts SQL agregados** (idempotentes, solo datos/estructura nueva):

| Script | Contenido |
|---|---|
| `database/08_menu_dinamico_datos.sql` | Opciones iniciales del menú y asignación por perfil |
| `database/10_menu_pestannas.sql` | Reorganización por pestañas (Archivo/Personal/Finanzas/Seguridad/Gestión Hospitalaria/Ayuda) y opciones 005-023 |
| `database/11_login_usuarios.sql` | Tabla `XEUSU_LOGIN` + usuarios de acceso de las cuentas existentes |

Reglas aplicadas: lo marcado se asigna con fecha (`XEOXP_FECASI`), lo desmarcado se retira lógicamente (`XEOXP_FECRET`), conservando el historial — igual que en el módulo .NET.

---

## 3. Código Java agregado

### 3.1 Modelo (`ec.edu.chango.modelo`)

| Clase | Función |
|---|---|
| `SistemaMenu.java` | DTO de pestaña: código, nombre y lista de opciones |
| `OpcionMenu.java` | DTO de opción: código, nombre, sección, bandera "asignado" y enlace del aplicativo |
| `MenuDAO.java` | Lee el árbol Sistema→Opción, marca permisos, guarda con retiro lógico en transacción, calcula el menú del usuario (`obtenerArbol`, `menuDeUsuario`, `codigosDePerfil`, `guardarPermisos`) |
| `CuentaUsuario.java` / `CuentaDAO.java` | Cuenta del empleado: crear (XEUSU_USUAR + XEUXP_USUPE + XEUSU_LOGIN), cambiar contraseña conservando el usuario generado |

### 3.2 Utilidades (`ec.edu.chango.util`)

| Clase | Función |
|---|---|
| `EnlacesMenu.java` | Mapea cada código de opción a la ruta de su módulo y a la sección de su pestaña (Administración de tablas básicas / Procesos / Reportes) |
| `PermisosMenu.java` | Control de acceso por opción: los controladores verifican que el perfil del usuario tenga la opción asignada (`puede` / `denegar`, fail-closed) |
| `GeneradorLogin.java` | Genera el usuario de acceso por defecto: iniciales de las 2 primeras palabras de los nombres + primer apellido completo (Ej.: *Adonny Mateo Calero* → `amcalero`; si existe → `amcalero2`, `amcalero3`...) |

### 3.3 Controladores (`ec.edu.chango.controlador`)

| Servlet | Función |
|---|---|
| `MenuDinamicoController` | `/MenuDinamicoController` — pantalla de permisos (requiere opción 003), `accion=obtenerArbol` (JSON del árbol) y `accion=guardarPermisos` (guardado con CSRF); `accion=menu` muestra el menú del usuario (libre para todos) |
| `CuentaEmpleadoController` | `/CuentaEmpleadoController` — crea la cuenta del empleado (perfil USUARIO por defecto) o cambia su contraseña; exige la opción 002 |
| Modificaciones mínimas en controladores existentes | `CargoController`, `DepartamentoController`, `EmpleadoController`, `ReporteController`, `AsignarPerfilController`, `MenuDinamicoController`: verificación de permisos por opción (005, 006, 007, 008, 002, 003) en cada petición |

### 3.4 Vistas (`ec.edu.chango.vista`)

| Archivo | Función |
|---|---|
| `menu_barra.jsp` | Fragmento reutilizable: barra con pestañas y secciones generada desde la base según permisos; incluida en **todas las vistas** del aplicativo |
| `menu_dinamico.jsp` | Pantalla **Agregar Opciones a Perfil**: combobox de perfil + acordeones por sistema con interruptores por opción y botón "Guardar opciones" |
| `menu_principal.jsp` | Página del menú del usuario: tarjetas con los accesos permitidos por su perfil |
| `en_desarrollo.jsp` | Notificación al pulsar un módulo aún no implementado (🚧 "Módulo en desarrollo") |
| Modificaciones mínimas | `index.jsp` (login por usuario), `bienvenida.jsp` (sin lista de módulos; muestra usuario de acceso), `empleado.jsp` (pestaña "Cuenta de Usuario"), las demás vistas (solo include de la barra) |

### 3.5 Web (`src/main/webapp`)

| Archivo | Función |
|---|---|
| `css/menu_dinamico.css` | Estilos de la barra, acordeones con interruptores y pantalla de notificación |
| `js/menu_barra.js` | Desplegables de la barra (clic para abrir, Esc/clic fuera para cerrar) |
| `js/menu_dinamico.js` | AJAX de la pantalla de permisos (cargar árbol, guardar) |
| `js/registro.js` | *(eliminado con el módulo de registro)* |

---

## 4. Funcionalidad implementada

### 4.1 Barra de navegación dinámica

- Pestañas: **Archivo · Personal · Finanzas · Seguridad · Gestión Hospitalaria · Ayuda**, cada una con secciones (Administración de tablas básicas / Procesos / Reportes) y opciones.
- El contenido se filtra por los **permisos vigentes** del perfil del usuario (unión de los permisos de sus perfiles activos).
- Los permisos se leen de la **sesión al iniciar sesión** (igual que `UsuarioSesion.Permisos` del .NET); los cambios del administrador se aplican al volver a iniciar sesión.
- Opciones sin módulo aún: se muestran en cursiva y abren la **pantalla de notificación** 🚧.
- Control de acceso real: cada controlador valida la opción de su módulo en cada petición; si el rol no la tiene, el sistema redirige a su menú con el aviso *"No tiene permisos para ese módulo"*.

### 4.2 Agregar Opciones a Perfil

- El administrador elige un perfil, carga el árbol por AJAX y marca/desmarca opciones con interruptores.
- Guardado transaccional con token CSRF: asignación con fecha, retiro lógico con fecha, reactivación de opciones retiradas el mismo día.
- Requiere la opción **003** del menú (solo perfiles autorizados).

### 4.3 Cuentas de usuario (pestaña en la ficha del empleado)

- Pestaña **"Cuenta de Usuario"** en el Tab Page de Empleados: el administrador crea el acceso del empleado (solo contraseña; el perfil es USUARIO por defecto y luego se cambia en Asignación de Perfiles).
- El **usuario de acceso** se genera automáticamente: iniciales de los nombres + primer apellido (`amcalero`), con contador si se repite (`amcalero2`).
- La pantalla de bienvenida y la pestaña muestran el usuario de acceso asignado.
- **Login**: acepta el usuario generado o el código de persona clásico (`PEPER_CODIGO`).
- **Cambiar contraseña**: transacción que re-crea la fila de `XEUSU_USUAR` conservando estado, fechas, firma y usuario de acceso (validado con pruebas).
- Al **eliminar un empleado** se elimina también su cuenta (y sus datos académicos y familiares) en una transacción con rollback.

---

## 5. Evidencia (capturas de pantalla)

| # | Captura | Descripción |
|---|---|---|
| 1 | Barra con pestaña Personal desplegada | Secciones: tablas básicas (Cargo, Departamento, Personas), Procesos, Reportes |
| 2 | Pantalla Agregar Opciones a Perfil | Perfil ADMIN con árbol de opciones e interruptores |
| 3 | Guardado confirmado | Mensaje verde "Permisos actualizados correctamente" |
| 4 | Menú del USUARIO | Solo Archivo (Conectar) y Personal (Departamento, Reportes) |
| 5 | Aviso sin permisos | Intento de abrir un módulo no asignado por URL |
| 6 | Módulo en desarrollo | Notificación 🚧 al pulsar una opción pendiente |
| 7 | Dropdown Finanzas / Archivo | Módulos pendientes en cursiva y opciones de sesión |

*(Capturas incluidas en el documento Word — Figuras 93, 94 y 95 — y en las dos presentaciones PowerPoint.)*

---

## 6. Documentación generada

| Archivo | Contenido |
|---|---|
| `02. DOCUMENTACION/ASIGNACION_JAVA_MySQL_GR02.docx.docx` | Sección nueva **"4. MENÚ DINÁMICO (SIGH GR02)"** antes de Conclusiones, con Figuras 93-95 (capturas del aplicativo) |
| `02. DOCUMENTACION/AGREGAR_OPCIONES_A_PERFIL_SIGH_GR02.pptx` | Presentación del módulo Agregar Opciones a Perfil (16 diapositivas, mismo diseño del original, con capturas) |
| `02. DOCUMENTACION/MENU_DINAMICO_SIGH_GR02.pptx` | Presentación del Menú Dinámico (16 diapositivas, mismo diseño del original, con capturas) |
| `LEEME_MENU_DINAMICO.md` | Instalación, uso y detalles técnicos del módulo |
| `LEEME_CUENTAS_EMPLEADOS.md` | Cuentas de usuario desde el Tab Page de Empleados |

> Nota: al abrir el Word, actualizar el índice (clic derecho → *Actualizar campos*) para que aparezcan la nueva sección y las figuras.

---

## 7. Pruebas

- Suite de pruebas del proyecto: **67 pruebas sin fallos** (JDBC DAOs con H2 en modo MySQL + controladores con sesiones simuladas).
- Pruebas nuevas del módulo: `CuentaDAOTest` (5 casos: creación con usuario generado, contador por duplicado, vista previa, clave repetida rechazada, cambio de clave conservando usuario y perfil).
- Verificación end-to-end en el navegador (Payara): login por usuario generado, menú por pestañas según rol, creación de cuenta desde la ficha, configuración de opciones por perfil, aviso de módulos sin permisos y pantalla de módulo en desarrollo.
- Flujo verificado con los usuarios de prueba: `jchango` (ADMIN, todas las pestañas) y `acalero` (USUARIO, acceso restringido).

---

## 8. Decisiones y notas

- El módulo se implementó **sin modificar la estructura de lo existente**: los cambios en archivos previos se limitaron a includes de la barra, verificación de permisos y ajustes menores (reportes, bienvenida, login).
- El mapa de códigos de opción → módulos vive en `EnlacesMenu.java` (mismo enfoque del `_Layout.cshtml` de .NET, porque `XEOPC_OPCIO` no guarda URLs). Agregar un módulo nuevo = registrar su opción en la base + mapear su código + asignarlo al perfil.
- El despliegue en Payara se hace desde `target/LOGIN_conMVC_JAVA_GR02/` (despliegue por directorio): para actualizar, detener el servidor → `mvn clean package` → iniciar → `asadmin deploy --force=true`.
