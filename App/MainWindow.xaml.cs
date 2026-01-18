#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml;
using ChatApp.Pages;
using Windows.UI;

namespace ChatApp
{
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            this.InitializeComponent();
            
            // Customize title bar to match application background
            CustomizeTitleBar();
            
            // Set window icon
            SetWindowIcon();
            
            // Handle window closing to ensure cleanup
            this.AppWindow.Closing += MainWindow_Closing;
            
            ContentFrame.Navigate(typeof(ChatPage));
        }

        private void MainWindow_Closing(Microsoft.UI.Windowing.AppWindow sender, Microsoft.UI.Windowing.AppWindowClosingEventArgs args)
        {
            // Ensure PythonBridge is disposed when window closes
            // This kills the background Python process
            if (ContentFrame.Content is ChatPage chatPage)
            {
                // Call cleanup to dispose PythonBridge and kill backend process
                chatPage.Cleanup();
            }
        }
        
        private void SetWindowIcon()
        {
            try
            {
                // Try multiple path strategies to find the icon file
                var possiblePaths = new List<string>();
                
                // Strategy 1: AppContext.BaseDirectory (executable directory)
                var baseDirectory = System.AppContext.BaseDirectory;
                if (!string.IsNullOrEmpty(baseDirectory))
                {
                    possiblePaths.Add(System.IO.Path.Combine(baseDirectory, "Assets", "app-icon.ico"));
                    possiblePaths.Add(System.IO.Path.Combine(baseDirectory, "Assets", "app-icon.png"));
                }
                
                // Strategy 2: Assembly location
                var assemblyLocation = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(assemblyLocation))
                {
                    var assemblyDir = System.IO.Path.GetDirectoryName(assemblyLocation);
                    if (!string.IsNullOrEmpty(assemblyDir))
                    {
                        possiblePaths.Add(System.IO.Path.Combine(assemblyDir, "Assets", "app-icon.ico"));
                        possiblePaths.Add(System.IO.Path.Combine(assemblyDir, "Assets", "app-icon.png"));
                    }
                }
                
                // Strategy 3: Current directory
                var currentDir = System.IO.Directory.GetCurrentDirectory();
                possiblePaths.Add(System.IO.Path.Combine(currentDir, "Assets", "app-icon.ico"));
                possiblePaths.Add(System.IO.Path.Combine(currentDir, "Assets", "app-icon.png"));
                
                // Strategy 4: Project root (for development)
                var projectRoot = FindProjectRoot();
                if (!string.IsNullOrEmpty(projectRoot))
                {
                    possiblePaths.Add(System.IO.Path.Combine(projectRoot, "App", "Assets", "app-icon.ico"));
                    possiblePaths.Add(System.IO.Path.Combine(projectRoot, "App", "Assets", "app-icon.png"));
                }
                
                // Try each path
                string? foundIconPath = null;
                foreach (var path in possiblePaths)
                {
                    System.Diagnostics.Debug.WriteLine($"[Icon] Checking path: {path}");
                    if (System.IO.File.Exists(path))
                    {
                        foundIconPath = path;
                        System.Diagnostics.Debug.WriteLine($"[Icon] Found icon at: {path}");
                        break;
                    }
                }
                
                if (foundIconPath != null)
                {
                    this.AppWindow.SetIcon(foundIconPath);
                    System.Diagnostics.Debug.WriteLine($"[Icon] Successfully set icon: {foundIconPath}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[Icon] No icon file found. Please create app-icon.ico or app-icon.png in App/Assets/ folder.");
                    System.Diagnostics.Debug.WriteLine("[Icon] You can convert chat-icon.svg using the create-icon.ps1 script or an online converter.");
                }
            }
            catch (Exception ex)
            {
                // Icon file not found or error setting icon - continue without icon
                System.Diagnostics.Debug.WriteLine($"[Icon] Error setting window icon: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[Icon] Stack trace: {ex.StackTrace}");
            }
        }
        
        private string? FindProjectRoot()
        {
            try
            {
                // Try to find project root by looking for .csproj file
                var currentDir = System.IO.Directory.GetCurrentDirectory();
                var dir = new System.IO.DirectoryInfo(currentDir);
                
                for (int i = 0; i < 6 && dir != null; i++)
                {
                    var csprojFiles = dir.GetFiles("*.csproj");
                    if (csprojFiles.Length > 0)
                    {
                        return dir.FullName;
                    }
                    dir = dir.Parent;
                }
            }
            catch
            {
                // Ignore errors
            }
            
            return null;
        }
        
        private void CustomizeTitleBar()
        {
            var titleBar = this.AppWindow.TitleBar;
            
            // Main title bar colors - match application background (#1E1E1E)
            titleBar.BackgroundColor = Color.FromArgb(255, 30, 30, 30); // #1E1E1E
            titleBar.ForegroundColor = Color.FromArgb(255, 255, 255, 255); // White text
            
            // Button colors - same as title bar
            titleBar.ButtonBackgroundColor = Color.FromArgb(255, 30, 30, 30);
            titleBar.ButtonForegroundColor = Color.FromArgb(255, 255, 255, 255);
            
            // Button hover state - slightly lighter
            titleBar.ButtonHoverBackgroundColor = Color.FromArgb(255, 45, 45, 45);
            titleBar.ButtonHoverForegroundColor = Color.FromArgb(255, 255, 255, 255);
            
            // Button pressed state - slightly darker
            titleBar.ButtonPressedBackgroundColor = Color.FromArgb(255, 20, 20, 20);
            titleBar.ButtonPressedForegroundColor = Color.FromArgb(255, 255, 255, 255);
            
            // Inactive window state - slightly darker grey
            titleBar.InactiveBackgroundColor = Color.FromArgb(255, 25, 25, 25);
            titleBar.InactiveForegroundColor = Color.FromArgb(255, 200, 200, 200);
            
            // Extend content into title bar for more immersive look
            titleBar.ExtendsContentIntoTitleBar = true;
        }
    }
}
