$ErrorActionPreference = "Stop"
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$doc = $w.Documents.Open((Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.docx").Path, $false, $true)
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine("PAGINAS: $($doc.ComputeStatistics(2))")
$i = 0
foreach ($parrafo in $doc.Paragraphs) {
    $i++
    $texto = $parrafo.Range.Text.Trim()
    if ($texto.Length -gt 0) {
        $estilo = $parrafo.Range.ParagraphStyle.NameLocal
        [void]$sb.AppendLine("[$i][$estilo] $texto")
    }
}
[IO.File]::WriteAllText("$env:TEMP\opencode\doc_full.txt", $sb.ToString(), (New-Object Text.UTF8Encoding $true))
$doc.Close($false)
$w.Quit()
"LISTO $i parrafos"
