$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Add-Type -AssemblyName System.Drawing
$tmp = "$env:TEMP\opencode\pptx_new"
$CAPS = "$env:TEMP\opencode\caps"
$fondo = [System.Drawing.Color]::FromArgb(255, 255, 247, 236)  # crema de la heladeria

# ---- mapa: archivo media -> captura de nuestro proyecto ----
$reemplazos = @{
    "image9.png"  = "login.png"
    "image17.png" = "asignar.png"
    "image18.png" = "opciones.png"
    "image19.png" = "perfiles.png"
    "image21.png" = "perfiles.png"
    "image22.png" = "login.png"
    "image23.png" = "asignar.png"
    "image24.png" = "catalogo_reporte.png"
    "image25.png" = "cliente.png"
    "image26.png" = "opciones.png"
    "image27.png" = "registro.png"
    "image29.png" = "cliente.png"
    "image30.png" = "registro_exitoso.png"
    "image31.png" = "micuenta.png"
    "image32.png" = "micuenta.png"
    "image33.png" = "registro_exitoso.png"
    "image34.png" = "bienvenida.png"
}

# ---- obtener el marco (cx, cy) de cada media desde el XML de su diapositiva ----
$marcos = @{}
foreach ($s in (Get-ChildItem "$tmp\ppt\slides" -Filter "slide*.xml")) {
    $relPath = Join-Path "$tmp\ppt\slides\_rels" "$($s.Name).rels"
    if (-not (Test-Path $relPath)) { continue }
    $xr = [xml](Get-Content $relPath -Raw)
    $relMap = @{}
    foreach ($rel in $xr.Relationships.Relationship) { $relMap[$rel.Id] = ($rel.Target -replace '^\.\./media/', '') }
    $x = [xml](Get-Content $s.FullName -Raw)
    foreach ($pic in $x.GetElementsByTagName("p:pic")) {
        $blip = $pic.GetElementsByTagName("a:blip")[0]
        if ($null -eq $blip) { continue }
        $embed = $blip.GetAttribute("r:embed")
        $target = $relMap[$embed]
        if (-not $target) { continue }
        $ext = $pic.GetElementsByTagName("a:ext")[0]
        if ($null -eq $ext) { continue }
        $marcos[$target] = @{ cx = [int64]$ext.cx; cy = [int64]$ext.cy }
    }
}

# ---- generar cada reemplazo con relleno a la relacion de aspecto ----
$generados = 0
foreach ($media in $reemplazos.Keys) {
    $cap = Join-Path $CAPS $reemplazos[$media]
    if (-not (Test-Path $cap)) { "FALTA captura: $($reemplazos[$media])"; continue }
    $rutaMedia = Join-Path "$tmp\ppt\media" $media
    if (-not (Test-Path $rutaMedia)) { "FALTA media: $media"; continue }

    $captura = [System.Drawing.Image]::FromFile($cap)
    # marco: si no se encontro ext, usar la relacion de la propia captura
    if ($marcos.ContainsKey($media)) {
        $cxM = [int64]$marcos[$media].cx
        $cyM = [int64]$marcos[$media].cy
        if ($cyM -gt 0 -and $cxM -gt 0) { $aspect = $cxM / $cyM } else { $aspect = $captura.Width / $captura.Height }
    } else {
        $aspect = $captura.Width / $captura.Height
    }
    $lienzoW = 1200
    $lienzoH = [int]($lienzoW / $aspect)
    if ($lienzoH -lt 1) { $lienzoH = 1 }
    $lienzo = New-Object System.Drawing.Bitmap($lienzoW, $lienzoH)
    $g = [System.Drawing.Graphics]::FromImage($lienzo)
    $g.Clear($fondo)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $escala = [Math]::Min($lienzoW / $captura.Width, $lienzoH / $captura.Height)
    $ancho = [int]($captura.Width * $escala)
    $alto = [int]($captura.Height * $escala)
    $g.DrawImage($captura, [int](($lienzoW - $ancho) / 2), [int](($lienzoH - $alto) / 2), $ancho, $alto)
    $g.Dispose()
    $lienzo.Save($rutaMedia, [System.Drawing.Imaging.ImageFormat]::Png)
    $lienzo.Dispose()
    $captura.Dispose()
    $generados++
}
"imagenes reemplazadas: $generados"
