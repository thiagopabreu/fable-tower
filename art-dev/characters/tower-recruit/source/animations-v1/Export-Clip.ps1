# Rebuild a sheet and a 4x GIF from editable PNG frames and animation.json.
param(
    [Parameter(Mandatory)][string]$Manifest,
    [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase

$clipFile = Get-Item -LiteralPath $Manifest
$clip = Get-Content -Raw -Encoding UTF8 -LiteralPath $clipFile.FullName | ConvertFrom-Json
$width, $height = $clip.frame_size
$scale = 4
$previewWidth = $width * $scale
$previewHeight = $height * $scale
$sheet = [Drawing.Bitmap]::new(($width * $clip.sheet.columns), ($height * $clip.sheet.rows))
$encoder = [Windows.Media.Imaging.GifBitmapEncoder]::new()
$colors = [Collections.Generic.List[Windows.Media.Color]]::new()
$colors.Add([Windows.Media.Color]::FromRgb(85, 96, 108))
$indices = @{}
$frames = @()

try {
    foreach ($file in $clip.frame_files) {
        $frame = [Drawing.Bitmap]::FromFile((Join-Path $clipFile.DirectoryName $file))
        $frames += $frame
        if ($frame.Width -ne $width -or $frame.Height -ne $height) { throw "Unexpected size: $file" }
        for ($y = 0; $y -lt $height; $y++) {
            for ($x = 0; $x -lt $width; $x++) {
                $pixel = $frame.GetPixel($x, $y)
                if ($pixel.A -eq 0) { continue }
                if ($pixel.A -ne 255) { throw "Partial alpha: $file ($x,$y)" }
                if (!$indices.ContainsKey($pixel.ToArgb())) {
                    $indices[$pixel.ToArgb()] = $colors.Count
                    $colors.Add([Windows.Media.Color]::FromRgb($pixel.R,$pixel.G,$pixel.B))
                }
            }
        }
    }
    if ($colors.Count -gt 256) { throw 'Palette exceeds the GIF color limit.' }
    if ($frames.Count -ne $clip.durations_ms.Count) { throw 'One duration is required for each frame.' }
    if ($frames.Count -gt $clip.sheet.rows * $clip.sheet.columns) { throw 'Sheet capacity is too small.' }

    $palette = [Windows.Media.Imaging.BitmapPalette]::new($colors)
    $elapsedMs = 0
    $lastCentisecond = 0
    $gifDelays = @()
    for ($i = 0; $i -lt $frames.Count; $i++) {
        $offsetX = ($i % $clip.sheet.columns) * $width
        $offsetY = [Math]::Floor($i / $clip.sheet.columns) * $height
        $pixels = [byte[]]::new($previewWidth * $previewHeight)
        for ($y = 0; $y -lt $height; $y++) {
            $rowOffset = $y * $scale * $previewWidth
            for ($x = 0; $x -lt $width; $x++) {
                $pixel = $frames[$i].GetPixel($x, $y)
                $sheet.SetPixel(($offsetX + $x), ($offsetY + $y), $pixel)
                if ($pixel.A -eq 0) { continue }
                for ($k = 0; $k -lt $scale; $k++) {
                    $pixels[$rowOffset + $x * $scale + $k] = $indices[$pixel.ToArgb()]
                }
            }
            for ($k = 1; $k -lt $scale; $k++) {
                [Buffer]::BlockCopy($pixels, $rowOffset, $pixels, ($rowOffset + $k * $previewWidth), $previewWidth)
            }
        }
        $bitmap = [Windows.Media.Imaging.BitmapSource]::Create(
            $previewWidth, $previewHeight, 96, 96, [Windows.Media.PixelFormats]::Indexed8,
            $palette, $pixels, $previewWidth)
        $elapsedMs += $clip.durations_ms[$i]
        $nextCentisecond = [Math]::Floor(($elapsedMs + 5) / 10)
        $gifDelays += [uint16]($nextCentisecond - $lastCentisecond)
        $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
        $lastCentisecond = $nextCentisecond
    }

    $out = [IO.Directory]::CreateDirectory($OutputDirectory).FullName
    $sheetFile = Join-Path $out 'sheet.png'
    $gifFile = Join-Path $out 'preview.gif'
    if ((Test-Path -LiteralPath $sheetFile) -or (Test-Path -LiteralPath $gifFile)) {
        throw 'Choose an output directory without sheet.png or preview.gif.'
    }
    $sheet.Save($sheetFile, [Drawing.Imaging.ImageFormat]::Png)
    $memory = [IO.MemoryStream]::new()
    try {
        $encoder.Save($memory)
        $data = $memory.ToArray()
        # Previews repeat for inspection unless the clip should hold its final pose.
        $afterPalette = 13
        if ($data[10] -band 128) { $afterPalette += 3 * (2 -shl ($data[10] -band 7)) }
        [byte[]]$repeat = @(33,255,11) + [Text.Encoding]::ASCII.GetBytes('NETSCAPE2.0') + @(3,1,0,0,0)
        $stream = [IO.File]::Open($gifFile, [IO.FileMode]::CreateNew)
        try {
            $stream.Write($data, 0, $afterPalette)
            if ($clip.preview_loop -ne $false) { $stream.Write($repeat, 0, $repeat.Length) }
            # WPF supplies lossless pixel data. Write a graphic control extension
            # before each image to carry variable frame times across encoders.
            $offset = $afterPalette
            $frameNumber = 0
            while ($data[$offset] -ne 59) {
                $start = $offset
                switch ($data[$offset]) {
                    33 {
                        $extension = $data[$offset + 1]
                        $offset += 2
                        while ($data[$offset]) { $offset += 1 + $data[$offset] }
                        $offset++
                        if ($extension -ne 249) { $stream.Write($data,$start,($offset-$start)) }
                    }
                    44 {
                        $flags = $data[$offset + 9]
                        $offset += 10
                        if ($flags -band 128) { $offset += 3 * (2 -shl ($flags -band 7)) }
                        $offset++  # minimum LZW code size
                        while ($data[$offset]) { $offset += 1 + $data[$offset] }
                        $offset++
                        $delay = $gifDelays[$frameNumber]
                        [byte[]]$control = @(33,249,4,4,($delay -band 255),($delay -shr 8),0,0)
                        $stream.Write($control,0,$control.Length)
                        $stream.Write($data,$start,($offset-$start))
                        $frameNumber++
                    }
                    default { throw "Unexpected GIF block at byte $offset." }
                }
            }
            $stream.WriteByte(59)
        } finally { $stream.Dispose() }
    } finally { $memory.Dispose() }
} finally {
    foreach ($frame in $frames) { $frame.Dispose() }
    $sheet.Dispose()
}
