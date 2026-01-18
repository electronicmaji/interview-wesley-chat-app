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
    
    # Clean previous builds
    if os.path.exists("dist"):
        shutil.rmtree("dist")
    if os.path.exists("build"):
        shutil.rmtree("build")
    if os.path.exists("api.spec"):
        os.remove("api.spec")
    
    # Build with PyInstaller
    # --onefile: Create a single executable
    # --name: Output name
    # --hidden-import: Ensure dependencies are included
    # --collect-all: Collect all submodules
    # --noconsole: No console window (for Windows)
    cmd = [
        "pyinstaller",
        "--onefile",
        "--name=chat_backend",
        "--hidden-import=anthropic",
        "--hidden-import=dotenv",
        "--collect-all=anthropic",
        "--collect-all=dotenv",
        "--noconsole",
        "api.py"
    ]
    
    if sys.platform == "win32":
        cmd.append("--noconsole")
    
    print(f"Running: {' '.join(cmd)}")
    subprocess.check_call(cmd)
    
    print("\nBuild complete!")
    print(f"Executable location: {os.path.abspath('dist/chat_backend.exe')}")
    
    # Copy .env file to dist if it exists (for testing, but should be handled differently in production)
    if os.path.exists(".env"):
        print("Warning: .env file exists. In production, API key should be handled securely.")
        # Don't copy .env to dist - it should be configured separately

if __name__ == "__main__":
    main()
