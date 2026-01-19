# Project Structure Map - Beta 1.0

Complete directory structure and file descriptions for the ChatGPT clone desktop application.

## Project Root Structure

```
interview-wesley-chat-app/
├── App/                          # WinUI 3 Frontend (C#/.NET 8)
│   ├── Pages/                    # Application pages
│   ├── Controls/                 # Reusable UI controls
│   ├── Services/                 # Business logic services
│   ├── Models/                   # Data models
│   ├── Assets/                   # Icons and resources
│   ├── Styles/                   # XAML styles and themes
│   ├── Properties/               # Application properties
│   ├── bin/                      # Build output (binaries)
│   ├── obj/                      # Build artifacts
│   ├── App.xaml                  # Application entry point XAML
│   ├── App.xaml.cs               # Application entry point code-behind
│   ├── MainWindow.xaml           # Main window XAML
│   ├── MainWindow.xaml.cs         # Main window code-behind
│   ├── App.csproj                # .NET project file
│   ├── App.csproj.user           # User-specific project settings
│   └── app.manifest              # Application manifest
├── backend/                      # Python Backend
│   ├── __init__.py               # Python package marker
│   ├── api.py                    # Core API module (Anthropic integration)
│   ├── http_server.py            # Flask HTTP server
│   ├── api_server.py             # Legacy JSON-RPC server (unused)
│   ├── build_backend.py          # PyInstaller build script (for future use)
│   ├── test_server.py            # Test server script
│   ├── requirements.txt          # Python dependencies
│   ├── requirements-build.txt    # Build-time dependencies
│   └── __pycache__/              # Python bytecode cache
├── installer/                    # Installer scripts (for future use)
│   ├── setup.iss                 # Inno Setup script
│   └── build_installer.ps1       # Build automation script
├── .env                          # Environment variables (gitignored)
├── .gitignore                    # Git ignore rules
├── ChatApp.sln                   # Visual Studio solution file
├── README.md                     # Main project documentation
├── ARCHITECTURE.md               # System architecture documentation
├── DEVELOPMENT.md                # Development process documentation
├── PROJECT_MAP.md                # This file - project structure map
├── PROJECT_REQUIREMENTS.md       # Original project requirements
├── ANTHROPIC_API_REFERENCE.md    # Anthropic API reference
├── BLOCKERS_AND_SOLUTIONS.md     # Development blockers and solutions
├── TIME_ESTIMATION.md            # Time estimation documentation
├── EVALUATION_RUBRIC.md          # Evaluation criteria
├── QUICKSTART_CHECKLIST.md       # Quick start checklist
├── GIT_BEST_PRACTICES.md         # Git best practices
├── GOOGLE_SLIDES_INSTRUCTIONS.md # Presentation instructions
├── INSTALLER_DOCUMENTATION_TEMPLATE.md # Installer docs template
└── presentation_outline.md       # Presentation outline
```

## Frontend Structure (App/)

### Pages/ - Application Pages

#### `ChatPage.xaml` / `ChatPage.xaml.cs`
**Purpose**: Main chat interface page

**Components**:
- `MessagesScrollViewer`: Scrollable area for messages
- `MessagesPanel`: StackPanel containing message bubbles
- `MessageInput`: TextBox for user input
- `SendButton`: Button to send messages
- `LoadingIndicator`: ProgressRing for loading states
- `ErrorBorder`: Error message display

**Key Features**:
- Real-time message streaming
- Markdown rendering for AI responses (using `MarkdownTextBlock`)
- Theme-aware text and background colors (dark/light mode support)
- Thinking indicator display
- Auto-scroll to latest message
- Keyboard shortcuts (Enter to send, Shift+Enter for newline)
- Error handling and display
- Periodic timers to maintain correct colors during dynamic content updates

### Controls/ - Reusable UI Controls

#### `MessageBubble.xaml` / `MessageBubble.xaml.cs`
**Purpose**: Reusable message bubble control

**Features**:
- User messages: Blue background, right-aligned
- Assistant messages: Dark gray background, left-aligned
- Max width: 600px
- Corner radius: 8px
- Padding: 12px

**Note**: Originally used `Card` control, replaced with `Border` for compatibility.

#### `ThinkingIndicator.xaml` / `ThinkingIndicator.xaml.cs`
**Purpose**: Visual indicator for Claude's extended thinking process

**Features**:
- Displays thinking content separately from regular text
- Styled with distinct background color
- Italic font style
- Collapsible when empty

### Services/ - Business Logic Services

#### `PythonBridge.cs`
**Purpose**: HTTP client service for Python backend communication

**Key Responsibilities**:
- Start and manage Python HTTP server process
- Health check polling
- HTTP request/response handling
- JSON serialization/deserialization
- Path resolution (backend directory, Python executable)
- Error handling and retry logic

**Key Methods**:
- `InitializeAsync()`: Start server and initialize backend
- `StartStreamingChatAsync(string message)`: Start streaming chat
- `PollStreamingChunksAsync()`: Get streaming chunks
- `IsStreamingCompleteAsync()`: Check streaming status
- `GetStreamingErrorAsync()`: Get error message
- `ClearHistoryAsync()`: Clear conversation history
- `Shutdown()`: Cleanup and kill Python process

**Path Resolution**:
- `FindBackendDirectory()`: Locates backend folder (searches up to 6 levels)
- `FindPythonExecutable()`: Finds Python installation
- `ValidatePythonExecutable()`: Validates Python works (not Store alias)

### Models/ - Data Models

#### `Message.cs`
**Purpose**: Represents a chat message

**Properties**:
- `Role`: `MessageRole` enum (User/Assistant)
- `Content`: Message text content
- `Thinking`: Extended thinking content
- `IsStreaming`: Streaming state flag

#### `StreamChunk.cs`
**Purpose**: Represents a streaming chunk from the API

**Properties**:
- `Type`: Chunk type (thinking/text/error/block_start/block_stop/message_stop)
- `Text`: Chunk text content
- `BlockType`: Content block type (for block_start chunks)
- `Message`: Error message (for error chunks)

### Assets/ - Icons and Resources

#### `app-icon.ico`
**Purpose**: Application icon in ICO format (for Windows taskbar)

**Generation**: Created by `create-ico.ps1` script from PNG

#### `app-icon.png`
**Purpose**: Application icon in PNG format

**Generation**: Created by `create-icon.ps1` script

#### `chat-icon.svg`
**Purpose**: SVG source design for application icon

**Design**: Blue circular background with white chat balloon

#### `create-icon.ps1`
**Purpose**: PowerShell script to generate PNG icon from design

**Uses**: `System.Drawing` classes to create 256x256 PNG

#### `create-ico.ps1`
**Purpose**: PowerShell script to generate ICO file from PNG

**Uses**: Manual ICO file format creation

#### `convert-icon.ps1`
**Purpose**: Alternative icon conversion script (if needed)

#### `README-ICON.md`
**Purpose**: Icon creation instructions

### Styles/ - XAML Styles and Themes

#### `Colors.xaml`
**Purpose**: Color theme definitions

#### `Styles.xaml`
**Purpose**: Application-wide styles

**Key Styles**:
- `AIMessageTextBrush`: White `SolidColorBrush` for AI message text
- Default style for `MarkdownTextBlock`: Sets `Foreground` to white and `Background` to transparent, preventing theme overrides

### Properties/ - Application Properties

#### `launchSettings.json`
**Purpose**: Launch configuration for Visual Studio

### Root Files

#### `App.xaml` / `App.xaml.cs`
**Purpose**: Application entry point

**Responsibilities**:
- Application initialization
- Resource dictionary loading
- Application lifecycle management

#### `MainWindow.xaml` / `MainWindow.xaml.cs`
**Purpose**: Main application window

**Responsibilities**:
- Window initialization
- Title bar customization (dark theme)
- Application icon setting
- Window lifecycle management

**Key Methods**:
- `CustomizeTitleBar()`: Sets title bar colors to match current theme (dark/light)
- `UISettings_ColorValuesChanged()`: Event handler that updates title bar when system theme changes
- `SetWindowIcon()`: Sets application icon from Assets folder
- `MainWindow_Closing()`: Ensures cleanup when window closes

#### `App.csproj`
**Purpose**: .NET project configuration file

**Key Settings**:
- Target Framework: `net8.0-windows10.0.19041.0`
- Windows App SDK: Version 1.8.250907003
- Application Icon: `Assets\app-icon.ico`
- NuGet Packages:
  - `Microsoft.WindowsAppSDK`
  - `CommunityToolkit.WinUI.UI.Controls`
  - `CommunityToolkit.WinUI.UI.Animations`
  - `CommunityToolkit.WinUI.UI.Controls.Markdown`

#### `app.manifest`
**Purpose**: Application manifest for Windows

**Contains**: Application metadata, capabilities, dependencies

### Build Outputs

#### `bin/` - Compiled Binaries
- `Debug/` - Debug build output
- `Release/` - Release build output
- `x64/` - x64 platform builds
- `Win32/` - Win32 platform builds

**Contents**:
- `ChatApp.exe` - Main executable
- `ChatApp.dll` - Application DLL
- `Assets/` - Copied asset files
- Dependency DLLs

#### `obj/` - Build Artifacts
- Intermediate build files
- NuGet package cache
- Project assets

## Backend Structure (backend/)

### Core Files

#### `api.py`
**Purpose**: Core API module with Anthropic integration

**Key Functions**:
- `initialize()`: Initialize Anthropic client with API key
- `send_message(user_message)`: Non-streaming message (for testing)
- `start_streaming_chat(user_message)`: Start background streaming thread
- `get_streaming_chunks()`: Dequeue available chunks from queue
- `is_streaming_complete()`: Check if streaming finished
- `get_streaming_error()`: Get error message if streaming failed
- `clear_history()`: Reset conversation history

**Global State**:
- `client`: Anthropic client instance
- `conversation_history`: List of conversation messages
- `chunk_queue`: Thread-safe queue for streaming chunks
- `streaming_complete`: Boolean flag for completion status
- `streaming_error`: Error message string
- `streaming_lock`: Thread lock for state synchronization

**Streaming Pattern**:
- Background worker thread streams from Anthropic API
- Chunks put into thread-safe queue
- Frontend polls queue via HTTP endpoint

#### `http_server.py`
**Purpose**: Flask HTTP server for REST API

**Endpoints**:
- `GET /health`: Health check
- `POST /initialize`: Initialize backend
- `POST /start_streaming_chat`: Start streaming chat
- `GET /poll_streaming_chunks`: Get streaming chunks
- `GET /is_streaming_complete`: Check streaming status
- `GET /get_streaming_error`: Get streaming error
- `POST /clear_history`: Clear conversation history

**Features**:
- CORS enabled for localhost
- JSON request/response handling
- Error handling with HTTP status codes
- Chunk serialization (handles both dict and object chunks)

#### `__init__.py`
**Purpose**: Python package marker (makes backend a package)

### Legacy Files (Unused)

#### `api_server.py`
**Purpose**: Legacy JSON-RPC server (stdin/stdout communication)

**Status**: Replaced by `http_server.py` (HTTP-based approach)

**Note**: Kept for reference, not used in current implementation

### Build and Test Files

#### `build_backend.py`
**Purpose**: PyInstaller script to build standalone executable

**Status**: For future use (not currently used)

#### `test_server.py`
**Purpose**: Test script for HTTP server

**Status**: For development/testing

### Configuration Files

#### `requirements.txt`
**Purpose**: Python runtime dependencies

**Contents**:
```
anthropic>=0.34.0
python-dotenv>=1.0.0
flask>=3.0.0
flask-cors>=4.0.0
```

#### `requirements-build.txt`
**Purpose**: Build-time dependencies (PyInstaller, etc.)

**Status**: For future use

### Environment Configuration

#### `.env` (in project root or backend/)
**Purpose**: Environment variables (gitignored)

**Contents**:
```
ANTHROPIC_API_KEY=sk-ant-...
```

**Loading**: Handled by `python-dotenv` in `api.py`
- Searches `backend/.env` first
- Falls back to project root `.env`
- Falls back to default behavior (current directory and parents)

## Configuration Files

### `.gitignore`
**Purpose**: Git ignore rules

**Ignores**:
- `bin/` - Build outputs
- `obj/` - Build artifacts
- `__pycache__/` - Python bytecode
- `.env` - Environment variables (API keys)
- `*.user` - User-specific files
- Visual Studio files

### `ChatApp.sln`
**Purpose**: Visual Studio solution file

**Contains**: Project references and solution configuration

## Documentation Files

### Core Documentation
- `README.md` - Main project documentation and quick start
- `ARCHITECTURE.md` - System architecture and design decisions
- `DEVELOPMENT.md` - Step-by-step development process
- `PROJECT_MAP.md` - This file - project structure map

### Reference Documentation
- `PROJECT_REQUIREMENTS.md` - Original project requirements
- `ANTHROPIC_API_REFERENCE.md` - Anthropic API reference
- `BLOCKERS_AND_SOLUTIONS.md` - Development blockers and solutions
- `TIME_ESTIMATION.md` - Time estimation documentation
- `EVALUATION_RUBRIC.md` - Evaluation criteria
- `QUICKSTART_CHECKLIST.md` - Quick start checklist

### Process Documentation
- `GIT_BEST_PRACTICES.md` - Git best practices
- `GOOGLE_SLIDES_INSTRUCTIONS.md` - Presentation instructions
- `INSTALLER_DOCUMENTATION_TEMPLATE.md` - Installer docs template
- `presentation_outline.md` - Presentation outline

## File Size and Complexity

### Largest Files (by lines of code)
1. `App/Pages/ChatPage.xaml.cs` - ~1266 lines (Main UI logic, markdown rendering, theme fixes)
2. `App/Services/PythonBridge.cs` - ~609 lines (HTTP client service)
3. `backend/api.py` - ~232 lines (Core API logic)
4. `backend/http_server.py` - ~119 lines (Flask server)
5. `App/MainWindow.xaml.cs` - ~134 lines (Window management, theme handling)

### Most Complex Components
1. **PythonBridge.cs**: Path resolution, process management, HTTP communication
2. **ChatPage.xaml.cs**: Streaming UI updates, message rendering, error handling, theme-aware color management, visual tree traversal
3. **api.py**: Streaming architecture, queue management, Anthropic integration
4. **MainWindow.xaml.cs**: Theme change detection, title bar customization

## Key File Relationships

### Frontend → Backend Communication
```
ChatPage.xaml.cs
  → PythonBridge.cs
    → HttpClient (HTTP requests)
      → http_server.py (Flask endpoints)
        → api.py (business logic)
          → Anthropic API
```

### Data Flow
```
User Input (ChatPage)
  → PythonBridge.StartStreamingChatAsync()
    → HTTP POST /start_streaming_chat
      → api.start_streaming_chat()
        → Background thread streams to queue
          → Polling loop (PollStreamingChunksAsync)
            → HTTP GET /poll_streaming_chunks
              → api.get_streaming_chunks()
                → Dequeue chunks
                  → Return to C#
                    → Update UI via DispatcherQueue
```

### Model Usage
```
Message (Model)
  → Used by ChatPage for message display
  → Contains Role, Content, Thinking, IsStreaming

StreamChunk (Model)
  → Used by PythonBridge for chunk deserialization
  → Contains Type, Text, BlockType, Message
```

## Build Artifacts

### C# Build Output (`App/bin/x64/Debug/net8.0-windows10.0.19041.0/`)
- `ChatApp.exe` - Main executable
- `ChatApp.dll` - Application DLL
- `*.dll` - Dependency DLLs (Windows App SDK, CommunityToolkit, etc.)
- `Assets/app-icon.ico` - Copied icon file
- `Assets/app-icon.png` - Copied PNG icon

### Python Runtime
- Python 3.8-3.14+ must be installed separately
- Backend runs as separate process
- HTTP server on `http://localhost:8765`

## Development Workflow

### File Modification Order (Typical)
1. **Backend Changes**: Modify `api.py` or `http_server.py`
2. **Frontend Service**: Update `PythonBridge.cs` if API contract changes
3. **UI Logic**: Update `ChatPage.xaml.cs` for UI changes
4. **UI Design**: Update `ChatPage.xaml` for layout changes
5. **Models**: Update `Message.cs` or `StreamChunk.cs` if data structure changes

### Testing Workflow
1. Start Python server manually (optional): `python backend/http_server.py`
2. Run C# application: Visual Studio F5 or `dotnet run`
3. Python server starts automatically if not running
4. Test message sending and streaming
5. Check debug output in Visual Studio Output window

## Future File Additions

### Recent Additions (Implemented)
- `installer/output/ChatAppSetup.exe` - Windows installer executable (Inno Setup)
- `installer/build_installer.ps1` - Automated installer build script
- Theme-aware title bar customization with system theme change detection
- Default `MarkdownTextBlock` style in `Styles.xaml` for consistent theming
- Periodic timer system for maintaining correct colors during dynamic content updates

### Planned (Not Yet Implemented)
- `App/Pages/SettingsPage.xaml` - Settings UI
- `App/Services/SettingsService.cs` - Settings management
- `backend/database.py` - Conversation persistence
- `App/Models/Conversation.cs` - Conversation model

### Potential Enhancements
- `App/Controls/CodeBlock.xaml` - Syntax-highlighted code blocks
- `App/Services/ThemeService.cs` - Theme management
- `backend/auth.py` - Authentication (if needed)
- `backend/config.py` - Configuration management
