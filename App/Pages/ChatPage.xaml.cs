using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ChatApp.Models;
using ChatApp.Services;
using CommunityToolkit.WinUI.UI.Controls;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace ChatApp.Pages
{
    public sealed partial class ChatPage : Page
    {
        private readonly PythonBridge _pythonBridge;
        private readonly List<Message> _messages;
        private DispatcherQueue? _dispatcherQueue;
        private bool _isStreaming = false;

        public ChatPage()
        {
            this.InitializeComponent();
            _pythonBridge = new PythonBridge();
            _messages = new List<Message>();
            _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
            
            Loaded += ChatPage_Loaded;
        }

        private async void ChatPage_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadingIndicator.Visibility = Visibility.Visible;
                LoadingIndicator.IsActive = true;
                SendButton.IsEnabled = false;

                bool initialized = await _pythonBridge.InitializeAsync();
                
                if (!initialized)
                {
                    ShowError("Failed to initialize Python backend. Please check your API key in the .env file.");
                }
                else
                {
                    SendButton.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                ShowError($"Initialization error: {ex.Message}");
            }
            finally
            {
                LoadingIndicator.Visibility = Visibility.Collapsed;
                LoadingIndicator.IsActive = false;
            }
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            await SendMessageAsync();
        }

        private async void MessageInput_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter)
            {
                if (Windows.System.VirtualKeyModifiers.Shift != (Windows.System.VirtualKeyModifiers.Shift & e.KeyModifiers))
                {
                    e.Handled = true;
                    await SendMessageAsync();
                }
            }
        }

        private async Task SendMessageAsync()
        {
            string messageText = MessageInput.Text?.Trim() ?? "";
            
            if (string.IsNullOrEmpty(messageText) || _isStreaming)
                return;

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
            LoadingIndicator.Visibility = Visibility.Visible;
            LoadingIndicator.IsActive = true;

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
                LoadingIndicator.Visibility = Visibility.Collapsed;
                LoadingIndicator.IsActive = false;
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
            ScrollToBottom();
            return container;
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

            if (message.Role == MessageRole.User)
            {
                border.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 120, 212)); // Blue
            }
            else
            {
                border.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 59, 59, 59)); // Dark gray
            }

            var stackPanel = new StackPanel();
            stackPanel.Name = $"Message_{_messages.IndexOf(message)}";

            // Thinking section (if any)
            if (!string.IsNullOrEmpty(message.Thinking))
            {
                var thinkingBorder = new Border
                {
                    Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 74, 85, 104)),
                    Padding = new Thickness(8),
                    CornerRadius = new CornerRadius(4),
                    Margin = new Thickness(0, 0, 0, 8)
                };

                var thinkingText = new TextBlock
                {
                    Text = "💭 Thinking: " + message.Thinking,
                    Foreground = new SolidColorBrush(Windows.UI.Colors.White),
                    TextWrapping = TextWrapping.Wrap,
                    FontStyle = Windows.UI.Text.FontStyle.Italic
                };

                thinkingBorder.Child = thinkingText;
                stackPanel.Children.Add(thinkingBorder);
            }

            // Content section - use MarkdownTextBlock for AI messages
            if (message.Role == MessageRole.Assistant)
            {
                var markdownText = new MarkdownTextBlock
                {
                    Text = message.Content,
                    Foreground = new SolidColorBrush(Windows.UI.Colors.White),
                    TextWrapping = TextWrapping.Wrap,
                    IsTextSelectionEnabled = true
                };
                stackPanel.Children.Add(markdownText);
            }
            else
            {
                var contentText = new TextBlock
                {
                    Text = message.Content,
                    Foreground = new SolidColorBrush(Windows.UI.Colors.White),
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
                if (stackPanel.Children.Count > 0 && stackPanel.Children[0] is Border thinkingBorder)
                {
                    if (thinkingBorder.Child is TextBlock thinkingText)
                    {
                        thinkingText.Text = "💭 Thinking: " + message.Thinking;
                        thinkingBorder.Visibility = string.IsNullOrEmpty(message.Thinking) 
                            ? Visibility.Collapsed 
                            : Visibility.Visible;
                    }
                }
                else if (!string.IsNullOrEmpty(message.Thinking))
                {
                    // Add thinking section if it doesn't exist
                    var thinkingBorder = new Border
                    {
                        Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 74, 85, 104)),
                        Padding = new Thickness(8),
                        CornerRadius = new CornerRadius(4),
                        Margin = new Thickness(0, 0, 0, 8)
                    };

                    var thinkingText = new TextBlock
                    {
                        Text = "💭 Thinking: " + message.Thinking,
                        Foreground = new SolidColorBrush(Windows.UI.Colors.White),
                        TextWrapping = TextWrapping.Wrap,
                        FontStyle = Windows.UI.Text.FontStyle.Italic
                    };

                    thinkingBorder.Child = thinkingText;
                    stackPanel.Children.Insert(0, thinkingBorder);
                }

                // Update content
                if (stackPanel.Children.Count > 0)
                {
                    var lastChild = stackPanel.Children.Last();
                    if (lastChild is MarkdownTextBlock markdownText)
                    {
                        markdownText.Text = message.Content;
                    }
                    else if (lastChild is TextBlock contentText)
                    {
                        contentText.Text = message.Content;
                    }
                }
            }
        }

        private void ScrollToBottom()
        {
            MessagesScrollViewer.UpdateLayout();
            MessagesScrollViewer.ChangeView(null, MessagesScrollViewer.ScrollableHeight, null);
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBorder.Visibility = Visibility.Visible;
        }

        private void ErrorCloseButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorBorder.Visibility = Visibility.Collapsed;
        }
    }
}
