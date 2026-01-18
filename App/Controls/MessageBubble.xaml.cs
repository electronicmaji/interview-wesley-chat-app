using ChatApp.Models;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace ChatApp.Controls
{
    public sealed partial class MessageBubble : UserControl
    {
        public static readonly DependencyProperty MessageProperty =
            DependencyProperty.Register(nameof(Message), typeof(Message), typeof(MessageBubble),
                new PropertyMetadata(null, OnMessageChanged));

        public static new readonly DependencyProperty HorizontalAlignmentProperty =
            DependencyProperty.Register(nameof(HorizontalAlignment), typeof(HorizontalAlignment), typeof(MessageBubble),
                new PropertyMetadata(HorizontalAlignment.Left));

        public static readonly DependencyProperty BackgroundColorProperty =
            DependencyProperty.Register(nameof(BackgroundColor), typeof(Color), typeof(MessageBubble),
                new PropertyMetadata(Colors.Gray));

        public Message Message
        {
            get => (Message)GetValue(MessageProperty);
            set => SetValue(MessageProperty, value);
        }

        public new HorizontalAlignment HorizontalAlignment
        {
            get => (HorizontalAlignment)GetValue(HorizontalAlignmentProperty);
            set => SetValue(HorizontalAlignmentProperty, value);
        }

        public Color BackgroundColor
        {
            get => (Color)GetValue(BackgroundColorProperty);
            set
            {
                SetValue(BackgroundColorProperty, value);
                if (BackgroundBrush != null)
                {
                    BackgroundBrush.Color = value;
                }
            }
        }

        public MessageBubble()
        {
            this.InitializeComponent();
            // Set default background color
            if (BackgroundBrush != null)
            {
                BackgroundBrush.Color = BackgroundColor;
            }
        }

        private static void OnMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MessageBubble bubble && e.NewValue is Message message)
            {
                bubble.UpdateMessage(message);
            }
        }

        public void UpdateMessage(Message message)
        {
            if (message == null) return;

            // Update thinking section
            if (!string.IsNullOrEmpty(message.Thinking))
            {
                ThinkingText.Text = message.Thinking;
                ThinkingSection.Visibility = Visibility.Visible;
            }
            else
            {
                ThinkingSection.Visibility = Visibility.Collapsed;
            }

            // Update content will be handled by the parent (ChatPage) which sets the ContentPresenter content
        }

        public void SetContent(UIElement content)
        {
            ContentPresenter.Content = content;
        }
    }
}
