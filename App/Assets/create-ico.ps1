# PowerShell script to create app-icon.ico from PNG using .NET
# This creates a proper ICO file with multiple resolutions

Add-Type -AssemblyName System.Drawing

try {
    $pngPath = Join-Path $PSScriptRoot "app-icon.png"
    $icoPath = Join-Path $PSScriptRoot "app-icon.ico"
    
    if (-not (Test-Path $pngPath)) {
        Write-Host "Error: app-icon.png not found at $pngPath"
        Write-Host "Please run create-icon.ps1 first to create the PNG file."
        exit 1
    }
    
    Write-Host "Creating app-icon.ico from app-icon.png..."
    
    # Load the PNG
    $sourceImage = [System.Drawing.Image]::FromFile($pngPath)
    
    # Create ICO with multiple sizes (Windows prefers multi-resolution ICO files)
    $sizes = @(256, 128, 64, 48, 32, 16)
    $images = New-Object System.Collections.ArrayList
    
    foreach ($size in $sizes) {
        $resized = New-Object System.Drawing.Bitmap($sourceImage, $size, $size)
        $images.Add($resized) | Out-Null
    }
    
    # Save as ICO
    # Note: .NET doesn't have built-in ICO writer, so we'll use a workaround
    # For now, we'll create a simple ICO by saving the largest size
    # A proper multi-resolution ICO would require additional libraries
    
    # Simple approach: Use the 256x256 as the ICO (Windows will scale it)
    $icoBitmap = New-Object System.Drawing.Bitmap($sourceImage, 256, 256)
    
    # Save using Icon.Save method (requires creating Icon from bitmap)
    # Since we can't easily create multi-resolution ICO with .NET alone,
    # we'll save the largest size and Windows will handle scaling
    
    # Alternative: Just copy PNG and rename, or use external tool
    # For now, let's create a simple ICO file structure
    
    Write-Host "Note: Creating a basic ICO file. For best results with multiple resolutions,"
    Write-Host "use an online converter like https://convertio.co/png-ico/"
    Write-Host ""
    
    # Create ICO file manually (simple format)
    # ICO file format: header + image data
    $icoBytes = New-Object System.Collections.Generic.List[byte]
    
    # ICO header
    $icoBytes.Add(0)  # Reserved
    $icoBytes.Add(0)  # Reserved
    $icoBytes.Add(1)  # Type (1 = ICO)
    $icoBytes.Add(0)  # Type
    $icoBytes.Add(1)  # Number of images
    $icoBytes.Add(0)  # Number of images
    
    # Image directory entry (for 256x256)
    $icoBytes.Add(0)  # Width (0 = 256)
    $icoBytes.Add(0)  # Height (0 = 256)
    $icoBytes.Add(0)  # Color palette
    $icoBytes.Add(0)  # Reserved
    $icoBytes.Add(1)  # Color planes
    $icoBytes.Add(0)
    $icoBytes.Add(32) # Bits per pixel
    $icoBytes.Add(0)
    
    # Get PNG bytes
    $pngStream = New-Object System.IO.MemoryStream
    $icoBitmap.Save($pngStream, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngBytes = $pngStream.ToArray()
    $pngStream.Dispose()
    
    # Image size (4 bytes, little-endian)
    $size = $pngBytes.Length
    $icoBytes.Add([byte]($size -band 0xFF))
    $icoBytes.Add([byte](($size -shr 8) -band 0xFF))
    $icoBytes.Add([byte](($size -shr 16) -band 0xFF))
    $icoBytes.Add([byte](($size -shr 24) -band 0xFF))
    
    # Offset to image data (starts after header + directory = 22 bytes)
    $offset = 22
    $icoBytes.Add([byte]($offset -band 0xFF))
    $icoBytes.Add([byte](($offset -shr 8) -band 0xFF))
    $icoBytes.Add([byte](($offset -shr 16) -band 0xFF))
    $icoBytes.Add([byte](($offset -shr 24) -band 0xFF))
    
    # Append PNG data
    $icoBytes.AddRange($pngBytes)
    
    # Write ICO file
    [System.IO.File]::WriteAllBytes($icoPath, $icoBytes.ToArray())
    
    $sourceImage.Dispose()
    $icoBitmap.Dispose()
    foreach ($img in $images) {
        $img.Dispose()
    }
    
    Write-Host "Successfully created app-icon.ico at $icoPath"
    Write-Host "You can now rebuild the app and the icon should appear in the taskbar!"
    
} catch {
    Write-Host "Error creating ICO: $_"
    Write-Host ""
    Write-Host "Alternative: Use an online converter:"
    Write-Host "1. Go to https://convertio.co/png-ico/"
    Write-Host "2. Upload app-icon.png"
    Write-Host "3. Download the ICO file"
    Write-Host "4. Save as app-icon.ico in this folder"
    exit 1
}
