$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$pptPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.pptx").Path
$pp = New-Object -ComObject PowerPoint.Application
$pres = $pp.Presentations.Open($pptPath, $false, $false, $false)

# ---- Reemplazos globales (todas las diapositivas) ----
$globales = @(
    @("SIGH", "SIHM"),
    @("sigh_gr02", "sihm_gr02"),
    @("XEUSU_USUAR", "HECUE_CUENTA"),
    @("XEUSU_LOGIN", "HECUE_CUENTA"),
    @("XEUSU", "HECUE"),
    @("PEPER_PERSO", "HECLI_CLIENTE"),
    @("PEPER_CODIGO", "HECLI_CODIGO"),
    @("PEPER", "HECLI"),
    @("usuarios del sistema", "cuentas del sistema"),
    @("de usuarios", "de cuentas"),
    @("usuarios asignados", "cuentas asignadas"),
    @("listas de usuarios", "tablas de cuentas"),
    @("Mover usuarios", "Mover cuentas"),
    @("por usuario", "por cuenta"),
    @("Usuario", "Cuenta"),
    @("usuario", "cuenta")
)

# ---- Reemplazos por diapositiva: prefix (ASCII) -> texto nuevo ----
$especificos = @(
    @{ s = 1;  p = "ASIGNACION_PERFILES"; t = "WEBMONSTER_DOTNET_SQL_GR02" },
    @{ s = 2;  p = "Aplicaci";            t = "Aplicación web SIHM que administra los perfiles de las cuentas del Subsistema de Seguridad con C#, Razor y SQL Server." },
    @{ s = 2;  p = "Selector de perfil";  t = "Selector de perfil y dos tablas de cuentas (asignadas y no asignadas) con búsqueda, paginación y movimiento en tiempo real." },
    @{ s = 2;  p = "Cada cuenta";         t = "Cada cuenta de HECUE_CUENTA tiene un único perfil activo registrado en XEUXP_USUPE." },
    @{ s = 2;  p = "Gestionar";           t = "Gestionar el perfil activo de cada cuenta y aplicar cada cambio en tiempo real de forma segura y atómica." },
    @{ s = 3;  p = "Desarrollar";         t = "Implementar el módulo de asignación de perfiles en C# (ASP.NET MVC) y SQL Server, aplicando el patrón Modelo-Vista-Controlador y la aplicación en tiempo real de cada movimiento." },
    @{ s = 3;  p = "Listar";              t = "Listar las cuentas asignadas y no asignadas al perfil con búsqueda y paginación desde SQL Server." },
    @{ s = 3;  p = "Asignar y retirar";   t = "Asignar y retirar perfiles con una transacción que mantiene un único perfil activo por cuenta, aplicando el cambio al instante." },
    @{ s = 3;  p = "Proteger";            t = "Proteger el guardado con la sesión iniciada, el token anti-falsificación y la regla de auto-bloqueo." },
    @{ s = 4;  p = "Dos listas";          t = "Dos tablas que mueven cuentas entre asignadas y no asignadas, con aplicación en tiempo real." },
    @{ s = 4;  p = "Base de datos";       t = "Base de datos relacional del esquema sihm_gr02." },
    @{ s = 4;  p = "Los cambios";         t = "Cada asignación o retiro se guarda de inmediato dentro de una transacción." },
    @{ s = 5;  p = "CuentaAsignable";     t = "CuentaAsignable y los repositorios PerfilRepository y UsuarioPerfilRepository." },
    @{ s = 5;  p = "Views/AsignarPerfil"; t = "Views/AsignarPerfil/Index.cshtml con el selector y las dos tablas de cuentas." },
    @{ s = 5;  p = "AsignarPerfilController"; t = "AsignarPerfilController y el filtro de sesión autenticado." },
    @{ s = 5;  p = "XEEST_ESTAD";         t = "XEOPC_OPCIO" },
    @{ s = 6;  p = "Add y remove";        t = "Cada movimiento se guarda al instante." },
    @{ s = 6;  p = "Guardar cambios";     t = "Aplicar al instante" },
    @{ s = 6;  p = "Selector de perfil";  t = "Selector de perfil  ·  Dos tablas  ·  Tiempo real  ·  Token CSRF" },
    @{ s = 7;  p = "Guardar cambios";     t = "Cada movimiento: transacción en SQL Server" },
    @{ s = 8;  p = "Un único perfil";     t = "· Un único perfil activo por cuenta." },
    @{ s = 8;  p = "El cuenta";           t = "· La cuenta activa no se quita su perfil." },
    @{ s = 8;  p = "Clave verificada";    t = "· Cuenta verificada en HECUE_CUENTA." },
    @{ s = 9;  p = "HECUE_CUENTA: ";      t = "· HECUE_CUENTA: cuentas." },
    @{ s = 12; p = "Usuario de acceso (HECUE_CUENTA)"; t = "Usuario de acceso generado en HECUE_CUENTA." },
    @{ s = 12; p = "La misma contrase";   t = "La contraseña protegida con hash PBKDF2 y sal." },
    @{ s = 12; p = "Iniciales de los";    t = "Dos primeras letras del nombre + apellido." },
    @{ s = 12; p = "Min";                 t = "Minúsculas, sin tildes (jucalero, anmolina)." },
    @{ s = 12; p = "Contador";            t = "Contador si ya existe (jucalero2...)." },
    @{ s = 12; p = "Tabla HECUE";         t = "Registro desde el login" },
    @{ s = 12; p = "Script 11";           t = "Crea cliente, cuenta y perfil por defecto en una transacción." },
    @{ s = 12; p = "FK a HECUE";          t = "Foto de perfil opcional (GuardadorFotos)." },
    @{ s = 12; p = "nico por cuenta";     t = "Mensaje con el usuario generado tras confirmar." },
    @{ s = 12; p = "HECUE_CUENTA";        t = "HECUE_CUENTA  ·  2 letras + apellido  ·  Registro propio  ·  SQL Server" },
    @{ s = 13; p = "En el Tab Page";      t = "En el Tab Page de Clientes." },
    @{ s = 13; p = "Exige la opci";       t = "Exige la opción 007 del menú." },
    @{ s = 13; p = "Re-crea la fila";     t = "Actualiza el hash PBKDF2 conservando el usuario." },
    @{ s = 13; p = "Traslada";            t = "Conserva el perfil activo asignado." },
    @{ s = 13; p = "Perfil USUARIO";      t = "Perfil CLIENTE por defecto (XEUXP_USUPE)." },
    @{ s = 13; p = "Contrase";            t = "Contraseña 8-64, hash PBKDF2 con sal." },
    @{ s = 13; p = "Eliminar";            t = "Mi cuenta: el propio cliente edita sus datos y foto." },
    @{ s = 14; p = "La asignaci";         t = "La asignación de perfiles conecta las dos tablas de la vista Razor con SQL Server mediante ADO.NET, aplicando cada movimiento en tiempo real." },
    @{ s = 14; p = "El m";                t = "El módulo lista, mueve y guarda cuentas por perfil en tiempo real, con búsqueda, paginación, asignación y retiro masivo y un único perfil activo por cuenta." },
    @{ s = 14; p = "UsuarioPerfilRepository"; t = "UsuarioPerfilRepository concentra el SQL, AsignarPerfilController coordina las solicitudes y la vista Index.cshtml pinta las dos tablas." },
    @{ s = 15; p = "Adem";                t = "Además de validar la sesión, usar el perfil activo de la cuenta para restringir las opciones del sistema." },
    @{ s = 15; p = "Registrar qui";       t = "Registrar quién asignó o retiró cada perfil: cuenta, fecha y acción sobre XEUXP_USUPE." },
    @{ s = 15; p = "Mantener";            t = "Mantener las consultas parametrizadas, ampliar las pruebas del guardado en tiempo real y documentar las reglas del módulo." },
    @{ s = 16; p = "Documentaci";         t = "Documentación proporcionada del proyecto SIHM." },
    @{ s = 16; p = "Tablas HECUE_CUENTA"; t = "Tablas HECUE_CUENTA, XEPER_PERFI y XEUXP_USUPE." }
)

function Normalizar([string]$t) {
    $t = $t.Trim()
    # quitar viñetas iniciales y espacios
    return $t -replace '^[\u2022\u25CF\u2013\u00B7\-]+\s*', ''
}

function ProcesarShape($shape, $s) {
    $script:cambiados = 0
    # Recursión en grupos
    if ($shape.Type -eq 6) {
        for ($gi = 1; $gi -le $shape.GroupItems.Count; $gi++) {
            ProcesarShape $shape.GroupItems.Item($gi) $s
        }
        return
    }
    # Cuadros de texto
    if ($shape.HasTextFrame -and $shape.TextFrame.HasText) {
        $tr = $shape.TextFrame.TextRange
        $texto = $tr.Text
        $nuevo = $texto
        foreach ($g in $globales) {
            $nuevo = $nuevo.Replace($g[0], $g[1])
        }
        if ($nuevo -ne $texto) { $tr.Text = $nuevo; $script:cambiados++ }

        # especificos por parrafo
        $nPar = $tr.Paragraphs().Count
        for ($p = 1; $p -le $nPar; $p++) {
            $par = $tr.Paragraphs($p)
            $pt = Normalizar $par.Text
            if ($pt.Length -lt 2) { continue }
            foreach ($e in $especificos) {
                if ($e.s -ne $s) { continue }
                if ($pt.StartsWith($e.p, [System.StringComparison]::OrdinalIgnoreCase)) {
                    $par.Text = $e.t
                    $script:cambiados++
                    break
                }
            }
        }
    }
    # Tablas
    if ($shape.HasTable) {
        $tbl = $shape.Table
        for ($f = 1; $f -le $tbl.Rows.Count; $f++) {
            for ($col = 1; $col -le $tbl.Columns.Count; $col++) {
                $celda = $tbl.Cell($f, $col)
                if (-not $celda.Shape.HasTextFrame) { continue }
                $tr = $celda.Shape.TextFrame.TextRange
                $texto = $tr.Text
                $nuevo = $texto
                foreach ($g in $globales) { $nuevo = $nuevo.Replace($g[0], $g[1]) }
                if ($nuevo -ne $texto) { $tr.Text = $nuevo; $script:cambiados++ }
                $nPar = $tr.Paragraphs().Count
                for ($p = 1; $p -le $nPar; $p++) {
                    $par = $tr.Paragraphs($p)
                    $pt = Normalizar $par.Text
                    if ($pt.Length -lt 2) { continue }
                    foreach ($e in $especificos) {
                        if ($e.s -ne $s) { continue }
                        if ($pt.StartsWith($e.p, [System.StringComparison]::OrdinalIgnoreCase)) {
                            $par.Text = $e.t
                            $script:cambiados++
                            break
                        }
                    }
                }
            }
        }
    }
}

$cambiados = 0
for ($s = 1; $s -le $pres.Slides.Count; $s++) {
    $slide = $pres.Slides.Item($s)
    foreach ($shape in $slide.Shapes) {
        ProcesarShape $shape $s
    }
}
"W: textos cambiados: $cambiados"
$pres.Save()
$pres.Close()
$pp.Quit()
[IO.File]::WriteAllText("$env:TEMP\opencode\ppt_ok.txt", "ok")
"PPT TERMINADO"
