param([Parameter(Mandatory=$true)][string]$Executable)
$ErrorActionPreference = 'Stop'
$Executable = (Resolve-Path $Executable).Path
$root = Join-Path ([IO.Path]::GetTempPath()) ("picture-smoke-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory $root | Out-Null
try {
    $inputDir = New-Item -ItemType Directory (Join-Path $root 'images')
    $jpg = '/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRgyIRwhMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjL/wAARCAACAAIDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDi6KKK+ZP3E//Z'
    $webp = 'UklGRjwAAABXRUJQVlA4IDAAAADQAQCdASoCAAIAAUAmJaACdLoB+AADsAD+8ut//NgVzXPv9//S4P0uD9Lg/9KQAAA='
    $fixtures = [ordered]@{
        '1.jpg' = $jpg
        '2.jpeg' = $jpg
        '3.png' = 'iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAIAAAD91JpzAAAAFklEQVR4nGP8z8DAwMDAxMDAwMDAAAANHQEDasKb6QAAAABJRU5ErkJggg=='
        '4.gif' = 'R0lGODdhAgACAIEAAP8AAAAAAAAAAAAAACwAAAAAAgACAAAIBgABCAQQEAA7'
        '5.bmp' = 'Qk1GAAAAAAAAADYAAAAoAAAAAgAAAAIAAAABABgAAAAAABAAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAAAAP8AAP8AAA=='
        '6.webp' = $webp
        '10.jpg' = $webp # intentionally mislabelled
    }
    foreach ($name in $fixtures.Keys) {
        [IO.File]::WriteAllBytes((Join-Path $inputDir.FullName $name), [Convert]::FromBase64String($fixtures[$name]))
    }
    $zip = Join-Path $root 'mixed.zip'
    Compress-Archive -Path (Join-Path $inputDir.FullName '*') -DestinationPath $zip
    $cbz = Join-Path $root 'mixed.cbz'
    Copy-Item $zip $cbz
    foreach ($source in @($inputDir.FullName, $zip, $cbz)) {
        $pdf = Join-Path $root 'output.pdf'
        $epub = Join-Path $root 'output.epub'
        & $Executable $source $pdf
        if ($LASTEXITCODE -ne 0) { throw "PDF conversion failed: $source" }
        $pdfText = [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($pdf))
        if (!$pdfText.StartsWith('%PDF-') -or [regex]::Matches($pdfText, '/Type\s*/Page\b').Count -ne 7) {
            throw "Unexpected PDF header or page count"
        }
        & $Executable $source $epub
        if ($LASTEXITCODE -ne 0) { throw "EPUB conversion failed: $source" }
        $archive = [IO.Compression.ZipFile]::OpenRead($epub)
        try {
            $reader = [IO.StreamReader]::new($archive.GetEntry('OEBPS/content.opf').Open())
            try { [xml]$manifest = $reader.ReadToEnd() } finally { $reader.Dispose() }
            $ns = [Xml.XmlNamespaceManager]::new($manifest.NameTable)
            $ns.AddNamespace('opf', 'http://www.idpf.org/2007/opf')
            $items = $manifest.SelectNodes('//opf:manifest/opf:item[starts-with(@media-type,"image/")]', $ns)
            $types = @('image/jpeg','image/jpeg','image/png','image/gif','image/png','image/png','image/png')
            if ($items.Count -ne $types.Count) { throw 'Incorrect image count' }
            for ($i=0; $i -lt $items.Count; $i++) {
                $item = $items[$i]
                if ($item.GetAttribute('media-type') -ne $types[$i]) { throw "Wrong MIME type at page $i" }
                $entry = $archive.GetEntry('OEBPS/' + $item.GetAttribute('href'))
                $stream = $entry.Open()
                $buffer = [IO.MemoryStream]::new()
                try { $stream.CopyTo($buffer); $bytes = $buffer.ToArray() } finally { $buffer.Dispose(); $stream.Dispose() }
                if ($i -lt 2 -and [Convert]::ToBase64String($bytes) -ne $jpg) { throw 'JPEG was re-encoded' }
                if ($types[$i] -eq 'image/png' -and [Convert]::ToHexString([byte[]]$bytes[0..7]) -ne '89504E470D0A1A0A') {
                    throw "Invalid PNG at page $i"
                }
            }
        } finally { $archive.Dispose() }
    }
    [IO.File]::WriteAllText((Join-Path $inputDir.FullName '99.webp'), 'not an image')
    $errorPdf = Join-Path $root 'invalid.pdf'
    $messages = & $Executable $inputDir.FullName $errorPdf 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0 -or $messages -notmatch '99\.webp' -or $messages -notmatch '第 8/8 張' -or (Test-Path $errorPdf)) {
        throw 'Invalid image did not fail with a useful filename'
    }
    Remove-Item -LiteralPath (Join-Path $inputDir.FullName '99.webp')

    # Synthetic MZ/PE header only: no executable code or runnable binary.
    $fake = [byte[]]::new(128)
    $fake[0] = 0x4D; $fake[1] = 0x5A
    $fake[0x3C] = 0x40
    $fake[0x40] = 0x50; $fake[0x41] = 0x45
    [IO.File]::WriteAllBytes((Join-Path $inputDir.FullName '7.jpg'), $fake)
    $badZip = Join-Path $root 'disguised.zip'
    Compress-Archive -Path (Join-Path $inputDir.FullName '*') -DestinationPath $badZip
    foreach ($source in @($inputDir.FullName, $badZip)) {
        foreach ($extension in @('pdf', 'epub')) {
            $output = Join-Path $root ("disguised." + $extension)
            $messages = & $Executable $source $output 2>&1 | Out-String
            if ($LASTEXITCODE -eq 0 -or $messages -notmatch '7\.jpg' -or $messages -notmatch '第 7/8 張' -or
                $messages -notmatch 'MZ' -or (Test-Path $output)) {
                throw "Disguised executable not rejected: $source ($extension)"
            }
        }
    }
    Write-Host 'Mixed image conversion and disguised executable rejection tests passed.'
} finally {
    Remove-Item -LiteralPath $root -Recurse -Force
}

# Expected rejection tests deliberately return a nonzero native exit code.
# Do not leak that code into the enclosing GitHub Actions or release step.
$global:LASTEXITCODE = 0
