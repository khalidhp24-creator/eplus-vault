$ErrorActionPreference = "Stop"
$OutDir = $PSScriptRoot
$RootDir = Split-Path -Parent $OutDir
Add-Type -AssemblyName System.Drawing

function New-SuiteIconFile([string]$IconPath) {
    $sizes = @(16, 32, 48, 256)
    $pngDataList = New-Object System.Collections.Generic.List[byte[]]

    foreach ($sz in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.Clear([System.Drawing.Color]::Transparent)

        $pad = [float]([Math]::Max(1, $sz * 0.06))
        $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($sz - 2 * $pad), ($sz - 2 * $pad))

        $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $rect,
            [System.Drawing.Color]::FromArgb(255, 74, 107, 98),
            [System.Drawing.Color]::FromArgb(255, 53, 59, 69),
            45.0
        )
        $g.FillEllipse($bgBrush, $rect)

        $ringPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 239, 236, 230), [float]([Math]::Max(1.5, $sz * 0.06)))
        $g.DrawEllipse($ringPen, $rect)

        $barW = [float]($sz * 0.44)
        $barH = [float]($sz * 0.09)
        $bx = [float](($sz - $barW) / 2.0)
        $wBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 248, 246, 242))
        $g.FillRectangle($wBrush, $bx, [float]($sz * 0.30), $barW, $barH)
        $g.FillRectangle($wBrush, $bx, [float]($sz * 0.46), $barW, $barH)
        $g.FillRectangle($wBrush, $bx, [float]($sz * 0.62), $barW, $barH)

        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngDataList.Add($ms.ToArray())

        $ms.Dispose(); $g.Dispose(); $bmp.Dispose()
    }

    $fs = [System.IO.File]::Create($IconPath)
    $bw = New-Object System.IO.BinaryWriter($fs)
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)

    $offset = 6 + (16 * $sizes.Count)
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $s = $sizes[$i]
        $bSz = if ($s -eq 256) { [byte]0 } else { [byte]$s }
        $data = $pngDataList[$i]
        $bw.Write($bSz); $bw.Write($bSz); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([uint16]1); $bw.Write([uint16]32)
        $bw.Write([uint32]$data.Length); $bw.Write([uint32]$offset)
        $offset += $data.Length
    }
    foreach ($data in $pngDataList) { $bw.Write($data) }
    $bw.Flush(); $bw.Dispose(); $fs.Dispose()
}

$IconPath = Join-Path $OutDir "app.ico"
New-SuiteIconFile -IconPath $IconPath

$cscCandidates = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

$ManifestPath = Join-Path $OutDir "app.manifest"
$ProgramCs = Get-Content (Join-Path $OutDir "Program.cs") -Raw
$VerMatch = [regex]::Match($ProgramCs, 'AssemblyVersion\("(\d+)\.(\d+)\.(\d+)\.\d+"\)')
$VersionTag = if ($VerMatch.Success) { "v$($VerMatch.Groups[1].Value).$($VerMatch.Groups[2].Value).$($VerMatch.Groups[3].Value)" } else { "v1.0.0" }
$VersionedExePath = Join-Path $OutDir "TotalSolutions_${VersionTag}.exe"
$ExePath = Join-Path $OutDir "TotalSolutions.exe"
$CsFiles = Get-ChildItem -Path $OutDir -Filter "*.cs" | ForEach-Object { $_.FullName }

& $csc /nologo /target:winexe /platform:anycpu /optimize+ `
    "/out:$VersionedExePath" `
    "/win32icon:$IconPath" `
    "/win32manifest:$ManifestPath" `
    "/r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll" `
    $CsFiles

if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

Copy-Item $VersionedExePath $ExePath -Force
Copy-Item $VersionedExePath (Join-Path $RootDir "TotalSolutions.exe") -Force
Write-Host "Build succeeded: $VersionedExePath"
