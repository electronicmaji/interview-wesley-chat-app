---
name: Optimize Streaming Performance
overview: "Identify and fix performance bottlenecks causing laggy display of AI responses. The main issues are: 100ms polling interval, word-by-word animation delays (30ms/word), awaiting animations blocking updates, frequent visual tree traversals, multiple periodic timers, and expensive ScrollToBottom calls on every update."
todos:
  - id: reduce-polling-interval
    content: Reduce polling interval from 100ms to 50ms with adaptive delay (faster when chunks available)
    status: pending
  - id: non-blocking-animations
    content: Make word-by-word animations non-blocking for streaming updates (fire-and-forget, direct text update)
    status: pending
  - id: reduce-animation-delays
    content: Reduce word-by-word delay from 30ms to 10-15ms and fade-in from 800ms to 200ms
    status: pending
  - id: debounce-scrolling
    content: Implement debounced ScrollToBottom (150ms delay) to reduce expensive scroll operations
    status: pending
  - id: optimize-timers
    content: Reduce MarkdownTextBlock color fix timer frequency from 100ms to 500ms or make conditional
    status: pending
  - id: conditional-tree-traversal
    content: Only call ApplyWhiteForegroundToChildren when content actually changes, not on every timer tick
    status: pending
  - id: batch-ui-updates
    content: Consider batching multiple chunk updates into single UI update cycle for better performance
    status: pending
    dependencies:
      - reduce-polling-interval
---

# Performance Optimization Plan

## Current Performance Bottlenecks Identified

1. **Polling Interval**: 100ms delay between polls (line 619 in `ChatPage.xaml.cs`)
2. **Word-by-Word Animation**: 30ms delay per word (line 395) - blocks UI updates
3. **Animation Blocking**: Code awaits word-by-word animations (line 916), preventing immediate display
4. **Visual Tree Traversal**: `ApplyWhiteForegroundToChildren` called frequently (every 100ms via timer, on every update)
5. **Multiple Periodic Timers**: 100ms timer per MarkdownTextBlock (line 843) for color fixes
6. **ScrollToBottom**: Called on every chunk update (line 602), can be expensive
7. **Fade-in Animation**: 800ms fade-in delay (line 306) for markdown content
8. **DispatcherQueue Overhead**: Multiple `TryEnqueue` calls per update cycle

## Optimization Strategy

### Phase 1: Reduce Polling Latency
- **File**: `App/Pages/ChatPage.xaml.cs`
- Reduce polling interval from 100ms to 50ms (or make it adaptive)
- Consider exponential backoff when no chunks available, immediate retry when chunks found

### Phase 2: Optimize Animation Strategy
- **File**: `App/Pages/ChatPage.xaml.cs`
- Make word-by-word animation non-blocking (fire-and-forget for streaming updates)
- Only animate on initial display, not on incremental updates
- Reduce word delay from 30ms to 10-15ms for faster feel
- Remove or reduce fade-in animation duration (800ms → 200ms) or make it optional

### Phase 3: Optimize Visual Tree Operations
- **File**: `App/Pages/ChatPage.xaml.cs`
- Reduce frequency of `ApplyWhiteForegroundToChildren` calls
- Cache visual tree traversal results when possible
- Only traverse when content actually changes, not on every timer tick
- Consider debouncing the periodic timer (100ms → 500ms) or removing it if styles are sufficient

### Phase 4: Optimize Scroll Performance
- **File**: `App/Pages/ChatPage.xaml.cs`
- Debounce `ScrollToBottom` calls (only scroll every N updates or after a delay)
- Use `ChangeView` with smooth scrolling disabled for faster updates
- Only scroll if user is near bottom (don't interrupt manual scrolling)

### Phase 5: Batch UI Updates
- **File**: `App/Pages/ChatPage.xaml.cs`
- Batch multiple chunk updates into single UI update cycle
- Use `DispatcherQueuePriority.Low` for non-critical updates
- Update text directly without waiting for animations during streaming

## Implementation Details

### 1. Adaptive Polling (`PollStreamingChunksAsync`)
```csharp
// Current: await Task.Delay(100);
// Optimized: Adaptive delay based on activity
int delay = chunks.Count > 0 ? 25 : 100; // Faster when chunks available
await Task.Delay(delay);
```

### 2. Non-Blocking Animations (`UpdateMessageUI`)
```csharp
// Current: await AnimateTextUpdate(thinkingText, newThinkingText);
// Optimized: Fire-and-forget for streaming, only await on initial display
if (isInitialDisplay) {
    await AnimateTextUpdate(thinkingText, newThinkingText);
} else {
    thinkingText.Text = newThinkingText; // Direct update, no animation
    _ = AnimateTextUpdate(thinkingText, newThinkingText); // Background animation
}
```

### 3. Debounced Scrolling
```csharp
private DispatcherQueueTimer? _scrollDebounceTimer;
private void DebouncedScrollToBottom() {
    _scrollDebounceTimer?.Stop();
    _scrollDebounceTimer = _dispatcherQueue?.CreateTimer();
    _scrollDebounceTimer.Interval = TimeSpan.FromMilliseconds(150);
    _scrollDebounceTimer.Tick += (s, e) => {
        ScrollToBottom();
        _scrollDebounceTimer?.Stop();
    };
    _scrollDebounceTimer.Start();
}
```

### 4. Reduced Timer Frequency
```csharp
// Current: timer.Interval = TimeSpan.FromMilliseconds(100);
// Optimized: timer.Interval = TimeSpan.FromMilliseconds(500);
// Or: Only run timer when content is actively streaming
```

### 5. Conditional Visual Tree Traversal
```csharp
// Only traverse when text actually changed
if (contentMarkdown.Text != previousText) {
    ApplyWhiteForegroundToChildren(contentMarkdown);
    previousText = contentMarkdown.Text;
}
```

## Expected Performance Improvements

- **Reduced Latency**: 50-75ms faster chunk display (reduced polling + no animation blocking)
- **Smoother Updates**: Text appears immediately, animations happen in background
- **Lower CPU Usage**: Fewer visual tree traversals, debounced scrolling
- **Better Responsiveness**: User sees content faster, especially for long responses

## Testing Considerations

- Verify animations still work for initial message display
- Ensure theme fixes still apply correctly with reduced timer frequency
- Test with long responses to ensure batching doesn't cause issues
- Verify scroll behavior doesn't interrupt user manual scrolling