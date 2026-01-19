#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml;
using ChatApp.Pages;
using ChatApp.Utilities;
using Windows.UI;
using Windows.UI.ViewManagement;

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
            
            // Listen for system theme changes to update title bar colors
            var uiSettings = new UISettings();
            uiSettings.ColorValuesChanged += UISettings_ColorValuesChanged;
            
            ContentFrame.Navigate(typeof(ChatPage));
        }
        
        private void UISettings_ColorValuesChanged(UISettings sender, object args)
        {
            // Theme changed - update title bar colors
            // Use DispatcherQueue to ensure we're on the UI thread
            this.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Normal, () =>
            {
                CustomizeTitleBar();
            });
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
                // Use PathHelper to find icon file
                var iconPath = PathHelper.ResolveFilePath("Assets\\app-icon.ico", "App\\Assets\\app-icon.ico") 
                            ?? PathHelper.ResolveFilePath("Assets\\app-icon.png", "App\\Assets\\app-icon.png");
                
                if (iconPath != null)
                {
                    System.Diagnostics.Debug.WriteLine($"[Icon] Found icon at: {iconPath}");
                    this.AppWindow.SetIcon(iconPath);
                    System.Diagnostics.Debug.WriteLine($"[Icon] Successfully set icon: {iconPath}");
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
        
        private void CustomizeTitleBar()
        {
            var titleBar = this.AppWindow.TitleBar;
            
            // Detect current theme (Light or Dark)
            var theme = Application.Current.RequestedTheme;
            
            if (theme == ApplicationTheme.Dark)
            {
                // Dark theme - use dark colors with white text
                titleBar.BackgroundColor = Color.FromArgb(255, 30, 30, 30); // #1E1E1E
                titleBar.ForegroundColor = Color.FromArgb(255, 255, 255, 255); // White text
                
                titleBar.ButtonBackgroundColor = Color.FromArgb(255, 30, 30, 30);
                titleBar.ButtonForegroundColor = Color.FromArgb(255, 255, 255, 255);
                
                titleBar.ButtonHoverBackgroundColor = Color.FromArgb(255, 45, 45, 45);
                titleBar.ButtonHoverForegroundColor = Color.FromArgb(255, 255, 255, 255);
                
                titleBar.ButtonPressedBackgroundColor = Color.FromArgb(255, 20, 20, 20);
                titleBar.ButtonPressedForegroundColor = Color.FromArgb(255, 255, 255, 255);
                
                titleBar.InactiveBackgroundColor = Color.FromArgb(255, 25, 25, 25);
                titleBar.InactiveForegroundColor = Color.FromArgb(255, 200, 200, 200);
            }
            else
            {
                // Light theme - use light colors with dark text
                titleBar.BackgroundColor = Color.FromArgb(255, 243, 243, 243); // Light gray background
                titleBar.ForegroundColor = Color.FromArgb(255, 0, 0, 0); // Black text
                
                titleBar.ButtonBackgroundColor = Color.FromArgb(255, 243, 243, 243);
                titleBar.ButtonForegroundColor = Color.FromArgb(255, 0, 0, 0);
                
                titleBar.ButtonHoverBackgroundColor = Color.FromArgb(255, 229, 229, 229); // Slightly darker on hover
                titleBar.ButtonHoverForegroundColor = Color.FromArgb(255, 0, 0, 0);
                
                titleBar.ButtonPressedBackgroundColor = Color.FromArgb(255, 210, 210, 210); // Darker when pressed
                titleBar.ButtonPressedForegroundColor = Color.FromArgb(255, 0, 0, 0);
                
                titleBar.InactiveBackgroundColor = Color.FromArgb(255, 250, 250, 250); // Slightly lighter when inactive
                titleBar.InactiveForegroundColor = Color.FromArgb(255, 100, 100, 100); // Gray text when inactive
            }
            
            // Extend content into title bar for more immersive look
            titleBar.ExtendsContentIntoTitleBar = true;
        }
    }
}
