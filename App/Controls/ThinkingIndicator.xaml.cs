using Microsoft.UI.Xaml.Controls;

namespace ChatApp.Controls
{
    public sealed partial class ThinkingIndicator : UserControl
    {
        public ThinkingIndicator()
        {
            this.InitializeComponent();
        }

        public string Text
        {
            get => ThinkingText.Text;
            set => ThinkingText.Text = value;
        }

        public void AppendText(string text)
        {
            ThinkingText.Text += text;
        }

        public void Clear()
        {
            ThinkingText.Text = "";
        }
    }
}
