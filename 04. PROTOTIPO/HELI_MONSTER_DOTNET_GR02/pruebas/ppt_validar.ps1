$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$pptPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_SIHM_WEBMONSTER_GR02.pptx").Path
$pp = New-Object -ComObject PowerPoint.Application
$pres = $pp.Presentations.Open($pptPath, $true, $false, $false)
"VALIDACION: diapositivas: $($pres.Slides.Count)"
$restos = 0
for ($s = 1; $s -le $pres.Slides.Count; $s++) {
    foreach ($shape in $pres.Slides.Item($s).Shapes) {
        if ($shape.HasTextFrame -and $shape.TextFrame.HasText) {
            $tx = $shape.TextFrame.TextRange.Text
            if ($tx -match 'SIGH|Monster University|XEUSU|PEPER') { $restos++; "${s}: " + $tx.Substring(0, [Math]::Min(80, $tx.Length)) }
        }
    }
}
"restos: $restos"
$pres.Close()
$pp.Quit()
"OK"
