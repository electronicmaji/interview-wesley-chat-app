namespace ChatApp.Models
{
    public enum MessageRole
    {
        User,
        Assistant
    }

    public class Message
    {
        public MessageRole Role { get; set; }
        public string Content { get; set; } = string.Empty;
        public string Thinking { get; set; } = string.Empty;
        public bool IsStreaming { get; set; }
    }
}
