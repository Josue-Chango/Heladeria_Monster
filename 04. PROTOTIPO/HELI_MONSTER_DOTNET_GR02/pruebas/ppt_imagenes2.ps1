$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Add-Type -AssemblyName System.Drawing
$tmp = "$env:TEMP\opencode\pptx_new"
$CAPS = "$env:TEMP\opencode\caps"
$fondo = [System.Drawing.Color]::FromArgb(255, 255, 247, 236)

# archivo -> captura + aspecto real del marco (cx, cy)
$regenerar = @(
    @{ media = "image9.png";  cap = "login.png";  cx = 7836050L;  cy = 9742606L },
    @{ media = "image21.png"; cap = "perfiles.png"; cx = 4048125L; cy = 2298051L },
    @{ media = "image22.png"; cap = "login.png";  cx = 4048125L; cy = 2436280L },
    @{ media = "image24.png"; cap = "catalogo_reporte.png"; cx = 4048125L; cy = 1751663L },
    @{ media = "image25.png"; cap = "cliente.png"; cx = 4048125L; cy = 2298051L }
)

foreach ($r in $regenerar) {
    $cap = Join-Path $CAPS $r.cap
    $rutaMedia = Join-Path "$tmp\ppt\media" $r.media
    $captura = [System.Drawing.Image]::FromFile($cap)
    $aspect = $r.cx / $r.cy
    $lienzoW = 1200
    $lienzoH = [Math]::Max(1, [int]($lienzoW / $aspect))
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
    "$($r.media) <- $($r.cap) (aspecto $($r.cx):$($r.cy))"
}
"regenerados: $($regenerar.Count)"
