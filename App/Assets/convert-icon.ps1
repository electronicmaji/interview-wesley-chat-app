# PowerShell script to convert SVG to ICO/PNG for Windows app icon
# Requires: ImageMagick (install via: winget install ImageMagick.ImageMagick)
# Or use online converter: https://convertio.co/svg-ico/

Write-Host "Converting chat-icon.svg to app-icon.png and app-icon.ico..."

# Check if ImageMagick is available
$magick = Get-Command magick -ErrorAction SilentlyContinue

if ($magick) {
    Write-Host "Using ImageMagick..."
    
    # Create PNG (256x256 for high quality)
    magick convert "chat-icon.svg" -resize 256x256 -background none "app-icon.png"
    Write-Host "Created app-icon.png"
    
    # Create ICO with multiple sizes
    magick convert "chat-icon.svg" -resize 256x256 -background none "app-icon-256.png"
    magick convert "chat-icon.svg" -resize 128x128 -background none "app-icon-128.png"
    magick convert "chat-icon.svg" -resize 64x64 -background none "app-icon-64.png"
    magick convert "chat-icon.svg" -resize 48x48 -background none "app-icon-48.png"
    magick convert "chat-icon.svg" -resize 32x32 -background none "app-icon-32.png"
    magick convert "chat-icon.svg" -resize 16x16 -background none "app-icon-16.png"
    
    # Combine into ICO
    magick convert app-icon-*.png app-icon.ico
    Remove-Item app-icon-*.png
    
    Write-Host "Created app-icon.ico"
    Write-Host "Done! The app will now use this icon."
} else {
    Write-Host "ImageMagick not found. Please use one of these options:"
    Write-Host ""
    Write-Host "Option 1: Install ImageMagick"
    Write-Host "  winget install ImageMagick.ImageMagick"
    Write-Host "  Then run this script again"
    Write-Host ""
    Write-Host "Option 2: Use online converter"
    Write-Host "  1. Go to https://convertio.co/svg-ico/"
    Write-Host "  2. Upload chat-icon.svg"
    Write-Host "  3. Download the ICO file"
    Write-Host "  4. Rename to app-icon.ico and place in this folder"
    Write-Host ""
    Write-Host "Option 3: Use any image editor"
    Write-Host "  1. Open chat-icon.svg in your image editor"
    Write-Host "  2. Export as PNG (256x256) or ICO"
    Write-Host "  3. Save as app-icon.png or app-icon.ico"
}
