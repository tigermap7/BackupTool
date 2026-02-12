Add-Type -AssemblyName System.Drawing

$pngPath = "c:\Users\tiger\Desktop\BackupTool\BackupTool\Resources\app_icon.png"
$icoPath = "c:\Users\tiger\Desktop\BackupTool\BackupTool\Resources\app_icon.ico"

# PNG 로드
$img = [System.Drawing.Image]::FromFile($pngPath)

# 여러 크기의 비트맵 생성
$sizes = @(256, 128, 64, 48, 32, 16)
$bitmaps = @()

foreach ($size in $sizes) {
    $bitmap = New-Object System.Drawing.Bitmap($size, $size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.DrawImage($img, 0, 0, $size, $size)
    $graphics.Dispose()
    $bitmaps += $bitmap
}

# ICO 파일 생성
$stream = [System.IO.FileStream]::new($icoPath, [System.IO.FileMode]::Create)
$writer = [System.IO.BinaryWriter]::new($stream)

# ICO 헤더
$writer.Write([UInt16]0)  # Reserved
$writer.Write([UInt16]1)  # Type (1 = ICO)
$writer.Write([UInt16]$bitmaps.Count)  # Number of images

# 이미지 디렉토리
$offset = 6 + ($bitmaps.Count * 16)
foreach ($bitmap in $bitmaps) {
    $ms = New-Object System.IO.MemoryStream
    $bitmap.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $imageData = $ms.ToArray()
    $ms.Dispose()
    
    $width = if ($bitmap.Width -eq 256) { 0 } else { $bitmap.Width }
    $height = if ($bitmap.Height -eq 256) { 0 } else { $bitmap.Height }
    $writer.Write([Byte]$width)  # Width (0 = 256)
    $writer.Write([Byte]$height)  # Height (0 = 256)
    $writer.Write([Byte]0)  # Color palette
    $writer.Write([Byte]0)  # Reserved
    $writer.Write([UInt16]1)  # Color planes
    $writer.Write([UInt16]32)  # Bits per pixel
    $writer.Write([UInt32]$imageData.Length)  # Image size
    $writer.Write([UInt32]$offset)  # Image offset
    
    $offset += $imageData.Length
}

# 이미지 데이터
foreach ($bitmap in $bitmaps) {
    $ms = New-Object System.IO.MemoryStream
    $bitmap.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $imageData = $ms.ToArray()
    $writer.Write($imageData)
    $ms.Dispose()
    $bitmap.Dispose()
}

$writer.Close()
$stream.Close()
$img.Dispose()

Write-Host "ICO file created successfully at: $icoPath"
