#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ChatApp.Models;
using Microsoft.Win32;

namespace ChatApp.Services
{
    public class PythonBridge : IDisposable
    {
        private bool _isInitialized = false;
        
        public bool IsInitialized => _isInitialized;
        private Process? _pythonProcess = null;
        private readonly HttpClient _httpClient;
        private readonly string _backendPath;
        private readonly string _pythonExePath;
        private const string BaseUrl = "http://localhost:8765";
        private const int ServerStartupTimeout = 10000; // 10 seconds

        public PythonBridge()
        {
            // Find backend directory - it should be at the project root (same level as App directory)
            _backendPath = FindBackendDirectory() ?? throw new Exception("Backend directory not found. Please ensure the 'backend' folder exists at the project root.");

            // Find Python executable - validate it actually works
            _pythonExePath = FindPythonExecutable() ?? throw new Exception("Python executable not found. Please ensure Python 3.8 or later is installed. Install from https://www.python.org/downloads/ (not the Microsoft Store).");
            
            // Verify the Python executable actually works (not a Store alias)
            if (!ValidatePythonExecutable(_pythonExePath))
            {
                throw new Exception($"Found Python at '{_pythonExePath}' but it appears to be a Windows Store alias (non-functional). Please install Python from https://www.python.org/downloads/ or disable Store aliases in Settings > Apps > Advanced app settings > App execution aliases.");
            }

            // Create HttpClient with timeout
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30),
                BaseAddress = new Uri(BaseUrl)
            };
        }

        private string? FindBackendDirectory()
        {
            // Strategy 1: Check current working directory
            var currentDir = Directory.GetCurrentDirectory();
            var backendPath = Path.Combine(currentDir, "backend");
            if (Directory.Exists(backendPath))
            {
                return backendPath;
            }

            // Strategy 2: Check parent of current directory
            var parentDir = Directory.GetParent(currentDir)?.FullName;
            if (parentDir != null)
            {
                backendPath = Path.Combine(parentDir, "backend");
                if (Directory.Exists(backendPath))
                {
                    return backendPath;
                }
            }

            // Strategy 3: Navigate up from AppDomain.CurrentDomain.BaseDirectory (where app is running)
            // App is typically in App\bin\x64\Debug\net8.0-windows10.0.19041.0\
            // We need to go up to the project root where backend\ is located
            var appBaseDir = AppDomain.CurrentDomain.BaseDirectory;
            var searchDir = new DirectoryInfo(appBaseDir);
            
            // Search up to 6 levels to find the project root (where backend folder is)
            for (int i = 0; i < 6 && searchDir != null; i++)
            {
                backendPath = Path.Combine(searchDir.FullName, "backend");
                if (Directory.Exists(backendPath))
                {
                    return backendPath;
                }
                
                searchDir = searchDir.Parent;
            }

            return null;
        }

        public async Task<bool> InitializeAsync()
        {
            if (_isInitialized)
                return true;

            try
            {
                // First, try to connect to existing server
                // If it works, reuse it (might be from previous run)
                try
                {
                    using (var testClient = new HttpClient { Timeout = TimeSpan.FromSeconds(2) })
                    {
                        testClient.BaseAddress = new Uri(BaseUrl);
                        var testResponse = await testClient.GetAsync("/health");
                        if (testResponse.IsSuccessStatusCode)
                        {
                            System.Diagnostics.Debug.WriteLine("[PythonBridge] Existing server found, reusing it");
                            // Server is already running, just initialize
                            var existingInitResult = await CallHttpMethod<bool>("initialize", HttpMethod.Post, null);
                            if (existingInitResult)
                            {
                                _isInitialized = true;
                                return true;
                            }
                        }
                    }
                }
                catch
                {
                    // No existing server or it's not responding, continue to start a new one
                    System.Diagnostics.Debug.WriteLine("[PythonBridge] No existing server found, starting new one");
                }

                // Start Python HTTP server
                var serverScript = Path.Combine(_backendPath, "http_server.py");
                if (!File.Exists(serverScript))
                {
                    throw new Exception($"Python HTTP server script not found at {serverScript}");
                }

                // Start Python HTTP server process (no stdin/stdout redirection needed)
                var arguments = _pythonExePath.EndsWith("py.exe", StringComparison.OrdinalIgnoreCase) 
                    ? $"-3 \"{serverScript}\"" 
                    : $"\"{serverScript}\"";

                var startInfo = new ProcessStartInfo
                {
                    FileName = _pythonExePath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = false, // Don't need stdout
                    RedirectStandardError = true,   // Capture stderr for errors
                    CreateNoWindow = true,
                    WorkingDirectory = _backendPath
                };

                _pythonProcess = new Process { StartInfo = startInfo };
                _pythonProcess.Start();
                
                System.Diagnostics.Debug.WriteLine($"[PythonBridge] Python HTTP server process started, PID: {_pythonProcess.Id}");

                // Wait for server to be ready by polling /health endpoint
                var serverReady = await WaitForServerReadyAsync();
                if (!serverReady)
                {
                    if (_pythonProcess.HasExited)
                    {
                        var error = _pythonProcess.StandardError.ReadToEnd();
                        throw new Exception($"Python HTTP server exited. Exit code: {_pythonProcess.ExitCode}. Error: {error}");
                    }
                    throw new Exception("Python HTTP server did not become ready within timeout period.");
                }

                System.Diagnostics.Debug.WriteLine("[PythonBridge] Server is ready, calling initialize endpoint...");

                // Call initialize endpoint
                var initResult = await CallHttpMethod<bool>("initialize", HttpMethod.Post, null);
                
                if (!initResult)
                {
                    throw new Exception("Failed to initialize Python backend. Check your API key in the .env file.");
                }

                _isInitialized = true;
                System.Diagnostics.Debug.WriteLine("[PythonBridge] Initialization successful");
                return true;
            }
            catch (Exception ex)
            {
                if (_pythonProcess != null && !_pythonProcess.HasExited)
                {
                    _pythonProcess.Kill();
                    _pythonProcess = null;
                }
                throw new Exception($"Failed to initialize Python bridge: {ex.Message}", ex);
            }
        }

        private async Task<bool> WaitForServerReadyAsync()
        {
            var startTime = DateTime.UtcNow;
            var timeout = TimeSpan.FromMilliseconds(ServerStartupTimeout);

            while (DateTime.UtcNow - startTime < timeout)
            {
                try
                {
                    if (_pythonProcess == null || _pythonProcess.HasExited)
                    {
                        return false;
                    }

                    var response = await _httpClient.GetAsync("/health");
                    if (response.IsSuccessStatusCode)
                    {
                        System.Diagnostics.Debug.WriteLine("[PythonBridge] Server health check passed");
                        return true;
                    }
                }
                catch (HttpRequestException)
                {
                    // Server not ready yet, wait and retry
                    await Task.Delay(200);
                    continue;
                }
                catch (TaskCanceledException)
                {
                    // Timeout, wait and retry
                    await Task.Delay(200);
                    continue;
                }
            }

            return false;
        }

        private async Task<T> CallHttpMethod<T>(string endpoint, HttpMethod method, Dictionary<string, object>? parameters)
        {
            try
            {
                HttpRequestMessage? request = null;
                
                if (method == HttpMethod.Post)
                {
                    var jsonContent = parameters != null 
                        ? JsonSerializer.Serialize(parameters)
                        : "{}";
                    
                    request = new HttpRequestMessage(HttpMethod.Post, $"/{endpoint}")
                    {
                        Content = new StringContent(jsonContent, Encoding.UTF8, "application/json")
                    };
                    
                    System.Diagnostics.Debug.WriteLine($"[PythonBridge] POST /{endpoint}: {jsonContent}");
                }
                else
                {
                    request = new HttpRequestMessage(HttpMethod.Get, $"/{endpoint}");
                    System.Diagnostics.Debug.WriteLine($"[PythonBridge] GET /{endpoint}");
                }

                var response = await _httpClient.SendAsync(request);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                System.Diagnostics.Debug.WriteLine($"[PythonBridge] Response ({response.StatusCode}): {responseContent}");

                if (!response.IsSuccessStatusCode)
                {
                    // Try to parse error message
                    try
                    {
                        var errorDoc = JsonDocument.Parse(responseContent);
                        if (errorDoc.RootElement.TryGetProperty("error", out var errorElement))
                        {
                            var errorMsg = errorElement.GetString() ?? "Unknown error";
                            throw new Exception($"HTTP {response.StatusCode}: {errorMsg}");
                        }
                    }
                    catch
                    {
                        // If we can't parse error, use status code
                    }
                    
                    throw new Exception($"HTTP request failed with status {response.StatusCode}: {responseContent}");
                }

                // Parse response JSON
                using (var doc = JsonDocument.Parse(responseContent))
                {
                    var root = doc.RootElement;
                    
                    if (root.TryGetProperty("result", out var resultElement))
                    {
                        // Convert result to T
                        if (typeof(T) == typeof(bool))
                        {
                            return (T)(object)resultElement.GetBoolean();
                        }
                        else if (typeof(T) == typeof(string))
                        {
                            return (T)(object)(resultElement.GetString() ?? string.Empty);
                        }
                        else if (typeof(T) == typeof(List<StreamChunk>))
                        {
                            var chunks = new List<StreamChunk>();
                            if (resultElement.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var chunkElement in resultElement.EnumerateArray())
                                {
                                    var chunk = new StreamChunk();
                                    
                                    if (chunkElement.TryGetProperty("type", out var typeElement))
                                        chunk.Type = typeElement.GetString() ?? "";
                                    
                                    if (chunkElement.TryGetProperty("text", out var textElement))
                                        chunk.Text = textElement.GetString() ?? "";
                                    
                                    if (chunkElement.TryGetProperty("block_type", out var blockTypeElement))
                                        chunk.BlockType = blockTypeElement.GetString() ?? "";
                                    
                                    if (chunkElement.TryGetProperty("message", out var messageElement))
                                        chunk.Message = messageElement.GetString() ?? "";
                                    
                                    chunks.Add(chunk);
                                }
                            }
                            return (T)(object)chunks;
                        }
                        
                        throw new NotSupportedException($"Type {typeof(T)} is not supported");
                    }
                    else if (root.TryGetProperty("error", out var errorElement))
                    {
                        var errorMsg = errorElement.GetString() ?? "Unknown error";
                        throw new Exception($"Python error: {errorMsg}");
                    }
                    else
                    {
                        throw new Exception("Invalid response format: missing 'result' or 'error'");
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                throw new Exception($"HTTP request failed: {ex.Message}", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new Exception($"HTTP request timed out: {ex.Message}", ex);
            }
        }

        public async Task<bool> StartStreamingChatAsync(string message)
        {
            if (!_isInitialized)
                throw new InvalidOperationException("Python bridge not initialized");

            var parameters = new Dictionary<string, object> { ["message"] = message };
            return await CallHttpMethod<bool>("start_streaming_chat", HttpMethod.Post, parameters);
        }

        public async Task<List<StreamChunk>> PollStreamingChunksAsync()
        {
            if (!_isInitialized)
                return new List<StreamChunk>();

            return await CallHttpMethod<List<StreamChunk>>("poll_streaming_chunks", HttpMethod.Get, null);
        }

        public async Task<bool> IsStreamingCompleteAsync()
        {
            if (!_isInitialized)
                return true;

            return await CallHttpMethod<bool>("is_streaming_complete", HttpMethod.Get, null);
        }

        public async Task<string> GetStreamingErrorAsync()
        {
            if (!_isInitialized)
                return string.Empty;

            return await CallHttpMethod<string>("get_streaming_error", HttpMethod.Get, null);
        }

        public async Task<bool> ClearHistoryAsync()
        {
            if (!_isInitialized)
                return false;

            return await CallHttpMethod<bool>("clear_history", HttpMethod.Post, null);
        }

        private string? FindPythonExecutable()
        {
            // Strategy 1: Check common installation directories directly (bypassing PATH to avoid Store aliases)
            var commonPaths = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Python"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Python"),
                @"C:\Python",
                !string.IsNullOrEmpty(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)) 
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Python") 
                    : null
            }.Where(p => p != null).ToArray();

            foreach (var basePath in commonPaths)
            {
                if (string.IsNullOrEmpty(basePath) || !Directory.Exists(basePath))
                    continue;

                try
                {
                    // Look for Python directories (Python312, Python313, etc.)
                    var pythonDirs = Directory.GetDirectories(basePath, "Python*");
                    foreach (var pythonDir in pythonDirs.OrderByDescending(d => d))
                    {
                        var pythonExe = Path.Combine(pythonDir, "python.exe");
                        if (File.Exists(pythonExe))
                        {
                            // Verify it's not a Store alias (aliases are typically in WindowsApps)
                            if (!pythonExe.Contains("WindowsApps"))
                            {
                                return pythonExe;
                            }
                        }
                    }
                }
                catch
                {
                    // Ignore errors
                }
            }

            // Strategy 2: Try py launcher (Python Launcher for Windows)
            var pyPaths = new[] { "py.exe", "py" };
            var systemPaths = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? Array.Empty<string>();
            
            foreach (var pyName in pyPaths)
            {
                foreach (var path in systemPaths)
                {
                    if (string.IsNullOrEmpty(path))
                        continue;

                    var pyPath = Path.Combine(path, pyName);
                    if (File.Exists(pyPath) && !pyPath.Contains("WindowsApps"))
                    {
                        // py.exe launcher works with -3 flag for Python 3
                        return pyPath;
                    }
                }
            }

            // Strategy 3: Search PATH, but skip Windows Store aliases
            var executables = new[] { "python3.exe", "python.exe" };
            
            foreach (var exeName in executables)
            {
                foreach (var path in systemPaths)
                {
                    if (string.IsNullOrEmpty(path))
                        continue;

                    // Skip Windows Store aliases directory
                    if (path.Contains("WindowsApps"))
                        continue;

                    var fullPath = Path.Combine(path, exeName);
                    if (File.Exists(fullPath))
                    {
                        return fullPath;
                    }
                }
            }

            // Strategy 4: Try Windows registry (Python Launcher registry entries)
            try
            {
                // Check both CurrentUser and LocalMachine
                var registryRoots = new[]
                {
                    Registry.CurrentUser.OpenSubKey(@"Software\Python\PythonCore"),
                    Registry.LocalMachine.OpenSubKey(@"Software\Python\PythonCore")
                };

                foreach (var key in registryRoots)
                {
                    if (key == null)
                        continue;

                    try
                    {
                        var versions = key.GetSubKeyNames()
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
                                    // Skip Store aliases
                                    if (!installPath.Contains("WindowsApps"))
                                    {
                                        return installPath;
                                    }
                                }

                                // Also try InstallPath (folder path)
                                var installFolder = installPath ?? installPathKey.GetValue("")?.ToString();
                                
                                if (!string.IsNullOrEmpty(installFolder))
                                {
                                    var pythonExe = Path.Combine(installFolder, "python.exe");
                                    if (File.Exists(pythonExe) && !pythonExe.Contains("WindowsApps"))
                                    {
                                        return pythonExe;
                                    }
                                }
                            }
                        }
                    }
                    finally
                    {
                        key?.Dispose();
                    }
                }
            }
            catch
            {
                // Ignore registry errors
            }

            return null;
        }

        private bool ValidatePythonExecutable(string pythonExe)
        {
            try
            {
                // Test if Python executable actually works (not a Store alias)
                // Store aliases fail immediately with a specific error message
                var startInfo = new ProcessStartInfo
                {
                    FileName = pythonExe,
                    Arguments = "--version",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process == null)
                        return false;

                    process.WaitForExit(2000); // Wait up to 2 seconds
                    
                    if (process.HasExited)
                    {
                        var error = process.StandardError.ReadToEnd();
                        var output = process.StandardOutput.ReadToEnd();
                        
                        // Store aliases produce this specific error message
                        if (error.Contains("Microsoft Store") || error.Contains("App execution aliases"))
                        {
                            return false;
                        }
                        
                        // Valid Python should exit with code 0 and produce version output
                        // Or at least not produce Store error messages
                        return process.ExitCode == 0 || !string.IsNullOrEmpty(output);
                    }
                    else
                    {
                        // Still running after 2 seconds, kill it and assume it's valid
                        process.Kill();
                        process.WaitForExit(500);
                        return true;
                    }
                }
            }
            catch
            {
                // If we can't validate, assume it's invalid to be safe
                return false;
            }
        }

        public void Shutdown()
        {
            if (_pythonProcess != null && !_pythonProcess.HasExited)
            {
                _pythonProcess.Kill();
                _pythonProcess.WaitForExit(1000);
                _pythonProcess = null;
            }
            _isInitialized = false;
        }

        public void Dispose()
        {
            Shutdown();
            _pythonProcess?.Dispose();
            _httpClient?.Dispose();
        }
    }
}
