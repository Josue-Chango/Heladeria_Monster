$ErrorActionPreference = "Stop"
$pptPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.pptx").Path
$pp = New-Object -ComObject PowerPoint.Application
$pres = $pp.Presentations.Open($pptPath, $true, $false, $false)

function Recorrer($shape, $nivel, $s) {
    $tipo = $shape.Type
    $texto = ""
    if ($shape.HasTextFrame -and $shape.TextFrame.HasText) {
        $t = $shape.TextFrame.TextRange.Text
        if ($t) { $texto = ($t -replace "`r", " / ").Trim() }
        if ($texto.Length -gt 90) { $texto = $texto.Substring(0, 90) }
    }
    "[$s] " + ("  " * $nivel) + "Type=$tipo  '$texto'"
    if ($tipo -eq 6) {
        for ($i = 1; $i -le $shape.GroupItems.Count; $i++) {
            Recorrer $shape.GroupItems.Item($i) ($nivel + 1) $s
        }
    }
}

foreach ($s in @(1, 6)) {
    "=== SLIDE $s ==="
    $slide = $pres.Slides.Item($s)
    foreach ($shape in $slide.Shapes) {
        Recorrer $shape 1 $s
    }
}
$pres.Close()
$pp.Quit()
