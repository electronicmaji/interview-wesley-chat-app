#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ChatApp.Models;
using ChatApp.Services;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Text;
using Windows.UI;
using Windows.UI.Core;
using CommunityToolkit.WinUI.UI.Controls;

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
        // Animation state tracking - cleaned up when containers are removed
        // Supports both TextBlock (for thinking) and RichTextBlock (for markdown content)
        private readonly Dictionary<FrameworkElement, (int wordCount, string lastText)> _animatedWordStates = new Dictionary<FrameworkElement, (int, string)>();
        private readonly Dictionary<FrameworkElement, Task> _animationTasks = new Dictionary<FrameworkElement, Task>();
        // Shared white brush for all MarkdownTextBlock foreground fixes
        private static readonly SolidColorBrush WhiteBrush = new SolidColorBrush(Colors.White);
        // Periodic timers to re-apply white foreground to MarkdownTextBlocks (catches recreated elements)
        private readonly Dictionary<MarkdownTextBlock, DispatcherQueueTimer> _markdownTimers = new Dictionary<MarkdownTextBlock, DispatcherQueueTimer>();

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
            
            // Stop all periodic timers for MarkdownTextBlocks
            foreach (var timer in _markdownTimers.Values)
            {
                timer.Stop();
            }
            _markdownTimers.Clear();
            
            // Clean up animation state dictionaries to prevent memory leaks
            _animatedWordStates.Clear();
            _animationTasks.Clear();
            
            _pythonBridge?.Dispose();
        }
        
        /// <summary>
        /// Recursively applies white foreground to all TextBlocks, RichTextBlocks, and their internal Run elements.
        /// CRITICAL: Clears ThemeResource bindings before setting local values to ensure they stick.
        /// This is needed because MarkdownTextBlock creates internal RichTextBlocks with Run elements that don't inherit foreground.
        /// </summary>
        private void ApplyWhiteForegroundToChildren(DependencyObject parent)
        {
            try
            {
                int childCount = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent);
                
                for (int i = 0; i < childCount; i++)
                {
                    var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i);
                    
                    if (child is TextBlock textBlock)
                    {
                        // Clear any ThemeResource bindings first, then set local value
                        textBlock.ClearValue(TextBlock.ForegroundProperty);
                        textBlock.Foreground = WhiteBrush;
                        System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Found TextBlock child, cleared binding and set Foreground to White");
                    }
                    else if (child is RichTextBlock richTextBlock)
                    {
                        // Note: RichTextBlock doesn't have a Background property in WinUI 3
                        // The background issue is on MarkdownTextBlock itself, not its internal RichTextBlock
                        
                        // Clear binding and set foreground on RichTextBlock
                        richTextBlock.ClearValue(RichTextBlock.ForegroundProperty);
                        richTextBlock.Foreground = WhiteBrush;
                        System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Found RichTextBlock child, cleared binding and set Foreground to White");
                        
                        // CRITICAL: Also set foreground on all Run elements inside RichTextBlock.Blocks
                        // These are the actual text elements that display, and they don't inherit from RichTextBlock.Foreground
                        foreach (var block in richTextBlock.Blocks)
                        {
                            if (block is Paragraph paragraph)
                            {
                                foreach (var inline in paragraph.Inlines)
                                {
                                    if (inline is Run run)
                                    {
                                        // CRITICAL: Clear ThemeResource binding first, then set local value
                                        run.ClearValue(Run.ForegroundProperty);
                                        run.Foreground = WhiteBrush;
                                        System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Found Run in Paragraph, cleared binding and set Foreground to White. Text: {run.Text?.Substring(0, Math.Min(20, run.Text?.Length ?? 0))}...");
                                    }
                                    else if (inline is Span span)
                                    {
                                        // Handle nested Spans
                                        foreach (var spanInline in span.Inlines)
                                        {
                                            if (spanInline is Run spanRun)
                                            {
                                                spanRun.ClearValue(Run.ForegroundProperty);
                                                spanRun.Foreground = WhiteBrush;
                                                System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Found Run in Span, cleared binding and set Foreground to White");
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    
                    // Recursively check children
                    ApplyWhiteForegroundToChildren(child);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Error applying white foreground to children: {ex.Message}");
            }
        }

        private void CleanupAnimationStateForContainer(FrameworkElement container)
        {
            // Clean up animation state for TextBlocks and RichTextBlocks in this container
            if (container is Border border && border.Child is StackPanel stackPanel)
            {
                foreach (var child in stackPanel.Children)
                {
                    FrameworkElement? elementToClean = null;
                    
                    if (child is Border childBorder && childBorder.Child is TextBlock tb1)
                    {
                        elementToClean = tb1;
                    }
                    else if (child is TextBlock tb2)
                    {
                        elementToClean = tb2;
                    }
                    else if (child is RichTextBlock rtb)
                    {
                        elementToClean = rtb;
                    }
                    
                    if (elementToClean != null)
                    {
                        _animatedWordStates.Remove(elementToClean);
                        _animationTasks.Remove(elementToClean);
                    }
                }
            }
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
        
        private async Task AnimateTextUpdate(FrameworkElement element, string? targetText = null)
        {
            // For TextBlock (thinking), use word-by-word animation
            // For MarkdownTextBlock (markdown content), just update text directly
            if (element is TextBlock textBlock)
            {
                var textToAnimate = targetText ?? textBlock.Text;
                if (!string.IsNullOrEmpty(textToAnimate))
                {
                    // Track animation task so we can wait for it
                    var animationTask = AnimateTextWordByWord(textBlock, textToAnimate);
                    _animationTasks[textBlock] = animationTask;
                    await animationTask;
                }
            }
            else if (element is MarkdownTextBlock markdownBlock)
            {
                // MarkdownTextBlock handles rendering automatically - just update text
                if (!string.IsNullOrEmpty(targetText))
                {
                    markdownBlock.Text = targetText;
                }
                // Use fade-in animation for markdown content
                await AnimateFadeIn(element);
            }
            else
            {
                // For other elements, use fade-in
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
        
        private async Task AnimateTextWordByWord(TextBlock textBlock, string? targetText = null)
        {
            // Use targetText if provided (to avoid reading from TextBlock that may be cleared)
            // Otherwise read from TextBlock
            var fullText = targetText ?? textBlock.Text;
            if (string.IsNullOrEmpty(fullText))
                return;
            
            // Split text into words while preserving spaces
            var allWords = System.Text.RegularExpressions.Regex.Split(fullText, @"(\s+)")
                .Where(w => !string.IsNullOrEmpty(w))
                .ToArray();
            
            // Check if this is a continuation of previous text or a new text
            int startIndex = 0;
            bool isNewText = false;
            
            if (_animatedWordStates.TryGetValue(textBlock, out var previousState))
            {
                var (previousWordCount, previousLastText) = previousState;
                
                // Check if this is a continuation (text was appended) or completely new
                if (fullText.StartsWith(previousLastText))
                {
                    // Text was appended - continue from where we left off
                    startIndex = previousWordCount;
                }
                else
                {
                    // Text completely changed - start fresh
                    isNewText = true;
                    startIndex = 0;
                }
            }
            else
            {
                // First time animating this TextBlock
                isNewText = true;
            }
            
            // Only animate new words (streaming support)
            if (startIndex >= allWords.Length)
            {
                return; // Already fully animated
            }
            
            // If this is a new text (or text changed completely), clear for typewriter effect
            if (isNewText || startIndex == 0)
            {
                textBlock.Text = "";
                textBlock.Opacity = 1.0; // Ensure fully visible
            }
            
            // Build text progressively from startIndex using StringBuilder for efficiency
            var textBuilder = new System.Text.StringBuilder();
            for (int j = 0; j < startIndex; j++)
            {
                textBuilder.Append(allWords[j]);
            }
            
            // Add words one by one with delay (typewriter effect)
            for (int i = startIndex; i < allWords.Length; i++)
            {
                // Add current word using StringBuilder
                textBuilder.Append(allWords[i]);
                var currentText = textBuilder.ToString();
                textBlock.Text = currentText;
                
                // Update tracked state
                _animatedWordStates[textBlock] = (i + 1, currentText);
                
                // Delay between words (typewriter effect speed)
                // Adjust delay based on context: thinking is faster, content is slower
                int delayMs = 30; // Faster for thinking (30ms per word)
                await Task.Delay(delayMs);
            }
            
            System.Diagnostics.Debug.WriteLine($"[WordByWord] Animated {allWords.Length - startIndex} new words (total: {allWords.Length}, started from {startIndex})");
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
                    var keyboardState = Windows.UI.Core.CoreWindow.GetForCurrentThread().GetKeyState(Windows.System.VirtualKey.Shift);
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
                CleanupAnimationStateForContainer(aiMessageContainer);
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
                // AI assistant messages - match window background exactly to avoid visible outline
                // ApplicationPageBackgroundThemeBrush in dark mode is #1E1E1E (30, 30, 30)
                border.Background = new SolidColorBrush(Color.FromArgb(255, 30, 30, 30)); // #1E1E1E - matches window background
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
                    // Use MarkdownTextBlock for AI content
                    // Default style will apply white foreground automatically, but set explicitly as backup
                    var contentMarkdown = new MarkdownTextBlock
                    {
                        Name = "ContentMarkdownTextBlock",
                        Text = message.Content,
                        TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap,
                        Foreground = WhiteBrush, // Explicit - prevents theme override
                        Background = new SolidColorBrush(Colors.Transparent), // Explicit - prevents theme-aware background
                        IsTextSelectionEnabled = true
                    };
                    
                    // Force white foreground after control loads (backup in case style doesn't apply)
                    contentMarkdown.Loaded += (s, e) =>
                    {
                        if (s is MarkdownTextBlock block)
                        {
                            // CRITICAL: Clear ThemeResource binding first, then set local value
                            block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                            block.Foreground = WhiteBrush;
                            System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Loaded - Cleared binding and set Foreground to White");
                            ApplyWhiteForegroundToChildren(block);
                        }
                    };
                    
                    // CRITICAL: Hook into TextChanged to re-apply white foreground and transparent background when content updates
                    // MarkdownTextBlock recreates Run elements when Text changes, and they get ThemeResource bindings
                    contentMarkdown.RegisterPropertyChangedCallback(MarkdownTextBlock.TextProperty, (s, dp) =>
                    {
                        if (s is MarkdownTextBlock block)
                        {
                            // Use DispatcherQueue to defer until after MarkdownTextBlock finishes rendering
                            _dispatcherQueue?.TryEnqueue(DispatcherQueuePriority.Normal, () =>
                            {
                                // Clear bindings first, then set values
                                block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                block.Foreground = WhiteBrush;
                                block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                block.Background = new SolidColorBrush(Colors.Transparent);
                                ApplyWhiteForegroundToChildren(block);
                                System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Text changed - Cleared bindings and re-applied white foreground, transparent background");
                            });
                        }
                    });
                    
                    // Also handle LayoutUpdated to catch theme changes
                    contentMarkdown.LayoutUpdated += (s, e) =>
                    {
                        if (s is MarkdownTextBlock block)
                        {
                            block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                            block.Foreground = WhiteBrush;
                            block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                            block.Background = new SolidColorBrush(Colors.Transparent);
                            ApplyWhiteForegroundToChildren(block);
                        }
                    };
                    
                    // Set up periodic timer to re-apply white foreground and transparent background (catches elements recreated during streaming)
                    var timer = _dispatcherQueue?.CreateTimer();
                    if (timer != null)
                    {
                        timer.Interval = TimeSpan.FromMilliseconds(100); // Check every 100ms
                        timer.IsRepeating = true;
                        timer.Tick += (s, e) =>
                        {
                            if (contentMarkdown != null)
                            {
                                contentMarkdown.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                contentMarkdown.Foreground = WhiteBrush;
                                contentMarkdown.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                contentMarkdown.Background = new SolidColorBrush(Colors.Transparent);
                                ApplyWhiteForegroundToChildren(contentMarkdown);
                            }
                        };
                        timer.Start();
                        _markdownTimers[contentMarkdown] = timer;
                    }
                    
                    stackPanel.Children.Add(contentMarkdown);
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

        private async void UpdateMessageUI(Message message, FrameworkElement container)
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
                            existingThinkingBorder.Visibility = string.IsNullOrEmpty(message.Thinking) 
                                ? Visibility.Collapsed 
                                : Visibility.Visible;
                            
                            // Check if this is a new text or continuation
                            bool isNewThinking = string.IsNullOrEmpty(thinkingText.Text) || 
                                                !newThinkingText.StartsWith(thinkingText.Text);
                            
                            // For new text, clear immediately to prevent flash
                            // Then pass target text to animation so it knows what to animate
                            if (isNewThinking)
                            {
                                thinkingText.Text = ""; // Clear immediately to prevent flash
                            }
                            else
                            {
                                thinkingText.Text = newThinkingText; // Set for continuation
                            }
                            
                            // Animate thinking text updates when it changes - pass TextBlock for word-by-word
                            // Pass target text explicitly so animation can use it even if TextBlock is cleared
                            // Wait for thinking animation to complete before showing content
                            if (!string.IsNullOrEmpty(message.Thinking))
                            {
                                await AnimateTextUpdate(thinkingText, newThinkingText);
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

                    // Create TextBlock - start empty to prevent flash before animation
                    var newThinkingText = new TextBlock
                    {
                        Text = "", // Start empty - animation will populate it
                        Foreground = new SolidColorBrush(Colors.White),
                        TextWrapping = TextWrapping.Wrap,
                        FontStyle = Windows.UI.Text.FontStyle.Italic
                    };

                    newThinkingBorder.Child = newThinkingText;
                    stackPanel.Children.Insert(0, newThinkingBorder);
                    
                    // Set target text and animate - pass target text to animation
                    var targetThinkingText = "💭 Thinking: " + message.Thinking;
                    _ = AnimateTextUpdate(newThinkingText, targetThinkingText); // Fire and forget for new elements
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
                        
                        // Wait for thinking animation to complete before showing content
                        // Check if thinking is animating
                        TextBlock? thinkingText = null;
                        if (stackPanel.Children.Count > 0 && stackPanel.Children[0] is Border thinkingBorder && thinkingBorder.Child is TextBlock tb)
                        {
                            thinkingText = tb;
                            if (_animationTasks.TryGetValue(thinkingText, out var thinkingTask))
                            {
                                await thinkingTask; // Wait for thinking to complete
                            }
                        }
                        
                        // Add MarkdownTextBlock with markdown content
                        // Default style will apply white foreground automatically, but set explicitly as backup
                        var contentMarkdown = new MarkdownTextBlock
                        {
                            Name = "ContentMarkdownTextBlock",
                            Text = message.Content,
                            TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap,
                            Foreground = WhiteBrush, // Explicit - prevents theme override
                            Background = new SolidColorBrush(Colors.Transparent), // Explicit - prevents theme-aware background
                            IsTextSelectionEnabled = true
                        };
                        
                        // Force white foreground and transparent background after control loads (backup in case style doesn't apply)
                        contentMarkdown.Loaded += (s, e) =>
                        {
                            if (s is MarkdownTextBlock block)
                            {
                                block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                block.Foreground = WhiteBrush;
                                block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                block.Background = new SolidColorBrush(Colors.Transparent);
                                System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Loaded - Cleared bindings and set Foreground to White, Background to Transparent");
                                ApplyWhiteForegroundToChildren(block);
                            }
                        };
                        
                        // CRITICAL: Hook into TextChanged to re-apply white foreground and transparent background when content updates
                        contentMarkdown.RegisterPropertyChangedCallback(MarkdownTextBlock.TextProperty, (s, dp) =>
                        {
                            if (s is MarkdownTextBlock block)
                            {
                                _dispatcherQueue?.TryEnqueue(DispatcherQueuePriority.Normal, () =>
                                {
                                    block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                    block.Foreground = WhiteBrush;
                                    block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                    block.Background = new SolidColorBrush(Colors.Transparent);
                                    ApplyWhiteForegroundToChildren(block);
                                    System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Text changed - Cleared bindings and re-applied white foreground, transparent background");
                                });
                            }
                        });
                        
                        contentMarkdown.LayoutUpdated += (s, e) =>
                        {
                            if (s is MarkdownTextBlock block)
                            {
                                block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                block.Foreground = WhiteBrush;
                                block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                block.Background = new SolidColorBrush(Colors.Transparent);
                                ApplyWhiteForegroundToChildren(block);
                            }
                        };
                        
                        // Set up periodic timer to re-apply white foreground and transparent background (catches elements recreated during streaming)
                        var timer2 = _dispatcherQueue?.CreateTimer();
                        if (timer2 != null)
                        {
                            timer2.Interval = TimeSpan.FromMilliseconds(100);
                            timer2.IsRepeating = true;
                            timer2.Tick += (s, e) =>
                            {
                                if (contentMarkdown != null)
                                {
                                    contentMarkdown.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                    contentMarkdown.Foreground = WhiteBrush;
                                    contentMarkdown.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                    contentMarkdown.Background = new SolidColorBrush(Colors.Transparent);
                                    ApplyWhiteForegroundToChildren(contentMarkdown);
                                }
                            };
                            timer2.Start();
                            _markdownTimers[contentMarkdown] = timer2;
                        }
                        
                        stackPanel.Children.Add(contentMarkdown);
                    }
                    else if (lastChild is MarkdownTextBlock contentMarkdown && contentMarkdown.Name == "ContentMarkdownTextBlock")
                    {
                        // Wait for thinking animation to complete before updating content
                        TextBlock? thinkingText = null;
                        if (stackPanel.Children.Count > 0 && stackPanel.Children[0] is Border thinkingBorder && thinkingBorder.Child is TextBlock tb)
                        {
                            thinkingText = tb;
                            if (_animationTasks.TryGetValue(thinkingText, out var thinkingTask))
                            {
                                await thinkingTask; // Wait for thinking to complete
                            }
                        }
                        
                        // Only update if content changed
                        if (contentMarkdown.Text != message.Content)
                        {
                            contentMarkdown.Text = message.Content;
                            // Force white foreground after update (fixes light mode issue)
                            contentMarkdown.ClearValue(MarkdownTextBlock.ForegroundProperty);
                            contentMarkdown.Foreground = WhiteBrush;
                            // Defer child element fix until after MarkdownTextBlock finishes rendering
                            _dispatcherQueue?.TryEnqueue(DispatcherQueuePriority.Normal, () =>
                            {
                                ApplyWhiteForegroundToChildren(contentMarkdown);
                            });
                        }
                    }
                    else if (lastChild is TextBlock legacyContentText && legacyContentText.Name != "TypingIndicator")
                    {
                        // Legacy support: if we still have a TextBlock for content, replace it with MarkdownTextBlock
                        var currentText = legacyContentText.Text;
                        if (currentText != message.Content)
                        {
                            stackPanel.Children.Remove(legacyContentText);
                            
                            // Default style will apply white foreground automatically, but set explicitly as backup
                            var newContentMarkdown = new MarkdownTextBlock
                            {
                                Name = "ContentMarkdownTextBlock",
                                Text = message.Content,
                                TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap,
                                Foreground = WhiteBrush, // Explicit - prevents theme override
                                Background = new SolidColorBrush(Colors.Transparent), // Explicit - prevents theme-aware background
                                IsTextSelectionEnabled = true
                            };
                            
                            // Force white foreground and transparent background after control loads (backup in case style doesn't apply)
                            newContentMarkdown.Loaded += (s, e) =>
                            {
                                if (s is MarkdownTextBlock block)
                                {
                                    block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                    block.Foreground = WhiteBrush;
                                    block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                    block.Background = new SolidColorBrush(Colors.Transparent);
                                    System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Loaded - Cleared bindings and set Foreground to White, Background to Transparent");
                                    ApplyWhiteForegroundToChildren(block);
                                }
                            };
                            
                            // CRITICAL: Hook into TextChanged to re-apply white foreground and transparent background when content updates
                            newContentMarkdown.RegisterPropertyChangedCallback(MarkdownTextBlock.TextProperty, (s, dp) =>
                            {
                                if (s is MarkdownTextBlock block)
                                {
                                    _dispatcherQueue?.TryEnqueue(DispatcherQueuePriority.Normal, () =>
                                    {
                                        block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                        block.Foreground = WhiteBrush;
                                        block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                        block.Background = new SolidColorBrush(Colors.Transparent);
                                        ApplyWhiteForegroundToChildren(block);
                                        System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Text changed - Cleared bindings and re-applied white foreground, transparent background");
                                    });
                                }
                            });
                            
                            newContentMarkdown.LayoutUpdated += (s, e) =>
                            {
                                if (s is MarkdownTextBlock block)
                                {
                                    block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                    block.Foreground = WhiteBrush;
                                    block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                    block.Background = new SolidColorBrush(Colors.Transparent);
                                    ApplyWhiteForegroundToChildren(block);
                                }
                            };
                            
                            // Set up periodic timer to re-apply white foreground and transparent background (catches elements recreated during streaming)
                            var timer3 = _dispatcherQueue?.CreateTimer();
                            if (timer3 != null)
                            {
                                timer3.Interval = TimeSpan.FromMilliseconds(100);
                                timer3.IsRepeating = true;
                                timer3.Tick += (s, e) =>
                                {
                                    if (newContentMarkdown != null)
                                    {
                                        newContentMarkdown.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                        newContentMarkdown.Foreground = WhiteBrush;
                                        newContentMarkdown.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                        newContentMarkdown.Background = new SolidColorBrush(Colors.Transparent);
                                        ApplyWhiteForegroundToChildren(newContentMarkdown);
                                    }
                                };
                                timer3.Start();
                                _markdownTimers[newContentMarkdown] = timer3;
                            }
                            
                            stackPanel.Children.Add(newContentMarkdown);
                        }
                    }
                    else if (lastChild is RichTextBlock legacyRichText && legacyRichText.Name == "ContentRichTextBlock")
                    {
                        // Legacy support: replace RichTextBlock with MarkdownTextBlock
                        stackPanel.Children.Remove(legacyRichText);
                        
                        // Default style will apply white foreground automatically, but set explicitly as backup
                        var newContentMarkdown = new MarkdownTextBlock
                        {
                            Name = "ContentMarkdownTextBlock",
                            Text = message.Content,
                            TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap,
                            Foreground = WhiteBrush, // Explicit - prevents theme override
                            Background = new SolidColorBrush(Colors.Transparent), // Explicit - prevents theme-aware background
                            IsTextSelectionEnabled = true
                        };
                        
                        // Force white foreground and transparent background after control loads (backup in case style doesn't apply)
                        newContentMarkdown.Loaded += (s, e) =>
                        {
                            if (s is MarkdownTextBlock block)
                            {
                                block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                block.Foreground = WhiteBrush;
                                block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                block.Background = new SolidColorBrush(Colors.Transparent);
                                System.Diagnostics.Debug.WriteLine($"[MarkdownTextBlock] Loaded - Cleared bindings and set Foreground to White, Background to Transparent");
                                ApplyWhiteForegroundToChildren(block);
                            }
                        };
                        
                        newContentMarkdown.LayoutUpdated += (s, e) =>
                        {
                            if (s is MarkdownTextBlock block)
                            {
                                block.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                block.Foreground = WhiteBrush;
                                block.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                block.Background = new SolidColorBrush(Colors.Transparent);
                                ApplyWhiteForegroundToChildren(block);
                            }
                        };
                        
                        // Set up periodic timer to re-apply white foreground and transparent background (catches elements recreated during streaming)
                        var timer4 = _dispatcherQueue?.CreateTimer();
                        if (timer4 != null)
                        {
                            timer4.Interval = TimeSpan.FromMilliseconds(100);
                            timer4.IsRepeating = true;
                            timer4.Tick += (s, e) =>
                            {
                                if (newContentMarkdown != null)
                                {
                                    newContentMarkdown.ClearValue(MarkdownTextBlock.ForegroundProperty);
                                    newContentMarkdown.Foreground = WhiteBrush;
                                    newContentMarkdown.ClearValue(MarkdownTextBlock.BackgroundProperty);
                                    newContentMarkdown.Background = new SolidColorBrush(Colors.Transparent);
                                    ApplyWhiteForegroundToChildren(newContentMarkdown);
                                }
                            };
                            timer4.Start();
                            _markdownTimers[newContentMarkdown] = timer4;
                        }
                        
                        stackPanel.Children.Add(newContentMarkdown);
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
