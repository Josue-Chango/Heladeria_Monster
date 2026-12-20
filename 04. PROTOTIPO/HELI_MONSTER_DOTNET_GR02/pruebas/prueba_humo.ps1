# Prueba de humo del aplicativo WebMonster (login + módulos protegidos)
$base = "http://localhost:8090"
$ErrorActionPreference = "Continue"

# 1. GET login y extraer token anti-falsificación
try {
    $login = Invoke-WebRequest -Uri "$base/Account/Index" -UseBasicParsing -SessionVariable ses -TimeoutSec 20
    "LOGIN GET: $($login.StatusCode)"
    $token = ($login.ParsedHtml | Out-Null)
    $m = [regex]::Match($login.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    $csrf = $m.Groups[1].Value
    "TOKEN CSRF: " + ($(if ($csrf) { "ok" } else { "NO ENCONTRADO" }))

    # 2. POST login como admin
    $cuerpo = @{
        txtUsuario = "admin"
        txtPassword = "Admin123"
        __RequestVerificationToken = $csrf
    }
    $post = Invoke-WebRequest -Uri "$base/Account/Index" -Method Post -Body $cuerpo -WebSession $ses -UseBasicParsing -MaximumRedirection 5 -TimeoutSec 30
    "LOGIN POST: $($post.StatusCode), titulo contiene Bienvenida: $($post.Content -match 'Master Monster')"

    # 3. Páginas privadas
    foreach ($url in @("/Bienvenida", "/Pedido", "/Pedido/MisPedidos", "/Helado", "/Cono", "/Extra", "/Cliente", "/AsignarPerfil", "/MenuDinamico", "/MenuDinamico/Menu", "/Reporte")) {
        try {
            $r = Invoke-WebRequest -Uri "$base$url" -WebSession $ses -UseBasicParsing -TimeoutSec 30
            "GET $url -> $($r.StatusCode)"
        } catch {
            "GET $url -> ERROR $($_.Exception.Message)"
        }
    }

    # 4. Reportes
    foreach ($url in @("/Reporte/Factura?codigo=1", "/Reporte/Factura?codigo=2", "/Reporte/Pedidos", "/Reporte/Catalogo", "/Reporte/Factura?codigo=999")) {
        try {
            $r = Invoke-WebRequest -Uri "$base$url" -WebSession $ses -UseBasicParsing -TimeoutSec 30
            "GET $url -> $($r.StatusCode)"
        } catch {
            "GET $url -> ERROR $($_.Exception.Message)"
        }
    }

    # 5. Verificar contenido del menú dinámico (opciones ADMIN)
    $menu = Invoke-WebRequest -Uri "$base/Bienvenida" -WebSession $ses -UseBasicParsing -TimeoutSec 20
    $opciones = @("Registrar pedido", "Mantenimiento de helados", "Asignaci", "Factura del pedido")
    foreach ($o in $opciones) {
        "MENU contiene '$o': $($menu.Content -match $o)"
    }
} catch {
    "FALLO GENERAL: $($_.Exception.Message)"
}
