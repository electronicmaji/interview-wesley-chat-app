#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.UI;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Text;
using Windows.UI;

namespace ChatApp.Utilities
{
    /// <summary>
    /// Utility class for rendering markdown text to RichTextBlock with formatted text runs.
    /// Supports basic markdown syntax: bold, italic, code blocks, inline code, links, headers.
    /// </summary>
    public static class MarkdownRenderer
    {
        private static readonly Color DefaultTextColor = Microsoft.UI.Colors.White;
        private static readonly Color CodeBlockBackground = Color.FromArgb(255, 30, 30, 30);
        private static readonly Color InlineCodeBackground = Color.FromArgb(255, 40, 40, 40);

        /// <summary>
        /// Represents a segment of text with formatting information.
        /// </summary>
        private class TextSegment
        {
            public string Text { get; set; } = string.Empty;
            public bool IsBold { get; set; }
            public bool IsItalic { get; set; }
            public bool IsCode { get; set; }
            public bool IsInlineCode { get; set; }
            public string? LinkUrl { get; set; }
            public int HeaderLevel { get; set; } // 0 = normal text, 1-6 = h1-h6
        }

        /// <summary>
        /// Converts markdown text to a RichTextBlock with formatted runs.
        /// </summary>
        /// <param name="markdown">The markdown text to render.</param>
        /// <param name="foreground">The default text color.</param>
        /// <returns>A RichTextBlock with formatted content.</returns>
        public static RichTextBlock RenderMarkdown(string markdown, Color? foreground = null)
        {
            if (string.IsNullOrEmpty(markdown))
            {
                return new RichTextBlock();
            }

            var textColor = foreground ?? DefaultTextColor;
            var richTextBlock = new RichTextBlock
            {
                TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap,
                Foreground = new SolidColorBrush(textColor)
            };

            try
            {
                var segments = ParseMarkdown(markdown);

                System.Diagnostics.Debug.WriteLine($"[MarkdownRenderer] Parsed {segments.Count} segments from markdown");

                // Create paragraphs - separate paragraphs for code blocks to improve formatting
                Paragraph? currentParagraph = null;
                
                foreach (var segment in segments)
                {
                    // Code blocks should be in their own paragraph for better visual separation
                    if (segment.IsCode)
                    {
                        // Close previous paragraph if it exists
                        if (currentParagraph != null && currentParagraph.Inlines.Count > 0)
                        {
                            richTextBlock.Blocks.Add(currentParagraph);
                        }
                        
                        // Create new paragraph for code block
                        currentParagraph = new Paragraph();
                        var codeRun = CreateRunFromSegment(segment, textColor);
                        currentParagraph.Inlines.Add(codeRun);
                        richTextBlock.Blocks.Add(currentParagraph);
                        
                        // Start a new paragraph after code block
                        currentParagraph = new Paragraph();
                    }
                    else
                    {
                        // Regular content - add to current paragraph
                        if (currentParagraph == null)
                        {
                            currentParagraph = new Paragraph();
                        }
                        
                        var run = CreateRunFromSegment(segment, textColor);
                        currentParagraph.Inlines.Add(run);
                    }
                }
                
                // Add the last paragraph if it has content
                if (currentParagraph != null && currentParagraph.Inlines.Count > 0)
                {
                    richTextBlock.Blocks.Add(currentParagraph);
                }
                
                if (richTextBlock.Blocks.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[MarkdownRenderer] Warning: No blocks created from markdown. Markdown length: {markdown.Length}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MarkdownRenderer] Error rendering markdown: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[MarkdownRenderer] Stack trace: {ex.StackTrace}");
                // Fallback: create a simple text block with the markdown as-is
                var fallbackParagraph = new Paragraph();
                fallbackParagraph.Inlines.Add(new Run { Text = markdown, Foreground = new SolidColorBrush(textColor) });
                richTextBlock.Blocks.Add(fallbackParagraph);
            }

            return richTextBlock;
        }

        /// <summary>
        /// Builds a RichTextBlock progressively by adding words one at a time.
        /// Useful for word-by-word animation while maintaining markdown formatting.
        /// 
        /// Note: For better formatting preservation during animation, this method attempts
        /// to apply markdown formatting to the partial text as it builds. For perfect formatting,
        /// consider using plain text during animation and switching to full markdown when complete.
        /// </summary>
        /// <param name="markdown">The full markdown text.</param>
        /// <param name="wordCount">Number of words to include (up to this many words from the beginning).</param>
        /// <param name="foreground">The default text color.</param>
        /// <returns>A RichTextBlock with content up to the specified word count.</returns>
        public static RichTextBlock RenderMarkdownProgressive(string markdown, int wordCount, Color? foreground = null)
        {
            if (string.IsNullOrEmpty(markdown) || wordCount < 0)
            {
                return new RichTextBlock();
            }

            // Strategy: Build plain text up to wordCount, then try to match markdown formatting
            // Extract plain text words for counting - extract actual content, not placeholder text
            var plainText = Regex.Replace(markdown, @"```[\s\S]*?```", (match) => {
                // Extract just the code content, not placeholder markers
                var codeContent = match.Value;
                codeContent = Regex.Replace(codeContent, @"^```\w*\s*\n?", "");
                codeContent = Regex.Replace(codeContent, @"\n?```$", "");
                return codeContent;
            }); // Code blocks - extract actual code content
            plainText = Regex.Replace(plainText, @"`([^`]+)`", "$1"); // Inline code - extract content
            plainText = Regex.Replace(plainText, @"\[([^\]]+)\]\([^\)]+\)", "$1"); // Extract link text
            var tempPlainText = Regex.Replace(plainText, @"\*\*|__|\*|_|#+\s*", " "); // Remove formatting for word count
            
            var allWords = tempPlainText.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            
            if (wordCount > allWords.Length)
                wordCount = allWords.Length;

            // Build partial markdown by including segments up to wordCount
            var segments = ParseMarkdown(markdown);
            var partialText = new StringBuilder();
            int wordsAdded = 0;
            
            foreach (var segment in segments)
            {
                if (wordsAdded >= wordCount)
                    break;

                var segmentWords = segment.Text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                if (segmentWords.Length == 0)
                    continue;

                var wordsToTake = Math.Min(segmentWords.Length, wordCount - wordsAdded);
                var partialSegmentText = string.Join(" ", segmentWords.Take(wordsToTake));
                
                // Try to preserve markdown formatting in the partial text
                if (segment.IsBold)
                    partialText.Append("**").Append(partialSegmentText).Append("**");
                else if (segment.IsItalic)
                    partialText.Append("*").Append(partialSegmentText).Append("*");
                else if (segment.IsCode)
                    partialText.Append("```\n").Append(partialSegmentText).Append("\n```");
                else if (segment.IsInlineCode)
                    partialText.Append("`").Append(partialSegmentText).Append("`");
                else if (segment.HeaderLevel > 0)
                    partialText.Append(new string('#', segment.HeaderLevel)).Append(" ").Append(partialSegmentText);
                else if (!string.IsNullOrEmpty(segment.LinkUrl))
                    partialText.Append("[").Append(partialSegmentText).Append("](").Append(segment.LinkUrl).Append(")");
                else
                    partialText.Append(partialSegmentText);
                
                if (wordsAdded + wordsToTake < wordCount && wordsToTake < segmentWords.Length)
                    partialText.Append(" ");
                
                wordsAdded += wordsToTake;
            }

            // Render the partial markdown (formatting may be imperfect if we cut mid-segment)
            return RenderMarkdown(partialText.ToString(), foreground);
        }

        /// <summary>
        /// Gets the word count of markdown text (for animation purposes).
        /// </summary>
        public static int GetWordCount(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return 0;

            // Remove markdown syntax for counting
            var text = Regex.Replace(markdown, @"\*\*|__|\*|_|`|\[|\]|\(|\)|#+\s*", string.Empty);
            var words = text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            return words.Length;
        }

        /// <summary>
        /// Parses markdown text into segments with formatting information.
        /// </summary>
        private static List<TextSegment> ParseMarkdown(string markdown)
        {
            var segments = new List<TextSegment>();
            
            // Simple regex-based parser for common markdown patterns
            // This is a simplified parser - for production, consider a full markdown library
            
            // IMPORTANT: Process code blocks FIRST to prevent markdown inside code from being parsed
            // Pattern for code blocks (```language\ncode\n``` or ```\ncode\n```)
            // Use a more robust pattern that handles various code block formats
            // Match triple backticks, optional language, optional newline, then content until closing triple backticks
            var codeBlockPattern = @"```(\w+)?\s*\n?([\s\S]*?)```";
            var codeBlockMatches = Regex.Matches(markdown, codeBlockPattern, RegexOptions.Multiline | RegexOptions.Singleline);
            
            // Replace code blocks with placeholders BEFORE processing other markdown
            // Process in reverse order to preserve indices when replacing
            var processedMarkdown = markdown;
            var codeBlocks = new List<(string placeholder, string code)>();
            int codeBlockIndex = 0;
            
            // Store matches and process in reverse to avoid index shifting issues
            var matchesList = new List<Match>();
            foreach (Match match in codeBlockMatches)
            {
                matchesList.Add(match);
            }
            
            // Process in reverse order
            for (int i = matchesList.Count - 1; i >= 0; i--)
            {
                var match = matchesList[i];
                if (!match.Success || match.Index < 0)
                    continue;
                    
                var placeholder = $"__CODEBLOCK_{codeBlockIndex}__";
                var codeContent = match.Groups.Count > 2 ? match.Groups[2].Value.Trim() : string.Empty;
                codeBlocks.Add((placeholder, codeContent));
                
                // Replace the entire match (including ``` markers) - reverse order prevents index issues
                // Add bounds checking to prevent ArgumentOutOfRangeException
                var startIndex = match.Index;
                var endIndex = startIndex + match.Length;
                
                if (startIndex < 0 || startIndex >= processedMarkdown.Length)
                    continue;
                    
                if (endIndex > processedMarkdown.Length)
                    endIndex = processedMarkdown.Length;
                
                var before = startIndex > 0 ? processedMarkdown.Substring(0, startIndex) : string.Empty;
                var after = endIndex < processedMarkdown.Length ? processedMarkdown.Substring(endIndex) : string.Empty;
                processedMarkdown = before + placeholder + after;
                
                codeBlockIndex++;
            }
            
            // Reverse the list to maintain original order
            codeBlocks.Reverse();

            // Pattern for inline code (`code`) - but NOT code blocks (already processed)
            // Match single backticks that are NOT part of triple backticks
            var inlineCodePattern = @"(?<!`)`([^`\n]+)`(?!`)";
            var inlineCodeMatches = Regex.Matches(processedMarkdown, inlineCodePattern);
            var inlineCodes = new List<(string placeholder, string code)>();
            int inlineCodeIndex = 0;
            var inlineCodeReplacements = new List<(int index, int length, string replacement)>();
            foreach (Match match in inlineCodeMatches)
            {
                if (!match.Success || match.Index < 0 || match.Index >= processedMarkdown.Length)
                    continue;
                    
                var placeholder = $"__INLINECODE_{inlineCodeIndex}__";
                if (match.Groups.Count > 1)
                {
                    inlineCodes.Add((placeholder, match.Groups[1].Value));
                    inlineCodeReplacements.Add((match.Index, match.Length, placeholder));
                    inlineCodeIndex++;
                }
            }
            // Apply replacements in reverse order
            inlineCodeReplacements.Reverse();
            foreach (var (index, length, replacement) in inlineCodeReplacements)
            {
                if (index >= 0 && index < processedMarkdown.Length)
                {
                    var endIndex = index + length;
                    if (endIndex > processedMarkdown.Length) endIndex = processedMarkdown.Length;
                    var before = index > 0 ? processedMarkdown.Substring(0, index) : string.Empty;
                    var after = endIndex < processedMarkdown.Length ? processedMarkdown.Substring(endIndex) : string.Empty;
                    processedMarkdown = before + replacement + after;
                }
            }

            // Pattern for links [text](url)
            var linkPattern = @"\[([^\]]+)\]\(([^\)]+)\)";
            var linkMatches = Regex.Matches(processedMarkdown, linkPattern);
            var links = new List<(string placeholder, string text, string url)>();
            int linkIndex = 0;
            var linkReplacements = new List<(int index, int length, string replacement)>();
            foreach (Match match in linkMatches)
            {
                if (!match.Success || match.Index < 0 || match.Index >= processedMarkdown.Length)
                    continue;
                    
                var placeholder = $"__LINK_{linkIndex}__";
                if (match.Groups.Count > 2)
                {
                    links.Add((placeholder, match.Groups[1].Value, match.Groups[2].Value));
                    linkReplacements.Add((match.Index, match.Length, placeholder));
                    linkIndex++;
                }
            }
            // Apply replacements in reverse order
            linkReplacements.Reverse();
            foreach (var (index, length, replacement) in linkReplacements)
            {
                if (index >= 0 && index < processedMarkdown.Length)
                {
                    var endIndex = index + length;
                    if (endIndex > processedMarkdown.Length) endIndex = processedMarkdown.Length;
                    var before = index > 0 ? processedMarkdown.Substring(0, index) : string.Empty;
                    var after = endIndex < processedMarkdown.Length ? processedMarkdown.Substring(endIndex) : string.Empty;
                    processedMarkdown = before + replacement + after;
                }
            }

            // Pattern for headers (# Header, ## Header, etc.)
            var headerPattern = @"^(#{1,6})\s+(.+)$";
            var headerMatches = Regex.Matches(processedMarkdown, headerPattern, RegexOptions.Multiline);
            var headers = new List<(string placeholder, int level, string text)>();
            int headerIndex = 0;
            var headerReplacements = new List<(int index, int length, string replacement)>();
            foreach (Match match in headerMatches)
            {
                if (!match.Success || match.Index < 0 || match.Index >= processedMarkdown.Length)
                    continue;
                    
                var placeholder = $"__HEADER_{headerIndex}__";
                if (match.Groups.Count > 2)
                {
                    var level = match.Groups[1].Value.Length;
                    headers.Add((placeholder, level, match.Groups[2].Value));
                    headerReplacements.Add((match.Index, match.Length, placeholder));
                    headerIndex++;
                }
            }
            // Apply replacements in reverse order
            headerReplacements.Reverse();
            foreach (var (index, length, replacement) in headerReplacements)
            {
                if (index >= 0 && index < processedMarkdown.Length)
                {
                    var endIndex = index + length;
                    if (endIndex > processedMarkdown.Length) endIndex = processedMarkdown.Length;
                    var before = index > 0 ? processedMarkdown.Substring(0, index) : string.Empty;
                    var after = endIndex < processedMarkdown.Length ? processedMarkdown.Substring(endIndex) : string.Empty;
                    processedMarkdown = before + replacement + after;
                }
            }

            // Pattern for bold (**text** or __text__)
            // Make sure we don't match inside placeholders or already processed content
            var boldPattern = @"(\*\*|__)([^\*\n]+?)\1";
            var boldMatches = Regex.Matches(processedMarkdown, boldPattern);
            var bolds = new List<(string placeholder, string text)>();
            var boldReplacements = new List<(int index, int length, string replacement)>();
            int boldIndex = 0;
            foreach (Match match in boldMatches)
            {
                // Validate match indices before using them
                if (!match.Success || match.Index < 0 || match.Index >= processedMarkdown.Length)
                    continue;
                    
                var endIndex = match.Index + match.Length;
                if (endIndex > processedMarkdown.Length)
                    endIndex = processedMarkdown.Length;
                
                // Skip if this match is inside a placeholder (shouldn't happen, but be safe)
                if (match.Value.Contains("__") && match.Value.Contains("_"))
                {
                    var beforeMatch = match.Index > 0 ? processedMarkdown.Substring(0, match.Index) : string.Empty;
                    var afterMatch = endIndex < processedMarkdown.Length ? processedMarkdown.Substring(endIndex) : string.Empty;
                    // Check if we're inside a placeholder
                    if (beforeMatch.Contains("__") || afterMatch.StartsWith("__"))
                        continue;
                }
                
                var placeholder = $"__BOLD_{boldIndex}__";
                if (match.Groups.Count > 2)
                {
                    bolds.Add((placeholder, match.Groups[2].Value));
                    // Store replacement info instead of replacing immediately
                    boldReplacements.Add((match.Index, match.Length, placeholder));
                    boldIndex++;
                }
            }
            // Apply bold replacements in reverse order to preserve indices
            boldReplacements.Reverse();
            foreach (var (index, length, replacement) in boldReplacements)
            {
                if (index >= 0 && index < processedMarkdown.Length)
                {
                    var endIdx = index + length;
                    if (endIdx > processedMarkdown.Length) endIdx = processedMarkdown.Length;
                    var before = index > 0 ? processedMarkdown.Substring(0, index) : string.Empty;
                    var after = endIdx < processedMarkdown.Length ? processedMarkdown.Substring(endIdx) : string.Empty;
                    processedMarkdown = before + replacement + after;
                }
            }

            // Pattern for italic (*text* or _text_)
            var italicPattern = @"(?<!\*)\*([^\*\n]+?)\*(?!\*)|(?<!_)_([^_\n]+?)_(?!_)";
            var italicMatches = Regex.Matches(processedMarkdown, italicPattern);
            var italics = new List<(string placeholder, string text)>();
            var italicReplacements = new List<(int index, int length, string replacement)>();
            int italicIndex = 0;
            foreach (Match match in italicMatches)
            {
                if (!match.Success || match.Index < 0 || match.Index >= processedMarkdown.Length)
                    continue;
                    
                var text = match.Groups[1].Value + match.Groups[2].Value; // Combine both groups
                var placeholder = $"__ITALIC_{italicIndex}__";
                italics.Add((placeholder, text));
                italicReplacements.Add((match.Index, match.Length, placeholder));
                italicIndex++;
            }
            // Apply replacements in reverse order
            italicReplacements.Reverse();
            foreach (var (index, length, replacement) in italicReplacements)
            {
                if (index >= 0 && index < processedMarkdown.Length)
                {
                    var endIdx = index + length;
                    if (endIdx > processedMarkdown.Length) endIdx = processedMarkdown.Length;
                    var before = index > 0 ? processedMarkdown.Substring(0, index) : string.Empty;
                    var after = endIdx < processedMarkdown.Length ? processedMarkdown.Substring(endIdx) : string.Empty;
                    processedMarkdown = before + replacement + after;
                }
            }

            // Split remaining text by placeholders
            // Use a more specific pattern to match only our placeholders
            var placeholderPattern = @"(__(?:CODEBLOCK|INLINECODE|LINK|HEADER|BOLD|ITALIC)_\d+__)";
            var parts = Regex.Split(processedMarkdown, placeholderPattern);
            
            foreach (var part in parts)
            {
                if (string.IsNullOrEmpty(part))
                    continue;

                var segment = new TextSegment();
                
                // Check if this part is a placeholder (starts and ends with __)
                bool isPlaceholder = part.StartsWith("__") && part.EndsWith("__") && part.Contains("_");

                // Check for code blocks
                var codeBlock = codeBlocks.FirstOrDefault(cb => cb.placeholder == part);
                if (codeBlock.placeholder != null)
                {
                    segment.Text = codeBlock.code;
                    segment.IsCode = true;
                    segments.Add(segment);
                    continue;
                }

                // Check for inline code
                var inlineCode = inlineCodes.FirstOrDefault(ic => ic.placeholder == part);
                if (inlineCode.placeholder != null)
                {
                    segment.Text = inlineCode.code;
                    segment.IsInlineCode = true;
                    segments.Add(segment);
                    continue;
                }

                // Check for links
                var link = links.FirstOrDefault(l => l.placeholder == part);
                if (link.placeholder != null)
                {
                    segment.Text = link.text;
                    segment.LinkUrl = link.url;
                    segments.Add(segment);
                    continue;
                }

                // Check for headers
                var header = headers.FirstOrDefault(h => h.placeholder == part);
                if (header.placeholder != null)
                {
                    segment.Text = header.text;
                    segment.HeaderLevel = header.level;
                    segments.Add(segment);
                    continue;
                }

                // Check for bold
                var bold = bolds.FirstOrDefault(b => b.placeholder == part);
                if (bold.placeholder != null)
                {
                    segment.Text = bold.text;
                    segment.IsBold = true;
                    segments.Add(segment);
                    continue;
                }

                // Check for italic
                var italic = italics.FirstOrDefault(i => i.placeholder == part);
                if (italic.placeholder != null)
                {
                    segment.Text = italic.text;
                    segment.IsItalic = true;
                    segments.Add(segment);
                    continue;
                }

                // If we get here and it looks like a placeholder but wasn't matched, skip it
                if (isPlaceholder)
                {
                    System.Diagnostics.Debug.WriteLine($"[MarkdownRenderer] Warning: Unmatched placeholder found: {part}. Skipping to avoid showing placeholder text.");
                    continue;
                }

                // Regular text - check if it contains placeholder patterns
                var cleanedText = part;
                
                // Remove any placeholder-like patterns (both full __PLACEHOLDER_0__ and partial CODEBLOCK_1, HEADER_0, etc.)
                // This is important because placeholders might leak through if matching fails
                cleanedText = Regex.Replace(cleanedText, @"__\w+_\d+__", string.Empty); // Full placeholders with underscores
                
                // Remove partial placeholders (without underscores) - these might be attached to other text
                // Be more aggressive - remove even if attached to colons, spaces, etc.
                cleanedText = Regex.Replace(cleanedText, @"[:;,\s]*(CODEBLOCK|HEADER|LINK|BOLD|ITALIC|INLINECODE)_\d+[:;,\s]*", " ", RegexOptions.IgnoreCase);
                cleanedText = Regex.Replace(cleanedText, @"(CODEBLOCK|HEADER|LINK|BOLD|ITALIC|INLINECODE)_\d+", string.Empty, RegexOptions.IgnoreCase);
                
                // Also check if the entire text is just a placeholder (like "HEADER_0" by itself)
                var trimmedCleaned = cleanedText.Trim();
                if (Regex.IsMatch(trimmedCleaned, @"^(CODEBLOCK|HEADER|LINK|BOLD|ITALIC|INLINECODE)_\d+$", RegexOptions.IgnoreCase))
                {
                    // Skip this segment entirely - it's just a placeholder
                    System.Diagnostics.Debug.WriteLine($"[MarkdownRenderer] Skipping standalone placeholder: {trimmedCleaned}");
                    continue;
                }
                
                // Clean up extra whitespace left by removals
                cleanedText = Regex.Replace(cleanedText, @"\s+", " ").Trim();
                
                if (!string.IsNullOrEmpty(cleanedText))
                {
                    segment.Text = cleanedText;
                    segments.Add(segment);
                }
            }

            // Final pass: Remove any remaining placeholder artifacts from segment text
            // Only clean regular text segments, and be conservative
            for (int i = 0; i < segments.Count; i++)
            {
                var segment = segments[i];
                if (!segment.IsCode && !segment.IsInlineCode && !segment.IsBold && !segment.IsItalic && segment.HeaderLevel == 0 && string.IsNullOrEmpty(segment.LinkUrl))
                {
                    // This is regular text - remove placeholder patterns aggressively
                    var originalText = segment.Text;
                    // Remove placeholders even if attached to colons, spaces, etc.
                    segment.Text = Regex.Replace(segment.Text, @"[:;,\s]*(CODEBLOCK|HEADER|LINK|BOLD|ITALIC|INLINECODE)_\d+[:;,\s]*", " ", RegexOptions.IgnoreCase);
                    segment.Text = Regex.Replace(segment.Text, @"(CODEBLOCK|HEADER|LINK|BOLD|ITALIC|INLINECODE)_\d+", string.Empty, RegexOptions.IgnoreCase);
                    // Clean whitespace if we removed something
                    if (segment.Text != originalText)
                    {
                        segment.Text = Regex.Replace(segment.Text, @"\s+", " ").Trim();
                        System.Diagnostics.Debug.WriteLine($"[MarkdownRenderer] Final cleanup: '{originalText}' -> '{segment.Text}'");
                    }
                }
            }

            return segments;
        }

        /// <summary>
        /// Creates a Run element from a text segment with appropriate formatting.
        /// </summary>
        private static Run CreateRunFromSegment(TextSegment segment, Color defaultColor)
        {
            var run = new Run { Text = segment.Text };

            // Apply formatting
            if (segment.IsBold)
            {
                run.FontWeight = FontWeights.Bold;
            }

            if (segment.IsItalic)
            {
                run.FontStyle = Windows.UI.Text.FontStyle.Italic;
            }

            if (segment.IsCode)
            {
                // Code blocks: monospace font, colored text, and add newlines for better formatting
                run.FontFamily = new FontFamily("Consolas, Courier New, monospace");
                run.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 200, 150)); // Light orange for code
                // Add newline before and after code blocks for visual separation
                if (!segment.Text.StartsWith("\n"))
                    run.Text = "\n" + run.Text;
                if (!segment.Text.EndsWith("\n"))
                    run.Text = run.Text + "\n";
            }
            else if (segment.IsInlineCode)
            {
                // Inline code: monospace font, colored text
                run.FontFamily = new FontFamily("Consolas, Courier New, monospace");
                run.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 200, 150)); // Light orange for code
            }

            if (segment.HeaderLevel > 0)
            {
                // Headers: larger font, bold
                run.FontWeight = FontWeights.Bold;
                var headerSize = 24 - (segment.HeaderLevel * 2); // h1=24, h2=22, etc.
                run.FontSize = Math.Max(16, headerSize);
            }

            if (!string.IsNullOrEmpty(segment.LinkUrl))
            {
                // Links: blue color, underline
                run.Foreground = new SolidColorBrush(Color.FromArgb(255, 100, 150, 255));
                run.TextDecorations = Windows.UI.Text.TextDecorations.Underline;
            }

            return run;
        }
    }
}
