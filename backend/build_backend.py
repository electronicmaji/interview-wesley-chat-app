"""
Build script to compile Python backend using PyInstaller.
This protects the source code by creating a standalone executable.
"""
import os
import sys
import subprocess
import shutil

def main():
    print("Building Python backend with PyInstaller...")
    
    # Ensure PyInstaller is installed
    try:
        import PyInstaller
    except ImportError:
        print("Installing PyInstaller...")
        subprocess.check_call([sys.executable, "-m", "pip", "install", "pyinstaller"])
    
    # Check for embedded API key in environment variable
    embedded_api_key = os.getenv("ANTHROPIC_API_KEY")
    config_path = "config.py"
    original_config_content = None
    
    # If API key is provided, embed it in config.py
    if embedded_api_key:
        print("Embedding API key from ANTHROPIC_API_KEY environment variable...")
        # Backup original config.py if it exists
        if os.path.exists(config_path):
            with open(config_path, 'r', encoding='utf-8') as f:
                original_config_content = f.read()
        
        # Write config.py with embedded API key
        # Use repr() to properly escape the string for Python
        config_content = f'''"""
Configuration module for embedded API key.
This file is modified during build to embed the API key in the executable.
"""

# Embedded API key - set at build time from ANTHROPIC_API_KEY environment variable
# If None or empty, the app will fall back to .env file (for development)
EMBEDDED_API_KEY = {repr(embedded_api_key)}
'''
        with open(config_path, 'w', encoding='utf-8') as f:
            f.write(config_content)
        print("API key embedded in config.py")
    else:
        print("Note: ANTHROPIC_API_KEY not set. Build will use .env file (development mode).")
    
    # Clean previous builds
    if os.path.exists("dist"):
        shutil.rmtree("dist")
    if os.path.exists("build"):
        shutil.rmtree("build")
    if os.path.exists("api.spec"):
        os.remove("api.spec")
    if os.path.exists("chat_backend.spec"):
        os.remove("chat_backend.spec")
    
    # Build with PyInstaller
    # --onefile: Create a single executable (bundles Python runtime)
    # --name: Output name
    # --hidden-import: Ensure dependencies are included
    # --collect-all: Collect all submodules
    # --noconsole: No console window (for Windows)
    cmd = [
        "pyinstaller",
        "--onefile",
        "--name=chat_backend",
        "--paths=.",                     # Add current directory to Python path
        "--hidden-import=api",           # Include api.py module
        "--hidden-import=config",        # Include config.py module
        "--hidden-import=flask",
        "--hidden-import=flask_cors",
        "--hidden-import=anthropic",
        "--hidden-import=dotenv",
        "--collect-all=flask",
        "--collect-all=anthropic",
        "--noconsole",
        "http_server.py"
    ]
    
    if sys.platform == "win32":
        cmd.append("--noconsole")
    
    print(f"Running: {' '.join(cmd)}")
    subprocess.check_call(cmd)
    
    print("\nBuild complete!")
    print(f"Executable location: {os.path.abspath('dist/chat_backend.exe')}")
    
    # Validate that API key is embedded (if not, warn about potential issues)
    if not embedded_api_key:
        print("\n" + "="*70)
        print("WARNING: No API key embedded in executable!")
        print("="*70)
        print("The installed application will FAIL to initialize unless:")
        print("  1. A .env file is provided in the installer (not recommended for production)")
        print("  2. ANTHROPIC_API_KEY environment variable is set on the end-user's machine")
        print("\nFor production builds, embed the API key by setting:")
        print("  $env:ANTHROPIC_API_KEY = 'sk-ant-your-key-here'  (PowerShell)")
        print("  export ANTHROPIC_API_KEY='sk-ant-your-key-here'  (Bash)")
        print("before running the build script.")
        print("="*70 + "\n")
    
    # Restore original config.py if we modified it (to avoid committing keys)
    if embedded_api_key and original_config_content is not None:
        with open(config_path, 'w', encoding='utf-8') as f:
            f.write(original_config_content)
        print("Restored original config.py (removed embedded key from source)")
    elif embedded_api_key and original_config_content is None:
        # If config.py didn't exist, restore to placeholder
        placeholder_config = '''"""
Configuration module for embedded API key.
This file is modified during build to embed the API key in the executable.
"""

# Embedded API key - set at build time from ANTHROPIC_API_KEY environment variable
# If None or empty, the app will fall back to .env file (for development)
EMBEDDED_API_KEY = None
'''
        with open(config_path, 'w', encoding='utf-8') as f:
            f.write(placeholder_config)
        print("Restored config.py placeholder (removed embedded key from source)")
    
    # Copy .env file to dist if it exists (for testing, but should be handled differently in production)
    if os.path.exists(".env"):
        print("Warning: .env file exists. In production, API key should be handled securely.")
        # Don't copy .env to dist - it should be configured separately

if __name__ == "__main__":
    main()
