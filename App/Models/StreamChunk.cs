namespace ChatApp.Models
{
    public class StreamChunk
    {
        public string Type { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string BlockType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
