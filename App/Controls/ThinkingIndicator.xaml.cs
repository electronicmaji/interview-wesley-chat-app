using Microsoft.UI.Xaml.Controls;

namespace ChatApp.Controls
{
    public sealed partial class ThinkingIndicator : UserControl
    {
        public ThinkingIndicator()
        {
            this.InitializeComponent();
        }

        public string ThinkingText
        {
            get => ThinkingTextBlock.Text;
            set => ThinkingTextBlock.Text = value;
        }

        public void AppendText(string text)
        {
            ThinkingTextBlock.Text += text;
        }

        public void Clear()
        {
            ThinkingTextBlock.Text = "";
        }
    }
}
