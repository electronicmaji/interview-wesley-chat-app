# App Icon Setup

To use a custom icon for the app in the Windows taskbar:

## Option 1: Convert SVG to ICO/PNG (Recommended)

1. Open `chat-icon.svg` in a browser or image editor
2. Export/save as PNG at these sizes:
   - 16x16
   - 32x32
   - 48x48
   - 256x256
3. Create an ICO file from the PNGs, or use the 256x256 PNG directly
4. Save as `app-icon.ico` or `app-icon.png` in this Assets folder

## Option 2: Use Online Converter

1. Go to https://convertio.co/svg-ico/ or similar
2. Upload `chat-icon.svg`
3. Download the ICO file
4. Rename to `app-icon.ico` and place in this Assets folder

## Option 3: Quick PNG Creation

If you have ImageMagick or similar tool:
```powershell
magick convert chat-icon.svg -resize 256x256 app-icon.png
```

The app will automatically use `app-icon.ico` or `app-icon.png` if present in the Assets folder.
