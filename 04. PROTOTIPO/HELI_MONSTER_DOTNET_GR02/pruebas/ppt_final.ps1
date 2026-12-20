$ErrorActionPreference = "Stop"
$pptPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.pptx").Path
$pp = New-Object -ComObject PowerPoint.Application
$pres = $pp.Presentations.Open($pptPath, $false, $false, $false)
$globales = @(
    @("jchango, mperez", "jucalero, anmolina"),
    @("amcalero2", "jucalero2")
)
function ProcesarShape($shape) {
    if ($shape.Type -eq 6) {
        for ($gi = 1; $gi -le $shape.GroupItems.Count; $gi++) { ProcesarShape $shape.GroupItems.Item($gi) }
        return
    }
    if ($shape.HasTextFrame -and $shape.TextFrame.HasText) {
        $tr = $shape.TextFrame.TextRange
        $nuevo = $tr.Text
        foreach ($g in $globales) { $nuevo = $nuevo.Replace($g[0], $g[1]) }
        if ($nuevo -ne $tr.Text) { $tr.Text = $nuevo }
    }
    if ($shape.HasTable) {
        $tbl = $shape.Table
        for ($f = 1; $f -le $tbl.Rows.Count; $f++) {
            for ($col = 1; $col -le $tbl.Columns.Count; $col++) {
                $celda = $tbl.Cell($f, $col)
                if (-not $celda.Shape.HasTextFrame) { continue }
                $tr = $celda.Shape.TextFrame.TextRange
                $nuevo = $tr.Text
                foreach ($g in $globales) { $nuevo = $nuevo.Replace($g[0], $g[1]) }
                if ($nuevo -ne $tr.Text) { $tr.Text = $nuevo }
            }
        }
    }
}
for ($s = 1; $s -le $pres.Slides.Count; $s++) {
    foreach ($shape in $pres.Slides.Item($s).Shapes) { ProcesarShape $shape }
}
$pres.Save()
$pres.Close()
$pp.Quit()
"PASE FINAL OK"
