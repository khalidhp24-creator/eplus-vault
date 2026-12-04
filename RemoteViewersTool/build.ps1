$ErrorActionPreference = "Stop"
$OutDir = $PSScriptRoot
$RootDir = Split-Path -Parent $OutDir
Add-Type -AssemblyName System.Drawing

function New-RemoteIconFile([string]$IconPath) {
    $sizes = @(16, 32, 48, 256)
    $pngDataList = New-Object System.Collections.Generic.List[byte[]]

    foreach ($sz in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.Clear([System.Drawing.Color]::Transparent)

        $pad = [float]([Math]::Max(1, $sz * 0.06))
        $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($sz - 2 * $pad), ($sz - 2 * $pad))

        # Indigo/Blue gradient badge
        $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $rect,
            [System.Drawing.Color]::FromArgb(255, 124, 58, 237),
            [System.Drawing.Color]::FromArgb(255, 37, 99, 235),
            45.0
        )
        $g.FillEllipse($bgBrush, $rect)

        $penWidth = [float]([Math]::Max(1.5, $sz * 0.065))
        $ringPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 255, 255, 255), $penWidth)
        $g.DrawEllipse($ringPen, $rect)

        # Monitor screen inside badge
        $mw = [float]($sz * 0.48)
        $mh = [float]($sz * 0.34)
        $mx = [float](($sz - $mw) / 2.0)
        $my = [float]($sz * 0.28)
        $monPen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, [float]([Math]::Max(1.2, $sz * 0.055)))
        $g.DrawRectangle($monPen, $mx, $my, $mw, $mh)

        # Stand
        $cx = [float]($sz / 2.0)
        $g.DrawLine($monPen, $cx, ($my + $mh), $cx, ($my + $mh + $sz * 0.10))
        $g.DrawLine($monPen, ($cx - $sz * 0.14), ($my + $mh + $sz * 0.10), ($cx + $sz * 0.14), ($my + $mh + $sz * 0.10))

        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngDataList.Add($ms.ToArray())

        $ms.Dispose()
        $g.Dispose()
        $bmp.Dispose()
    }

    $fs = [System.IO.File]::Create($IconPath)
    $bw = New-Object System.IO.BinaryWriter($fs)
    $bw.Write([uint16]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]$sizes.Count)

    $offset = 6 + (16 * $sizes.Count)
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $s = $sizes[$i]
        $bSz = if ($s -eq 256) { [byte]0 } else { [byte]$s }
        $data = $pngDataList[$i]
        $bw.Write($bSz)
        $bw.Write($bSz)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([uint16]1)
        $bw.Write([uint16]32)
        $bw.Write([uint32]$data.Length)
        $bw.Write([uint32]$offset)
        $offset += $data.Length
    }

    foreach ($data in $pngDataList) {
        $bw.Write($data)
    }

    $bw.Flush()
    $bw.Dispose()
    $fs.Dispose()
}

$IconPath = Join-Path $OutDir "app.ico"
New-RemoteIconFile -IconPath $IconPath

$cscCandidates = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

$CsPath = Join-Path $OutDir "RemoteViewersTool.cs"
$ManifestPath = Join-Path $OutDir "app.manifest"
$ExePath = Join-Path $OutDir "RemoteViewersTool.exe"

& $csc /nologo /target:winexe /platform:anycpu /optimize+ `
    "/out:$ExePath" `
    "/win32icon:$IconPath" `
    "/win32manifest:$ManifestPath" `
    "/r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll" `
    "$CsPath"

if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

Copy-Item $ExePath (Join-Path $RootDir "RemoteViewersToolPro.exe") -Force
try {
    Copy-Item $ExePath (Join-Path $RootDir "RemoteViewersTool.exe") -Force
} catch {
    Write-Host "Note: Root RemoteViewersTool.exe is currently in use; updated RemoteViewersToolPro.exe instead."
}
Write-Host "Build succeeded: $ExePath"
