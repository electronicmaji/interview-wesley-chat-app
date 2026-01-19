# Development Process - Beta 1.0

This document chronicles the step-by-step development process from initial setup to the beta 1.0 release.

## Phase 1: Project Setup

### 1.1 WinUI 3 Project Creation

**Files Created**:
- `App/App.csproj` - .NET 8 WinUI 3 project file
- `App/App.xaml` - Application entry point XAML
- `App/App.xaml.cs` - Application entry point code-behind
- `App/MainWindow.xaml` - Main window XAML
- `App/MainWindow.xaml.cs` - Main window code-behind
- `App/app.manifest` - Application manifest

**Key Configuration** (`App/App.csproj`):
```xml
<TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>
<UseWinUI>true</UseWinUI>
<WindowsPackageType>None</WindowsPackageType>
<ApplicationIcon>Assets\app-icon.ico</ApplicationIcon>
```

**NuGet Packages Added**:
- `Microsoft.WindowsAppSDK` (Version 1.8.250907003)
- `CommunityToolkit.WinUI.UI.Controls` (Version 7.1.2)
- `CommunityToolkit.WinUI.UI.Animations` (Version 7.1.2)
- `CommunityToolkit.WinUI.UI.Controls.Markdown` (Version 7.1.2)

### 1.2 Python Backend Structure

**Files Created**:
- `backend/__init__.py` - Python package marker
- `backend/api.py` - Core API module
- `backend/http_server.py` - Flask HTTP server
- `backend/requirements.txt` - Python dependencies

**Python Dependencies** (`backend/requirements.txt`):
```
anthropic>=0.34.0
python-dotenv>=1.0.0
flask>=3.0.0
flask-cors>=4.0.0
```

### 1.3 Environment Configuration

**Files Created**:
- `.env` - Environment variables (gitignored)
  - Contains: `ANTHROPIC_API_KEY=sk-ant-...`

**Configuration**:
- API key loaded via `python-dotenv` in `api.py`
- Searches for `.env` in backend directory and project root

## Phase 2: Basic UI Implementation

### 2.1 ChatPage Creation

**Files Created**:
- `App/Pages/ChatPage.xaml` - Main chat interface XAML
- `App/Pages/ChatPage.xaml.cs` - Chat page code-behind

**UI Structure** (`ChatPage.xaml`):
- `ScrollViewer` for message display area
- `StackPanel` for messages container
- `Border` with `Grid` for input area
- `TextBox` for message input
- `Button` for send action
- `ProgressRing` for loading indicator
- `Border` for error messages

**Key Features**:
- Placeholder text: "Type your message... (Enter to send, Shift+Enter for new line)"
- `AcceptsReturn="True"` for multi-line input
- `TextWrapping="Wrap"` for long messages
- `MinHeight="40"` and `MaxHeight="120"` for input field

### 2.2 Message Display Components

**Files Created**:
- `App/Controls/MessageBubble.xaml` - Message bubble UI
- `App/Controls/MessageBubble.xaml.cs` - Message bubble code-behind
- `App/Controls/ThinkingIndicator.xaml` - Thinking indicator UI
- `App/Controls/ThinkingIndicator.xaml.cs` - Thinking indicator code-behind

**MessageBubble Features**:
- User messages: Blue background, right-aligned
- Assistant messages: Dark gray background, left-aligned
- Max width: 600px
- Corner radius: 8px
- Padding: 12px

**Initial Issues Fixed**:
- Removed `Card` control (not available), replaced with `Border`
- Fixed `HorizontalAlignmentProperty` hiding inherited member (added `new` keyword)
- Added `using Windows.UI;` for `Color` type

### 2.3 Data Models

**Files Created**:
- `App/Models/Message.cs` - Message model
- `App/Models/StreamChunk.cs` - Streaming chunk model

**Message Model**:
```csharp
public enum MessageRole { User, Assistant }
public class Message
{
    public MessageRole Role { get; set; }
    public string Content { get; set; } = string.Empty;
    public string Thinking { get; set; } = string.Empty;
    public bool IsStreaming { get; set; }
}
```

**StreamChunk Model**:
```csharp
public class StreamChunk
{
    public string Type { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string BlockType { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
```

## Phase 3: Backend API Implementation

### 3.1 Anthropic Client Setup

**File**: `backend/api.py`

**Initialization Function**:
```python
def initialize() -> bool:
    """Initialize the backend with API key from .env"""
    global client, conversation_history
    
    # Load .env file (searches backend/ and project root)
    load_dotenv()
    api_key = os.getenv("ANTHROPIC_API_KEY")
    
    if not api_key:
        print("ERROR: ANTHROPIC_API_KEY not found")
        return False
    
    client = Anthropic(api_key=api_key)
    conversation_history = []
    return True
```

**Key Features**:
- Environment variable loading with fallback paths
- Error handling for missing API key
- Conversation history initialization

### 3.2 Streaming Architecture

**Queue-Based Streaming Pattern**:

**Global State**:
```python
chunk_queue = Queue()  # Thread-safe queue
streaming_complete = False
streaming_error = None
conversation_history = []
streaming_lock = threading.Lock()
```

**Streaming Function** (`start_streaming_chat`):
1. Reset streaming state
2. Clear queue
3. Add user message to history
4. Start background worker thread
5. Worker streams from Anthropic API
6. Puts chunks into queue

**Chunk Types Handled**:
- `content_block_start`: Block type (thinking/text)
- `content_block_delta`: Thinking or text content
- `content_block_stop`: Block finished
- `message_stop`: Message complete

**Key Implementation**:
```python
def worker():
    with client.messages.stream(
        model="claude-sonnet-4-20250514",
        max_tokens=16000,
        thinking={"type": "enabled", "budget_tokens": 10000},
        messages=conversation_history
    ) as stream:
        for event in stream:
            if event.type == "content_block_delta":
                if hasattr(event.delta, "thinking"):
                    chunk_queue.put({"type": "thinking", "text": event.delta.thinking})
                elif hasattr(event.delta, "text"):
                    chunk_queue.put({"type": "text", "text": event.delta.text})
```

**Polling Functions**:
- `get_streaming_chunks()`: Dequeues all available chunks (non-blocking)
- `is_streaming_complete()`: Returns streaming completion status
- `get_streaming_error()`: Returns error message if any

### 3.3 Extended Thinking Support

**Handling Thinking Blocks**:
- Detects `thinking` type in content blocks
- Separates thinking from regular text
- Queues thinking chunks separately
- Frontend displays thinking in separate UI section

**Key Fix**: Changed from `.get()` method (for dicts) to attribute access (for objects):
```python
# Before (incorrect):
block_type = event.content_block.get("type")

# After (correct):
block_type = event.content_block.type  # Direct attribute access
```

## Phase 4: HTTP Bridge Implementation

### 4.1 Flask HTTP Server

**File**: `backend/http_server.py`

**Server Setup**:
```python
app = Flask(__name__)
CORS(app)  # Enable CORS for localhost

if __name__ == "__main__":
    app.run(host='127.0.0.1', port=8765, debug=False)
```

**Endpoints Implemented**:
1. `GET /health` - Health check
2. `POST /initialize` - Initialize backend
3. `POST /start_streaming_chat` - Start streaming
4. `GET /poll_streaming_chunks` - Get chunks
5. `GET /is_streaming_complete` - Check completion
6. `GET /get_streaming_error` - Get errors
7. `POST /clear_history` - Clear history

**Error Handling**:
- Try-catch blocks around all endpoint handlers
- HTTP status codes (400, 500) for errors
- JSON error responses with descriptive messages
- Traceback printing for debugging

**Chunk Serialization**:
- Handles both dict and object chunks
- Safe attribute access using `hasattr()` and `getattr()`
- Converts to serializable format for JSON

### 4.2 C# HTTP Client Service

**File**: `App/Services/PythonBridge.cs`

**Initialization** (`InitializeAsync`):
1. Check for existing server on `http://localhost:8765`
2. If found, reuse it (for development)
3. If not found, start new Python process
4. Poll `/health` endpoint until ready (10s timeout)
5. Call `/initialize` endpoint
6. Set `_isInitialized = true`

**Python Process Management**:
```csharp
var startInfo = new ProcessStartInfo
{
    FileName = _pythonExePath,
    Arguments = $"\"{serverScript}\"",
    UseShellExecute = false,
    RedirectStandardError = true,
    CreateNoWindow = true,
    WorkingDirectory = _backendPath
};
_pythonProcess = new Process { StartInfo = startInfo };
_pythonProcess.Start();
```

**Path Resolution**:
- `FindBackendDirectory()`: Searches up to 6 levels from app directory
- `FindPythonExecutable()`: Checks common Python installation paths
- `ValidatePythonExecutable()`: Validates Python works (not Store alias)

**HTTP Request Method** (`CallHttpMethod<T>`):
- Generic method for all HTTP calls
- Handles GET and POST requests
- JSON serialization/deserialization
- Error parsing and exception throwing
- Type conversion for responses (bool, string, List<StreamChunk>)

**Key Methods**:
- `StartStreamingChatAsync(string message)`: POST to `/start_streaming_chat`
- `PollStreamingChunksAsync()`: GET from `/poll_streaming_chunks`
- `IsStreamingCompleteAsync()`: GET from `/is_streaming_complete`
- `GetStreamingErrorAsync()`: GET from `/get_streaming_error`
- `ClearHistoryAsync()`: POST to `/clear_history`

## Phase 5: Frontend-Backend Integration

### 5.1 ChatPage Integration

**File**: `App/Pages/ChatPage.xaml.cs`

**Initialization** (`ChatPage_Loaded`):
```csharp
private async void ChatPage_Loaded(object sender, RoutedEventArgs e)
{
    LoadingIndicator.Visibility = Visibility.Visible;
    SendButton.IsEnabled = false;
    
    bool initialized = await _pythonBridge.InitializeAsync();
    
    if (!initialized)
    {
        ShowError("Failed to initialize Python backend...");
    }
    
    LoadingIndicator.Visibility = Visibility.Collapsed;
    SendButton.IsEnabled = _pythonBridge.IsInitialized;
}
```

**Message Sending** (`SendMessageAsync`):
1. Get message text from TextBox
2. Validate (not empty, not already streaming)
3. Clear input and disable controls
4. Add user message to UI
5. Create AI message placeholder
6. Start streaming via `PythonBridge`
7. Poll for chunks in background
8. Update UI as chunks arrive
9. Re-enable controls when complete

**Streaming Poll Loop** (`PollStreamingChunksAsync`):
```csharp
while (true)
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
                    message.Thinking += chunk.Text;
                else if (chunk.Type == "text")
                    message.Content += chunk.Text;
            }
            UpdateMessageUI(message, container);
            ScrollToBottom();
        });
    }
    
    if (complete) break;
    await Task.Delay(100); // Poll interval
}
```

**UI Updates**:
- Uses `DispatcherQueue.TryEnqueue()` for thread-safe UI updates
- Updates message content incrementally
- Separates thinking from regular text
- Auto-scrolls to bottom after each update

### 5.2 Message UI Rendering

**Dynamic Message Creation** (`CreateMessageContainer`):
- Creates `Border` with appropriate background color
- Adds `StackPanel` for content
- Adds thinking section if present
- Uses `MarkdownTextBlock` for AI messages (markdown support)
- Uses `TextBlock` for user messages

**Message Updates** (`UpdateMessageUI`):
- Updates thinking text if changed
- Shows/hides thinking section based on content
- Updates message content
- Handles both `MarkdownTextBlock` and `TextBlock` updates

## Phase 6: UI/UX Enhancements

### 6.1 Title Bar Customization

**File**: `App/MainWindow.xaml.cs`

**Customization Method** (`CustomizeTitleBar`):
```csharp
private void CustomizeTitleBar()
{
    var titleBar = this.AppWindow.TitleBar;
    titleBar.BackgroundColor = Color.FromArgb(255, 30, 30, 30); // #1E1E1E
    titleBar.ForegroundColor = Color.FromArgb(255, 255, 255, 255);
    titleBar.ButtonBackgroundColor = Color.FromArgb(255, 30, 30, 30);
    titleBar.ButtonForegroundColor = Color.FromArgb(255, 255, 255, 255);
    titleBar.ButtonHoverBackgroundColor = Color.FromArgb(255, 45, 45, 45);
    titleBar.ButtonPressedBackgroundColor = Color.FromArgb(255, 20, 20, 20);
    titleBar.InactiveBackgroundColor = Color.FromArgb(255, 25, 25, 25);
    titleBar.ExtendsContentIntoTitleBar = true;
}
```

**Result**: Title bar matches application body color (dark theme)

### 6.2 Custom Application Icon

**Files Created**:
- `App/Assets/chat-icon.svg` - SVG source design
- `App/Assets/create-icon.ps1` - PowerShell script to generate PNG
- `App/Assets/create-ico.ps1` - PowerShell script to generate ICO
- `App/Assets/app-icon.png` - Generated PNG icon
- `App/Assets/app-icon.ico` - Generated ICO icon

**Icon Design**:
- Blue circular background (#0078D4)
- White chat balloon with three dots
- Tail pointing down
- 256x256 resolution

**Icon Generation Process**:
1. Created SVG design in `chat-icon.svg`
2. PowerShell script uses `System.Drawing` to create PNG
3. PowerShell script creates ICO file from PNG
4. ICO file embedded in `.csproj` via `ApplicationIcon` property

**Project Configuration** (`App/App.csproj`):
```xml
<ApplicationIcon>Assets\app-icon.ico</ApplicationIcon>

<ItemGroup>
  <Content Include="Assets\app-icon.ico">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
</ItemGroup>
```

**Window Icon Setting** (`MainWindow.xaml.cs`):
- `SetWindowIcon()` method searches multiple paths
- Uses `AppWindow.SetIcon()` to set window icon
- Falls back gracefully if icon not found

### 6.3 Keyboard Shortcuts

**File**: `App/Pages/ChatPage.xaml`

**Implementation**:
- `KeyboardAccelerator` for Enter key (without modifiers)
- `KeyDown` event handler for Shift+Enter detection

**XAML**:
```xml
<TextBox x:Name="MessageInput" ...>
    <TextBox.KeyboardAccelerators>
        <KeyboardAccelerator Key="Enter" 
                             Modifiers="None"
                             Invoked="EnterKey_Invoked" />
    </TextBox.KeyboardAccelerators>
</TextBox>
```

**Code-Behind**:
```csharp
private async void EnterKey_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
{
    args.Handled = true;
    await SendMessageAsync();
}

private async void MessageInput_KeyDown(object sender, KeyRoutedEventArgs e)
{
    if (e.Key == Windows.System.VirtualKey.Enter)
    {
        var keyboardState = InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Shift);
        bool isShiftPressed = (keyboardState & Windows.UI.Core.CoreVirtualKeyStates.Down) == Windows.UI.Core.CoreVirtualKeyStates.Down;
        
        if (isShiftPressed)
        {
            // Allow TextBox to handle Shift+Enter for new line
            return;
        }
    }
}
```

**Result**:
- Enter: Sends message
- Shift+Enter: Creates new line

### 6.4 Markdown Rendering

**Implementation**:
- Uses `CommunityToolkit.WinUI.UI.Controls.MarkdownTextBlock`
- Applied to assistant messages only
- User messages use plain `TextBlock`

**Code**:
```csharp
if (message.Role == MessageRole.Assistant)
{
    var markdownText = new MarkdownTextBlock
    {
        Text = message.Content,
        Foreground = new SolidColorBrush(Colors.White),
        Background = new SolidColorBrush(Colors.Transparent),
        TextWrapping = TextWrapping.Wrap,
        IsTextSelectionEnabled = true
    };
    
    // Set up event handlers and periodic timer for theme fixes
    markdownText.Loaded += (s, e) => ApplyWhiteForegroundToChildren(markdownText);
    markdownText.LayoutUpdated += (s, e) => ApplyWhiteForegroundToChildren(markdownText);
    markdownText.RegisterPropertyChangedCallback(MarkdownTextBlock.TextProperty, (s, dp) => 
    {
        s.ClearValue(MarkdownTextBlock.ForegroundProperty);
        s.ClearValue(MarkdownTextBlock.BackgroundProperty);
        s.Foreground = WhiteBrush;
        s.Background = new SolidColorBrush(Colors.Transparent);
        ApplyWhiteForegroundToChildren(s);
    });
    
    // Periodic timer to catch dynamically recreated elements
    var timer = _dispatcherQueue.CreateTimer();
    timer.Interval = TimeSpan.FromMilliseconds(500);
    timer.Tick += (s, e) => {
        s.ClearValue(MarkdownTextBlock.ForegroundProperty);
        s.ClearValue(MarkdownTextBlock.BackgroundProperty);
        s.Foreground = WhiteBrush;
        s.Background = new SolidColorBrush(Colors.Transparent);
        ApplyWhiteForegroundToChildren(markdownText);
    };
    timer.Start();
    _markdownTimers[markdownText] = timer;
    
    stackPanel.Children.Add(markdownText);
}
```

**Features**:
- Code syntax highlighting
- Bold, italic, links
- Lists and headers
- Text selection enabled
- Theme-aware colors (white text, transparent background)
- Handles dynamic content recreation during streaming

## Phase 7: Theme and Color Fixes

### 7.1 Default MarkdownTextBlock Style

**File**: `App/Styles/Styles.xaml`

**Implementation**:
```xml
<!-- Explicit white brush that won't be overridden by theme -->
<SolidColorBrush x:Key="AIMessageTextBrush" Color="White"/>

<!-- Default style for ALL MarkdownTextBlocks -->
<Style TargetType="controls:MarkdownTextBlock">
    <Setter Property="Foreground" Value="{StaticResource AIMessageTextBrush}"/>
    <Setter Property="Background" Value="Transparent"/>
</Style>
```

**Purpose**: Ensures all `MarkdownTextBlock` instances use white foreground and transparent background by default, preventing theme overrides.

### 7.2 Visual Tree Traversal for Color Fixes

**File**: `App/Pages/ChatPage.xaml.cs`

**Method**: `ApplyWhiteForegroundToChildren(DependencyObject parent)`

**Implementation**:
- Recursively traverses visual tree of `MarkdownTextBlock`
- Finds all `TextBlock`, `RichTextBlock`, `Run`, and `Span` elements
- Uses `ClearValue()` to break `ThemeResource` bindings
- Sets local `Foreground` property to white brush
- Handles nested elements in `Paragraph` and `Span` collections

**Key Code**:
```csharp
private void ApplyWhiteForegroundToChildren(DependencyObject parent)
{
    int childCount = VisualTreeHelper.GetChildrenCount(parent);
    for (int i = 0; i < childCount; i++)
    {
        var child = VisualTreeHelper.GetChild(parent, i);
        
        if (child is TextBlock textBlock)
        {
            textBlock.ClearValue(TextBlock.ForegroundProperty);
            textBlock.Foreground = WhiteBrush;
        }
        else if (child is RichTextBlock richTextBlock)
        {
            richTextBlock.ClearValue(RichTextBlock.ForegroundProperty);
            richTextBlock.Foreground = WhiteBrush;
            // Also handle Run elements in Paragraphs
        }
        
        ApplyWhiteForegroundToChildren(child); // Recursive
    }
}
```

**Purpose**: Ensures all internal elements of `MarkdownTextBlock` use white text, even when dynamically recreated during streaming.

### 7.3 Periodic Timer System

**File**: `App/Pages/ChatPage.xaml.cs`

**Implementation**:
- Created `_markdownTimers` dictionary to track timers per `MarkdownTextBlock`
- Each timer fires every 500ms
- Re-applies foreground and background colors
- Clears `ThemeResource` bindings before setting values
- Timers are cleaned up when message containers are removed

**Purpose**: Catches dynamically recreated elements that aren't caught by event handlers.

### 7.4 System Theme Change Detection

**File**: `App/MainWindow.xaml.cs`

**Implementation**:
```csharp
var uiSettings = new UISettings();
uiSettings.ColorValuesChanged += UISettings_ColorValuesChanged;

private void UISettings_ColorValuesChanged(UISettings sender, object args)
{
    this.DispatcherQueue.TryEnqueue(() =>
    {
        CustomizeTitleBar();
    });
}
```

**Purpose**: Updates title bar colors when system theme changes (dark ↔ light mode).

**Enhanced `CustomizeTitleBar()`**:
- Detects current theme using `Application.Current.RequestedTheme`
- Sets different colors for dark and light themes
- Updates all title bar button states (normal, hover, pressed, inactive)

## Phase 8: Installer and Deployment

### 8.1 Windows Installer Creation

**Files Created**:
- `installer/setup.iss` - Inno Setup script
- `installer/build_installer.ps1` - Build automation script

**Inno Setup Script** (`setup.iss`):
- Packages WinUI application executable
- Packages Python backend executable (`chat_backend.exe`)
- Creates Start Menu shortcuts
- Sets up uninstaller
- Outputs to `installer/output/ChatAppSetup.exe`

**Build Script** (`build_installer.ps1`):
- Cleans output directory
- Builds Python backend with PyInstaller
- Builds WinUI application in Release mode
- Runs Inno Setup compiler
- Outputs installer to `installer/output/`

**Key Features**:
- Automated build process
- Includes all dependencies
- Creates proper Windows installer
- Handles both Debug and Release builds

### 8.2 HTTP Timeout Fix

**File**: `App/Services/PythonBridge.cs`

**Change**: Increased `HttpClient` timeout from 30 seconds to 5 minutes

**Purpose**: Prevents timeouts on long-running AI responses, especially on slower internet connections.

## Phase 9: Polish and Testing

### 9.1 Error Handling Improvements

**Frontend Error Handling**:
- Try-catch blocks around all async operations
- User-friendly error messages
- Error border display with close button
- Graceful degradation (disable controls on error)

**Backend Error Handling**:
- HTTP status codes for different error types
- JSON error responses
- Traceback logging for debugging
- Validation for empty messages

### 9.2 Path Resolution

**Backend Directory Finding**:
- Searches current directory
- Searches parent directory
- Traverses up from app base directory (up to 6 levels)
- Handles different build configurations (Debug/Release, x64/Win32)

**Python Executable Finding**:
- Checks common installation paths:
  - `C:\Python3*\python.exe`
  - `C:\Users\<user>\AppData\Local\Programs\Python\Python3*\python.exe`
  - `py.exe` launcher (with `-3` flag)
- Validates executable works (not Store alias)
- Handles Windows Store alias detection

**Validation**:
```csharp
private bool ValidatePythonExecutable(string path)
{
    try
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = path,
            Arguments = "--version",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        
        using (var process = Process.Start(startInfo))
        {
            process.WaitForExit(5000);
            var error = process.StandardError.ReadToEnd();
            
            // Check for Store alias error message
            if (error.Contains("Microsoft Store") || error.Contains("App execution aliases"))
            {
                return false;
            }
            
            return process.ExitCode == 0;
        }
    }
    catch
    {
        return false;
    }
}
```

### 9.3 Build Configuration Fixes

**Issues Fixed**:
1. **RuntimeIdentifier Error**: Removed `win10-x64` RID (not needed)
2. **MSVC Build Tools Error**: Removed `Microsoft.Windows.SDK.BuildTools` package
3. **Windows App SDK Version**: Updated to 1.8.250907003
4. **XAML Parsing Errors**: Removed unsupported implicit animations
5. **Namespace Errors**: Fixed `Colors`, `Color`, `KeyModifiers` namespaces
6. **Nullable Reference Types**: Added `#nullable enable` directives

### 9.4 Icon File Generation

**Process**:
1. Created SVG design (`chat-icon.svg`)
2. PowerShell script generates PNG using `System.Drawing`
3. PowerShell script generates ICO from PNG
4. ICO embedded in project via `ApplicationIcon` property
5. Icon copied to output directory

**Scripts**:
- `create-icon.ps1`: Generates PNG from design
- `create-ico.ps1`: Generates ICO from PNG

## Key Learnings and Decisions

### Architecture Evolution

1. **Python.NET → HTTP**: Switched from Python.NET to HTTP due to GIL issues and compatibility problems
2. **Process-Based → HTTP**: Considered stdin/stdout JSON-RPC, but HTTP is more debuggable
3. **Queue-Based Polling**: Chose polling over callbacks for simplicity and reliability

### Technical Challenges Solved

1. **GIL Deadlocks**: Avoided by using separate process (HTTP)
2. **Python Version Compatibility**: HTTP approach works with any Python version
3. **Thread-Safe UI Updates**: Used `DispatcherQueue.TryEnqueue()`
4. **Path Resolution**: Robust multi-strategy path finding
5. **Windows Store Aliases**: Detection and validation of Python executables
6. **Streaming Chunks**: Queue-based pattern for reliable chunk delivery

### Code Quality Improvements

1. **Error Handling**: Comprehensive try-catch blocks
2. **Logging**: Debug logging throughout for troubleshooting
3. **Code Organization**: Clear separation of concerns
4. **Type Safety**: Proper use of nullable reference types
5. **Resource Management**: Proper disposal of processes and HTTP clients
6. **Theme Management**: Multi-layered approach (styles, event handlers, periodic timers) for theme-aware UI
7. **Visual Tree Traversal**: Recursive methods to reach deeply nested UI elements
8. **System Integration**: Proper handling of system theme changes

## Build and Deployment

### Development Build
```bash
# Build C# project
dotnet build App/App.csproj

# Install Python dependencies
pip install -r backend/requirements.txt

# Run (starts Python server automatically)
# Launch from Visual Studio or:
dotnet run --project App/App.csproj
```

### Release Build
```bash
# Build Release configuration
dotnet build App/App.csproj -c Release

# Python server runs automatically on startup
```

### Testing Checklist
- [x] Application starts successfully
- [x] Python backend initializes
- [x] Messages send and receive
- [x] Streaming works correctly
- [x] Extended thinking displays
- [x] Markdown renders properly
- [x] Enter key sends message
- [x] Shift+Enter creates new line
- [x] Error handling works
- [x] Icon displays correctly
- [x] Title bar matches theme
- [x] Theme switching works (dark ↔ light mode)
- [x] AI message text remains white in both themes
- [x] AI message background remains transparent in both themes
- [x] Title bar buttons update with theme changes
- [x] Long-running responses don't timeout
- [x] Installer builds successfully
- [x] Installer includes all necessary components

## Beta 1.0 Release

**Status**: Complete and functional

**Features Delivered**:
- ✅ WinUI 3 chat interface
- ✅ Real-time streaming responses
- ✅ Extended thinking display
- ✅ Markdown rendering
- ✅ Custom icon and title bar
- ✅ Keyboard shortcuts
- ✅ Error handling
- ✅ Multi-line input support
- ✅ Theme-aware UI (dark/light mode support)
- ✅ System theme change detection
- ✅ Windows installer (Inno Setup)
- ✅ Long timeout support for slow connections

**Known Limitations**:
- Requires Python installed (not bundled)
- API key in `.env` file (not secure storage)
- No conversation persistence
- Single conversation thread

**Next Steps for Future Versions**:
- Bundle Python runtime
- Secure API key storage
- Conversation history persistence
- Multiple conversation threads
- Settings panel
- Improved markdown rendering (tables, images, advanced formatting)
- Code syntax highlighting improvements