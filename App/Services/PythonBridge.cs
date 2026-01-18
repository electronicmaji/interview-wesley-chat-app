using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ChatApp.Models;
using Microsoft.Win32;
using Python.Runtime;

namespace ChatApp.Services
{
    public class PythonBridge
    {
        private bool _isInitialized = false;
        private dynamic? _apiModule = null;
        private readonly string _backendPath;

        public PythonBridge()
        {
            // Get the backend directory path
            // Try multiple strategies to find the backend directory
            var currentDir = Directory.GetCurrentDirectory();
            var projectRoot = currentDir;
            
            // Strategy 1: Look for backend directory relative to current directory
            if (Directory.Exists(Path.Combine(currentDir, "backend")))
            {
                _backendPath = Path.Combine(currentDir, "backend");
            }
            // Strategy 2: Go up one level (if running from App/bin)
            else if (Directory.Exists(Path.Combine(Directory.GetParent(currentDir)?.FullName ?? "", "backend")))
            {
                _backendPath = Path.Combine(Directory.GetParent(currentDir)?.FullName ?? "", "backend");
            }
            // Strategy 3: Go up two levels (if running from App/bin/Release/net8.0...)
            else
            {
                var parent = Directory.GetParent(currentDir)?.Parent?.FullName;
                if (parent != null && Directory.Exists(Path.Combine(Directory.GetParent(parent)?.FullName ?? "", "backend")))
                {
                    _backendPath = Path.Combine(Directory.GetParent(parent)?.FullName ?? "", "backend");
                }
                else
                {
                    // Fallback: assume backend is sibling to App directory
                    var appDir = AppDomain.CurrentDomain.BaseDirectory;
                    var rootDir = Directory.GetParent(appDir)?.Parent?.Parent?.Parent?.FullName;
                    _backendPath = rootDir != null ? Path.Combine(rootDir, "backend") : Path.Combine(currentDir, "backend");
                }
            }
        }

        public async Task<bool> InitializeAsync()
        {
            if (_isInitialized)
                return true;

            return await Task.Run(() =>
            {
                try
                {
                    // Find Python DLL
                    var pythonDll = FindPythonDll();
                    if (string.IsNullOrEmpty(pythonDll))
                    {
                        throw new Exception("Python DLL not found. Please ensure Python 3.8 or later is installed and in your PATH.");
                    }

                    // Set Python DLL path
                    Runtime.PythonDLL = pythonDll;

                    // Initialize Python runtime
                    if (!PythonEngine.IsInitialized)
                    {
                        PythonEngine.Initialize();
                    }

                    using (Py.GIL())
                    {
                        // Add backend directory to Python path
                        dynamic sys = Py.Import("sys");
                        if (!sys.path.Contains(_backendPath))
                        {
                            sys.path.insert(0, _backendPath);
                        }

                        // Import the api module
                        _apiModule = Py.Import("api");

                        // Initialize the backend
                        bool initResult = _apiModule.initialize();
                        if (!initResult)
                        {
                            throw new Exception("Failed to initialize Python backend. Check your API key.");
                        }

                        _isInitialized = true;
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception($"Failed to initialize Python bridge: {ex.Message}", ex);
                }
            });
        }

        public async Task<string> SendMessageAsync(string message)
        {
            if (!_isInitialized || _apiModule == null)
                throw new InvalidOperationException("Python bridge not initialized");

            return await Task.Run(() =>
            {
                using (Py.GIL())
                {
                    try
                    {
                        var result = _apiModule.send_message(message);
                        return result.ToString();
                    }
                    catch (PythonException ex)
                    {
                        throw new Exception($"Python error: {ex.Message}", ex);
                    }
                }
            });
        }

        public async Task<bool> StartStreamingChatAsync(string message)
        {
            if (!_isInitialized || _apiModule == null)
                throw new InvalidOperationException("Python bridge not initialized");

            return await Task.Run(() =>
            {
                using (Py.GIL())
                {
                    try
                    {
                        var result = _apiModule.start_streaming_chat(message);
                        return (bool)result;
                    }
                    catch (PythonException ex)
                    {
                        throw new Exception($"Python error: {ex.Message}", ex);
                    }
                }
            });
        }

        public async Task<List<StreamChunk>> PollStreamingChunksAsync()
        {
            if (!_isInitialized || _apiModule == null)
                return new List<StreamChunk>();

            return await Task.Run(() =>
            {
                using (Py.GIL())
                {
                    try
                    {
                        var chunks = _apiModule.get_streaming_chunks();
                        var result = new List<StreamChunk>();

                        foreach (PyObject chunk in chunks)
                        {
                            var streamChunk = new StreamChunk();
                            
                            try
                            {
                                dynamic chunkDict = chunk;
                                streamChunk.Type = chunkDict["type"]?.ToString() ?? "";
                                
                                if (chunkDict.HasKey("text"))
                                {
                                    streamChunk.Text = chunkDict["text"]?.ToString() ?? "";
                                }
                                
                                if (chunkDict.HasKey("block_type"))
                                {
                                    streamChunk.BlockType = chunkDict["block_type"]?.ToString() ?? "";
                                }
                                
                                if (chunkDict.HasKey("message"))
                                {
                                    streamChunk.Message = chunkDict["message"]?.ToString() ?? "";
                                }

                                result.Add(streamChunk);
                            }
                            catch
                            {
                                // Skip invalid chunks
                                continue;
                            }
                        }

                        return result;
                    }
                    catch (PythonException ex)
                    {
                        throw new Exception($"Python error: {ex.Message}", ex);
                    }
                }
            });
        }

        public async Task<bool> IsStreamingCompleteAsync()
        {
            if (!_isInitialized || _apiModule == null)
                return true;

            return await Task.Run(() =>
            {
                using (Py.GIL())
                {
                    try
                    {
                        var result = _apiModule.is_streaming_complete();
                        return (bool)result;
                    }
                    catch (PythonException ex)
                    {
                        throw new Exception($"Python error: {ex.Message}", ex);
                    }
                }
            });
        }

        public async Task<string> GetStreamingErrorAsync()
        {
            if (!_isInitialized || _apiModule == null)
                return string.Empty;

            return await Task.Run(() =>
            {
                using (Py.GIL())
                {
                    try
                    {
                        var result = _apiModule.get_streaming_error();
                        return result?.ToString() ?? string.Empty;
                    }
                    catch (PythonException ex)
                    {
                        return $"Error getting streaming error: {ex.Message}";
                    }
                }
            });
        }

        public async Task<bool> ClearHistoryAsync()
        {
            if (!_isInitialized || _apiModule == null)
                return false;

            return await Task.Run(() =>
            {
                using (Py.GIL())
                {
                    try
                    {
                        var result = _apiModule.clear_history();
                        return (bool)result;
                    }
                    catch (PythonException ex)
                    {
                        throw new Exception($"Python error: {ex.Message}", ex);
                    }
                }
            });
        }

        private string? FindPythonDll()
        {
            // First, check environment variable (highest priority)
            var envDll = Environment.GetEnvironmentVariable("PYTHONNET_PYDLL");
            if (!string.IsNullOrEmpty(envDll) && File.Exists(envDll))
            {
                return envDll;
            }

            // Strategy 1: Find Python executable and derive DLL name
            var pythonExe = FindPythonExecutable();
            if (!string.IsNullOrEmpty(pythonExe))
            {
                var pythonDir = Path.GetDirectoryName(pythonExe);
                if (pythonDir != null)
                {
                    // Try python3.dll first (Python 3.11+ unified DLL)
                    var python3Dll = Path.Combine(pythonDir, "python3.dll");
                    if (File.Exists(python3Dll))
                    {
                        return python3Dll;
                    }

                    // Try to extract version from executable name (e.g., python3.14.exe -> python314.dll)
                    var exeName = Path.GetFileNameWithoutExtension(pythonExe);
                    var versionMatch = Regex.Match(exeName, @"python(\d)(\d+)");
                    if (versionMatch.Success)
                    {
                        var major = versionMatch.Groups[1].Value;
                        var minor = versionMatch.Groups[2].Value;
                        var versionedDll = Path.Combine(pythonDir, $"python{major}{minor}.dll");
                        if (File.Exists(versionedDll))
                        {
                            return versionedDll;
                        }
                    }

                    // Fallback: try common version patterns
                    for (int minor = 14; minor >= 8; minor--)
                    {
                        var dllPath = Path.Combine(pythonDir, $"python3{minor}.dll");
                        if (File.Exists(dllPath))
                        {
                            return dllPath;
                        }
                    }
                }
            }

            // Strategy 2: Search common installation directories for any Python version
            var commonPaths = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                @"C:\Python",
            };

            foreach (var basePath in commonPaths)
            {
                if (string.IsNullOrEmpty(basePath) || !Directory.Exists(basePath))
                    continue;

                // Look in basePath\Python3XX directories
                try
                {
                    var pythonDirs = Directory.GetDirectories(basePath, "Python*");
                    foreach (var pythonDir in pythonDirs)
                    {
                        // Try python3.dll
                        var python3Dll = Path.Combine(pythonDir, "python3.dll");
                        if (File.Exists(python3Dll))
                        {
                            return python3Dll;
                        }

                        // Try versioned DLLs
                        for (int minor = 14; minor >= 8; minor--)
                        {
                            var dllPath = Path.Combine(pythonDir, $"python3{minor}.dll");
                            if (File.Exists(dllPath))
                            {
                                return dllPath;
                            }
                        }
                    }
                }
                catch
                {
                    // Ignore errors when searching directories
                }
            }

            // Strategy 3: Search in user's AppData\Local\Programs\Python
            var userPythonPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "Python");
            
            if (Directory.Exists(userPythonPath))
            {
                try
                {
                    var pythonDirs = Directory.GetDirectories(userPythonPath, "Python*");
                    foreach (var pythonDir in pythonDirs)
                    {
                        var python3Dll = Path.Combine(pythonDir, "python3.dll");
                        if (File.Exists(python3Dll))
                        {
                            return python3Dll;
                        }

                        for (int minor = 14; minor >= 8; minor--)
                        {
                            var dllPath = Path.Combine(pythonDir, $"python3{minor}.dll");
                            if (File.Exists(dllPath))
                            {
                                return dllPath;
                            }
                        }
                    }
                }
                catch
                {
                    // Ignore errors
                }
            }

            return null;
        }

        private string? FindPythonExecutable()
        {
            // Try python3.exe first (works on most systems)
            var executables = new[] { "python3.exe", "python.exe" };
            var paths = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? Array.Empty<string>();

            foreach (var exeName in executables)
            {
                foreach (var path in paths)
                {
                    if (string.IsNullOrEmpty(path))
                        continue;

                    var fullPath = Path.Combine(path, exeName);
                    if (File.Exists(fullPath))
                    {
                        return fullPath;
                    }
                }
            }

            // Try to find via Windows registry (Python Launcher)
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Python\PythonCore"))
                {
                    if (key != null)
                    {
                        var subKeys = key.GetSubKeyNames();
                        // Get the latest version
                        var versions = subKeys
                            .Where(k => Regex.IsMatch(k, @"^\d+\.\d+$"))
                            .OrderByDescending(v => Version.Parse(v))
                            .ToList();

                        foreach (var version in versions)
                        {
                            var installPathKey = key.OpenSubKey($"{version}\\InstallPath");
                            if (installPathKey != null)
                            {
                                var installPath = installPathKey.GetValue("ExecutablePath")?.ToString();
                                if (!string.IsNullOrEmpty(installPath) && File.Exists(installPath))
                                {
                                    return installPath;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore registry errors
            }

            return null;
        }

        public void Shutdown()
        {
            if (PythonEngine.IsInitialized)
            {
                PythonEngine.Shutdown();
                _isInitialized = false;
                _apiModule = null;
            }
        }
    }
}
