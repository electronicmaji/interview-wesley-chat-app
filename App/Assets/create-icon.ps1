# PowerShell script to create app-icon.png from SVG using .NET
# This creates a simple PNG icon that Windows can use

Add-Type -AssemblyName System.Drawing

try {
    # Read the SVG file
    $svgPath = Join-Path $PSScriptRoot "chat-icon.svg"
    
    if (-not (Test-Path $svgPath)) {
        Write-Host "Error: chat-icon.svg not found at $svgPath"
        exit 1
    }
    
    Write-Host "Creating app-icon.png from SVG..."
    
    # Create a simple bitmap programmatically (since we can't easily render SVG)
    # We'll create a 256x256 PNG with the chat balloon design
    $size = 256
    $bitmap = New-Object System.Drawing.Bitmap($size, $size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::FromArgb(30, 30, 30)) # Dark background
    
    # Draw blue circle background
    $blueBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(0, 120, 212)) # #0078D4
    $graphics.FillEllipse($blueBrush, 8, 8, 240, 240)
    $blueBrush.Dispose()
    
    # Draw white chat balloon
    $whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $balloonPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    
    # Chat balloon shape (rounded rectangle with tail)
    $balloonRect = New-Object System.Drawing.Rectangle(50, 50, 156, 100)
    $balloonPath.AddRectangle($balloonRect)
    
    # Add tail (triangle)
    $tailPoints = @(
        [System.Drawing.Point]::new(70, 150),
        [System.Drawing.Point]::new(50, 170),
        [System.Drawing.Point]::new(70, 165)
    )
    $balloonPath.AddPolygon($tailPoints)
    
    $graphics.FillPath($whiteBrush, $balloonPath)
    $whiteBrush.Dispose()
    
    # Draw three dots
    $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(0, 120, 212))
    $graphics.FillEllipse($dotBrush, 100, 85, 18, 18)
    $graphics.FillEllipse($dotBrush, 128, 85, 18, 18)
    $graphics.FillEllipse($dotBrush, 156, 85, 18, 18)
    $dotBrush.Dispose()
    
    # Save as PNG
    $outputPath = Join-Path $PSScriptRoot "app-icon.png"
    $bitmap.Save($outputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    
    $graphics.Dispose()
    $bitmap.Dispose()
    
    Write-Host "Successfully created app-icon.png at $outputPath"
    Write-Host "You can now rebuild the app and the icon should appear!"
    
} catch {
    Write-Host "Error creating icon: $_"
    Write-Host ""
    Write-Host "Alternative: Use an online converter:"
    Write-Host "1. Go to https://convertio.co/svg-png/"
    Write-Host "2. Upload chat-icon.svg"
    Write-Host "3. Download as PNG (256x256)"
    Write-Host "4. Save as app-icon.png in this folder"
    exit 1
}
