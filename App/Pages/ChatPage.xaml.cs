#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ChatApp.Models;
using ChatApp.Services;
using CommunityToolkit.WinUI.UI.Controls;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Text;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Text;

namespace ChatApp.Pages
{
    public sealed partial class ChatPage : Page
    {
        private readonly PythonBridge _pythonBridge;
        private readonly List<Message> _messages;
        private DispatcherQueue? _dispatcherQueue;
        private bool _isStreaming = false;
        private DispatcherQueueTimer? _typingIndicatorTimer;
        private TextBlock? _typingIndicatorTextBlock;

        public ChatPage()
        {
            this.InitializeComponent();
            _pythonBridge = new PythonBridge();
            _messages = new List<Message>();
            _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
            
            Loaded += ChatPage_Loaded;
            Unloaded += ChatPage_Unloaded;
        }

        private void ChatPage_Unloaded(object sender, RoutedEventArgs e)
        {
            // Dispose PythonBridge when page is unloaded (window closing)
            // This ensures the background Python process is killed
            Cleanup();
        }

        /// <summary>
        /// Clean up resources (dispose PythonBridge).
        /// Called when page unloads or window closes.
        /// </summary>
        public void Cleanup()
        {
            StopTypingIndicatorAnimation();
            _typingIndicatorTextBlock = null; // Clear reference on cleanup
            _pythonBridge?.Dispose();
        }
        
        private void StartTypingIndicatorAnimation()
        {
            // Store reference before stopping (which clears it)
            var textBlock = _typingIndicatorTextBlock;
            
            // Stop any existing timer (this will clear _typingIndicatorTextBlock)
            StopTypingIndicatorAnimation();
            
            // Restore the reference if we have one
            if (textBlock == null)
            {
                System.Diagnostics.Debug.WriteLine("[TypingIndicator] TextBlock is null, cannot start animation");
                return;
            }
            
            _typingIndicatorTextBlock = textBlock; // Restore reference after Stop
            
            var dispatcher = _dispatcherQueue ?? DispatcherQueue.GetForCurrentThread();
            if (dispatcher == null)
            {
                System.Diagnostics.Debug.WriteLine("[TypingIndicator] DispatcherQueue is null, cannot start animation");
                return;
            }
            
            System.Diagnostics.Debug.WriteLine("[TypingIndicator] Starting animation timer");
            
            // Start with 1 dot (initial state is already ".")
            int dotCount = 1;
            _typingIndicatorTimer = dispatcher.CreateTimer();
            _typingIndicatorTimer.Interval = TimeSpan.FromMilliseconds(500); // Change every 500ms
            _typingIndicatorTimer.IsRepeating = true;
            
            _typingIndicatorTimer.Tick += (s, e) =>
            {
                if (_typingIndicatorTextBlock != null)
                {
                    dotCount = (dotCount % 3) + 1; // Cycle 1, 2, 3
                    _typingIndicatorTextBlock.Text = new string('.', dotCount);
                    System.Diagnostics.Debug.WriteLine($"[TypingIndicator] Timer tick: {_typingIndicatorTextBlock.Text}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[TypingIndicator] TextBlock became null, stopping");
                    StopTypingIndicatorAnimation();
                }
            };
            
            _typingIndicatorTimer.Start();
            System.Diagnostics.Debug.WriteLine("[TypingIndicator] Timer started successfully");
        }
        
        private void StopTypingIndicatorAnimation()
        {
            if (_typingIndicatorTimer != null)
            {
                _typingIndicatorTimer.Stop();
                _typingIndicatorTimer = null;
            }
            // Don't clear _typingIndicatorTextBlock here - let the caller manage it
            // _typingIndicatorTextBlock = null;
        }
        
        private async void AnimateTextUpdate(FrameworkElement element)
        {
            // For TextBlock, try word-by-word animation; for MarkdownTextBlock, use fade-in
            if (element is TextBlock textBlock && !string.IsNullOrEmpty(textBlock.Text))
            {
                await AnimateTextWordByWord(textBlock);
            }
            else
            {
                // For MarkdownTextBlock or other elements, use fade-in
                await AnimateFadeIn(element);
            }
        }
        
        private async Task AnimateFadeIn(FrameworkElement element)
        {
            System.Diagnostics.Debug.WriteLine($"[FadeIn] Animating element: {element.GetType().Name}, Current Opacity: {element.Opacity}");
            
            // Ensure element is in visual tree and update layout first
            element.UpdateLayout();
            
            // Set opacity immediately before animation
            element.Opacity = 0.5;
            
            // Small delay to ensure layout is complete
            await Task.Delay(10);
            
            // Verify opacity is still 0.5 (not reset)
            if (element.Opacity != 0.5)
            {
                System.Diagnostics.Debug.WriteLine($"[FadeIn] Warning: Opacity changed from 0.5 to {element.Opacity}, resetting...");
                element.Opacity = 0.5;
            }
            
            // Create a longer, smoother fade-in animation for text updates
            var fadeAnimation = new DoubleAnimation
            {
                From = 0.5,
                To = 1.0,
                Duration = TimeSpan.FromMilliseconds(800), // Longer animation for smoother effect
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.HoldEnd // Keep final value after animation
            };
            
            Storyboard.SetTarget(fadeAnimation, element);
            Storyboard.SetTargetProperty(fadeAnimation, "Opacity");
            
            var storyboard = new Storyboard();
            storyboard.Children.Add(fadeAnimation);
            
            storyboard.Begin();
            System.Diagnostics.Debug.WriteLine($"[FadeIn] Animation started: 0.5 -> 1.0");
        }
        
        private async Task AnimateTextWordByWord(TextBlock textBlock)
        {
            var fullText = textBlock.Text;
            if (string.IsNullOrEmpty(fullText))
                return;
            
            // Split text into words while preserving spaces
            var words = System.Text.RegularExpressions.Regex.Split(fullText, @"(\s+)");
            
            // Store the original text content
            var originalText = fullText;
            
            // Clear and rebuild with Inlines for word-by-word control
            // For word-by-word animation effect, we'll use a progressive opacity increase
            // that feels like words appearing sequentially
            textBlock.Opacity = 0.3;
            
            // Calculate duration based on word count for word-by-word feel
            var wordCount = words.Count(w => !string.IsNullOrWhiteSpace(w));
            var totalDuration = Math.Min(1500, 800 + (wordCount * 50)); // Max 1.5s, or 800ms + 50ms per word
            
            var fadeAnimation = new DoubleAnimation
            {
                From = 0.3,
                To = 1.0,
                Duration = TimeSpan.FromMilliseconds(totalDuration),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.HoldEnd
            };
            
            Storyboard.SetTarget(fadeAnimation, textBlock);
            Storyboard.SetTargetProperty(fadeAnimation, "Opacity");
            
            var storyboard = new Storyboard();
            storyboard.Children.Add(fadeAnimation);
            storyboard.Begin();
            
            System.Diagnostics.Debug.WriteLine($"[WordByWord] Animating {wordCount} words over {totalDuration}ms");
        }

        private async void ChatPage_Loaded(object sender, RoutedEventArgs e)
        {
            // Initialize empty state visibility
            UpdateEmptyStateVisibility();
            
            try
            {
                LoadingIndicator.Visibility = Visibility.Visible;
                SendButton.IsEnabled = false;

                bool initialized = await _pythonBridge.InitializeAsync();
                
                if (!initialized)
                {
                    ShowError("Failed to initialize Python backend. Please check your API key in the .env file.");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Initialization error: {ex.Message}");
            }
            finally
            {
                LoadingIndicator.Visibility = Visibility.Collapsed;
                // Only enable button if initialization succeeded
                SendButton.IsEnabled = _pythonBridge.IsInitialized;
            }
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await SendMessageAsync();
            }
            catch (Exception ex)
            {
                // Handle any unexpected errors
                ShowError($"Error: {ex.Message}");
            }
        }

        private async void EnterKey_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            // This fires when Enter is pressed without modifiers
            args.Handled = true;
            await SendMessageAsync();
        }

        private async void MessageInput_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter)
            {
                // Check if Shift is pressed - if so, allow new line (don't handle the event)
                // The KeyboardAccelerator will handle Enter without Shift
                try
                {
                    var keyboardState = InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Shift);
                    bool isShiftPressed = (keyboardState & Windows.UI.Core.CoreVirtualKeyStates.Down) == Windows.UI.Core.CoreVirtualKeyStates.Down;
                    
                    if (isShiftPressed)
                    {
                        // Shift+Enter - allow TextBox to handle it for new line
                        // Don't mark as handled, let it bubble up
                        return;
                    }
                    // If Shift is not pressed, the KeyboardAccelerator will handle it
                }
                catch
                {
                    // If we can't check, let KeyboardAccelerator handle it
                }
            }
        }

        private async Task SendMessageAsync()
        {
            string messageText = MessageInput.Text?.Trim() ?? "";
            
            if (string.IsNullOrEmpty(messageText) || _isStreaming)
                return;

            // Check if bridge is initialized before attempting to send
            if (!_pythonBridge.IsInitialized)
            {
                ShowError("Python backend is not initialized. Please restart the application.");
                return;
            }

            // Clear input
            MessageInput.Text = "";
            MessageInput.IsEnabled = false;
            SendButton.IsEnabled = false;

            // Add user message to UI
            var userMessage = new Message
            {
                Role = MessageRole.User,
                Content = messageText,
                IsStreaming = false
            };
            _messages.Add(userMessage);
            AddMessageToUI(userMessage);

            // Create AI message placeholder
            var aiMessage = new Message
            {
                Role = MessageRole.Assistant,
                Content = "",
                Thinking = "",
                IsStreaming = true
            };
            _messages.Add(aiMessage);
            var aiMessageContainer = AddMessageToUI(aiMessage);

            _isStreaming = true;
            // Don't show loading indicator during streaming - the message bubble itself indicates progress

            try
            {
                // Start streaming
                await _pythonBridge.StartStreamingChatAsync(messageText);

                // Poll for chunks
                await PollStreamingChunksAsync(aiMessage, aiMessageContainer);
            }
            catch (Exception ex)
            {
                ShowError($"Error sending message: {ex.Message}");
                _messages.Remove(aiMessage);
                MessagesPanel.Children.Remove(aiMessageContainer);
            }
            finally
            {
                _isStreaming = false;
                MessageInput.IsEnabled = true;
                SendButton.IsEnabled = true;
                aiMessage.IsStreaming = false;
            }
        }

        private async Task PollStreamingChunksAsync(Message message, FrameworkElement container)
        {
            var dispatcher = _dispatcherQueue ?? DispatcherQueue.GetForCurrentThread();
            
            await Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        var chunks = await _pythonBridge.PollStreamingChunksAsync();
                        bool complete = await _pythonBridge.IsStreamingCompleteAsync();

                        if (chunks.Count > 0)
                        {
                            dispatcher.TryEnqueue(() =>
                            {
                                foreach (var chunk in chunks)
                                {
                                    if (chunk.Type == "thinking")
                                    {
                                        message.Thinking += chunk.Text;
                                    }
                                    else if (chunk.Type == "text")
                                    {
                                        message.Content += chunk.Text;
                                    }
                                    else if (chunk.Type == "error")
                                    {
                                        ShowError(chunk.Message);
                                        return;
                                    }
                                }
                                
                                UpdateMessageUI(message, container);
                                ScrollToBottom();
                            });
                        }

                        if (complete)
                        {
                            // Check for any remaining chunks
                            var finalChunks = await _pythonBridge.PollStreamingChunksAsync();
                            if (finalChunks.Count > 0)
                            {
                                dispatcher.TryEnqueue(() =>
                                {
                                    foreach (var chunk in finalChunks)
                                    {
                                        if (chunk.Type == "thinking")
                                        {
                                            message.Thinking += chunk.Text;
                                        }
                                        else if (chunk.Type == "text")
                                        {
                                            message.Content += chunk.Text;
                                        }
                                    }
                                    UpdateMessageUI(message, container);
                                    ScrollToBottom();
                                });
                            }

                            // Check for errors
                            string error = await _pythonBridge.GetStreamingErrorAsync();
                            if (!string.IsNullOrEmpty(error))
                            {
                                dispatcher.TryEnqueue(() =>
                                {
                                    ShowError(error);
                                });
                            }

                            break;
                        }

                        await Task.Delay(100); // Poll interval
                    }
                    catch (Exception ex)
                    {
                        dispatcher.TryEnqueue(() =>
                        {
                            ShowError($"Streaming error: {ex.Message}");
                        });
                        break;
                    }
                }
            });
        }

        private FrameworkElement AddMessageToUI(Message message)
        {
            var container = CreateMessageContainer(message);
            MessagesPanel.Children.Add(container);
            
            // Update empty state visibility
            UpdateEmptyStateVisibility();
            
            // Animate message entry
            AnimateMessageEntry(container);
            
            ScrollToBottom();
            return container;
        }
        
        private void AnimateMessageEntry(FrameworkElement element)
        {
            // Set initial state
            element.Opacity = 0;
            var translateTransform = new TranslateTransform { Y = 10 };
            element.RenderTransform = translateTransform;
            
            // Create animations
            var fadeAnimation = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(200),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            
            var slideAnimation = new DoubleAnimation
            {
                From = 10,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(200),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            
            // Start animations
            Storyboard.SetTarget(fadeAnimation, element);
            Storyboard.SetTargetProperty(fadeAnimation, "Opacity");
            
            Storyboard.SetTarget(slideAnimation, translateTransform);
            Storyboard.SetTargetProperty(slideAnimation, "Y");
            
            var storyboard = new Storyboard();
            storyboard.Children.Add(fadeAnimation);
            storyboard.Children.Add(slideAnimation);
            storyboard.Begin();
        }
        
        private void UpdateEmptyStateVisibility()
        {
            if (EmptyStateBorder != null)
            {
                EmptyStateBorder.Visibility = MessagesPanel.Children.Count == 0 
                    ? Visibility.Visible 
                    : Visibility.Collapsed;
            }
        }

        private FrameworkElement CreateMessageContainer(Message message)
        {
            var border = new Border
            {
                Margin = new Thickness(0, 0, 0, 16),
                Padding = new Thickness(12),
                CornerRadius = new CornerRadius(8),
                HorizontalAlignment = message.Role == MessageRole.User 
                    ? HorizontalAlignment.Right 
                    : HorizontalAlignment.Left,
                MaxWidth = 600
            };
            
            // Add shadow for depth
            try
            {
                var shadow = new ThemeShadow();
                shadow.Receivers.Add(MessagesScrollViewer);
                border.Shadow = shadow;
                border.Translation = new System.Numerics.Vector3(0, 0, 4);
            }
            catch
            {
                // Shadow not supported in all contexts, continue without it
            }

            if (message.Role == MessageRole.User)
            {
                border.Background = new SolidColorBrush(Color.FromArgb(255, 0, 120, 212)); // Blue
            }
            else
            {
                // AI assistant messages - use darker gray for better contrast in both light and dark modes
                border.Background = new SolidColorBrush(Color.FromArgb(255, 45, 45, 45)); // Darker gray for better contrast
            }

            var stackPanel = new StackPanel();
            stackPanel.Name = $"Message_{_messages.IndexOf(message)}";

            // Thinking section (if any)
            if (!string.IsNullOrEmpty(message.Thinking))
            {
                var thinkingBorderInner = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 74, 85, 104)),
                    Padding = new Thickness(8),
                    CornerRadius = new CornerRadius(4),
                    Margin = new Thickness(0, 0, 0, 8)
                };

                var thinkingText = new TextBlock
                {
                    Text = "💭 Thinking: " + message.Thinking,
                    Foreground = new SolidColorBrush(Colors.White),
                    TextWrapping = TextWrapping.Wrap,
                    FontStyle = Windows.UI.Text.FontStyle.Italic
                };

                thinkingBorderInner.Child = thinkingText;
                stackPanel.Children.Add(thinkingBorderInner);
            }

            // Content section - use MarkdownTextBlock for AI messages
            if (message.Role == MessageRole.Assistant)
            {
                // Show typing indicator if content is empty and streaming
                if (string.IsNullOrEmpty(message.Content) && message.IsStreaming)
                {
                    var typingIndicator = new TextBlock
                    {
                        Text = ".",
                        Foreground = new SolidColorBrush(Colors.White),
                        FontSize = 18,
                        Opacity = 0.7,
                        Name = "TypingIndicator"
                    };
                    
                    stackPanel.Children.Add(typingIndicator);
                    _typingIndicatorTextBlock = typingIndicator;
                    
                    // Start typing indicator animation
                    StartTypingIndicatorAnimation();
                }
                else if (!string.IsNullOrEmpty(message.Content))
                {
                    var markdownText = new MarkdownTextBlock
                    {
                        Text = message.Content,
                        Foreground = new SolidColorBrush(Colors.White),
                        TextWrapping = TextWrapping.Wrap,
                        IsTextSelectionEnabled = true
                    };
                    
                    // Apply custom style if available (forces white foreground)
                    try
                    {
                        var style = Application.Current.Resources["MessageMarkdownStyle"] as Style;
                        if (style != null)
                        {
                            markdownText.Style = style;
                        }
                    }
                    catch
                    {
                        // Style not found - continue with explicit Foreground setting
                    }
                    
                    // Re-apply foreground after control is loaded to ensure it overrides any theme defaults
                    markdownText.Loaded += (s, e) =>
                    {
                        if (s is MarkdownTextBlock mtb)
                        {
                            mtb.Foreground = new SolidColorBrush(Colors.White);
                        }
                    };
                    
                    stackPanel.Children.Add(markdownText);
                }
            }
            else
            {
                var contentText = new TextBlock
                {
                    Text = message.Content,
                    Foreground = new SolidColorBrush(Colors.White),
                    TextWrapping = TextWrapping.Wrap
                };
                stackPanel.Children.Add(contentText);
            }

            border.Child = stackPanel;

            return border;
        }

        private void UpdateMessageUI(Message message, FrameworkElement container)
        {
            if (container is Border border && border.Child is StackPanel stackPanel)
            {
                // Update thinking
                if (stackPanel.Children.Count > 0 && stackPanel.Children[0] is Border existingThinkingBorder)
                {
                    if (existingThinkingBorder.Child is TextBlock thinkingText)
                    {
                        // Only update if thinking text actually changed (to avoid unnecessary updates)
                        var newThinkingText = "💭 Thinking: " + message.Thinking;
                        if (thinkingText.Text != newThinkingText)
                        {
                            thinkingText.Text = newThinkingText;
                            existingThinkingBorder.Visibility = string.IsNullOrEmpty(message.Thinking) 
                                ? Visibility.Collapsed 
                                : Visibility.Visible;
                            
                            // Animate thinking text updates when it changes - pass TextBlock for word-by-word
                            if (!string.IsNullOrEmpty(message.Thinking))
                            {
                                AnimateTextUpdate(thinkingText);
                            }
                        }
                    }
                }
                else if (!string.IsNullOrEmpty(message.Thinking))
                {
                    // Add thinking section if it doesn't exist
                    var newThinkingBorder = new Border
                    {
                        Background = new SolidColorBrush(Color.FromArgb(255, 74, 85, 104)),
                        Padding = new Thickness(8),
                        CornerRadius = new CornerRadius(4),
                        Margin = new Thickness(0, 0, 0, 8)
                    };

                    var newThinkingText = new TextBlock
                    {
                        Text = "💭 Thinking: " + message.Thinking,
                        Foreground = new SolidColorBrush(Colors.White),
                        TextWrapping = TextWrapping.Wrap,
                        FontStyle = Windows.UI.Text.FontStyle.Italic
                    };

                    newThinkingBorder.Child = newThinkingText;
                    stackPanel.Children.Insert(0, newThinkingBorder);
                }

                // Update content - replace typing indicator with actual content when it arrives
                if (stackPanel.Children.Count > 0)
                {
                    var lastChild = stackPanel.Children.Last();
                    
                    // If we have content now but last child is typing indicator, replace it
                    if (!string.IsNullOrEmpty(message.Content) && lastChild is TextBlock typingIndicator && typingIndicator.Name == "TypingIndicator")
                    {
                        StopTypingIndicatorAnimation();
                        _typingIndicatorTextBlock = null; // Explicitly clear reference when removing
                        stackPanel.Children.Remove(typingIndicator);
                        
                        // Add MarkdownTextBlock with content
                        var markdownText = new MarkdownTextBlock
                        {
                            Text = message.Content,
                            Foreground = new SolidColorBrush(Colors.White),
                            TextWrapping = TextWrapping.Wrap,
                            IsTextSelectionEnabled = true
                        };
                        
                        try
                        {
                            var style = Application.Current.Resources["MessageMarkdownStyle"] as Style;
                            if (style != null)
                            {
                                markdownText.Style = style;
                            }
                        }
                        catch { }
                        
                        markdownText.Loaded += (s, e) =>
                        {
                            if (s is MarkdownTextBlock mtb)
                            {
                                mtb.Foreground = new SolidColorBrush(Colors.White);
                            }
                        };
                        
                        stackPanel.Children.Add(markdownText);
                        
                        // Animate the new content appearing
                        AnimateTextUpdate(markdownText);
                    }
                    else if (lastChild is MarkdownTextBlock markdownText)
                    {
                        // Check if content actually changed (avoid unnecessary animations)
                        if (markdownText.Text != message.Content)
                        {
                            // Store old content length to detect new additions
                            var oldLength = markdownText.Text?.Length ?? 0;
                            var newLength = message.Content?.Length ?? 0;
                            
                            // Only animate if we're adding new content (streaming), not replacing
                            bool shouldAnimate = newLength > oldLength;
                            
                            markdownText.Text = message.Content;
                            
                            // Ensure foreground remains white for readability on dark background
                            // Re-apply style and foreground to override any theme defaults
                            try
                            {
                                var style = Application.Current.Resources["MessageMarkdownStyle"] as Style;
                                if (style != null)
                                {
                                    markdownText.Style = style;
                                }
                            }
                            catch
                            {
                                // Style not found - continue with explicit Foreground setting
                            }
                            markdownText.Foreground = new SolidColorBrush(Colors.White);
                            
                            // Animate only when streaming new content
                            if (shouldAnimate && newLength > 0)
                            {
                                // Wrap in a container to animate instead of the MarkdownTextBlock directly
                                // This avoids MarkdownTextBlock resetting properties during re-render
                                AnimateTextUpdate(markdownText);
                            }
                        }
                    }
                    else if (lastChild is TextBlock contentText && contentText.Name != "TypingIndicator")
                    {
                        contentText.Text = message.Content;
                        // Ensure foreground remains white for readability on dark background
                        contentText.Foreground = new SolidColorBrush(Colors.White);
                        
                        // Animate text update with subtle fade-in
                        AnimateTextUpdate(contentText);
                    }
                }
            }
        }

        private async void ScrollToBottom()
        {
            MessagesScrollViewer.UpdateLayout();
            await Task.Delay(50); // Small delay for layout to complete
            MessagesScrollViewer.ChangeView(null, MessagesScrollViewer.ScrollableHeight, null, false); // false = enable animation
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBorder.Visibility = Visibility.Visible;
            ErrorBorder.Opacity = 1;
            
            // Auto-dismiss after 5 seconds
            _ = Task.Delay(5000).ContinueWith(_ =>
            {
                _dispatcherQueue?.TryEnqueue(() =>
                {
                    if (ErrorBorder != null)
                    {
                        ErrorBorder.Visibility = Visibility.Collapsed;
                    }
                });
            });
        }

        private void ErrorCloseButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorBorder.Visibility = Visibility.Collapsed;
            ErrorBorder.Opacity = 0;
        }
    }
}
