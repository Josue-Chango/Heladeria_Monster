$ErrorActionPreference = "Stop"
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$doc = $w.Documents.Open((Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.docx").Path, $false, $true)
$out = "$env:TEMP\opencode\doc_estructura.txt"
Set-Content -Path $out -Value "PAGINAS: $($doc.ComputeStatistics(2)) PALABRAS: $($doc.ComputeStatistics(0))"
$i = 0
foreach ($parrafo in $doc.Paragraphs) {
    $i++
    $texto = $parrafo.Range.Text.Trim()
    if ($texto.Length -gt 0) {
        $estilo = $parrafo.Range.ParagraphStyle.NameLocal
        Add-Content -Path $out -Value "[$i][$estilo] $texto"
    }
}
$doc.Close($false)
$w.Quit()
"listo"
