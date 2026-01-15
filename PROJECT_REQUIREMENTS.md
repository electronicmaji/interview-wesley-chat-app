# Project Requirements Specification

## Overview

Build a Windows desktop chat application using **WinUI 3 (C#/.NET 8)** frontend with a **Python backend** bridged via **Python.NET**. The application communicates with the Anthropic Claude API, featuring real-time streaming and extended thinking display.

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                    WinUI 3 Frontend (C#)                    │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐  │
│  │  ChatPage   │  │  MainWindow │  │     Services/       │  │
│  │   (XAML)    │  │   (XAML)    │  │   PythonBridge.cs   │  │
│  └─────────────┘  └─────────────┘  └──────────┬──────────┘  │
└───────────────────────────────────────────────┼─────────────┘
                                                │
                        Python.NET (pythonnet)  │
                                                │
┌───────────────────────────────────────────────┼─────────────┐
│                    Python Backend             │             │
│  ┌─────────────────────────────────────────────────────┐    │
│  │                     api.py                          │    │
│  │   - send_message(text) -> str                       │    │
│  │   - start_streaming_chat(text)                      │    │
│  │   - get_streaming_chunks() -> list                  │    │
│  └─────────────────────────────────────────────────────┘    │
│                          │                                   │
│  ┌─────────────────────────────────────────────────────┐    │
│  │              Anthropic Python SDK                   │    │
│  │        (streaming, extended thinking)               │    │
│  └─────────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────────┘
```

---

## Functional Requirements

### FR-1: Chat Interface (WinUI 3 / C#)

#### FR-1.1: Message Input
- Text input field for user messages (TextBox)
- Support for multi-line input (Shift+Enter for new line recommended)
- Send button to submit messages
- Enter key should send the message (use PreviewKeyDown, not KeyDown)
- Clear input after sending

#### FR-1.2: Message Display
- Display user messages clearly distinguished from AI responses
- User messages should appear immediately after sending
- AI responses should stream in real-time (character by character or chunk by chunk)
- Proper visual separation between messages
- Auto-scroll to latest message (ScrollViewer)

#### FR-1.3: Conversation Flow
- Support for multi-turn conversations
- Context should be maintained within a session
- Clear visual indication of who said what (user vs AI)

### FR-2: Python Backend

#### FR-2.1: API Module (api.py)
- Expose functions that C# can call via Python.NET
- Handle Anthropic API authentication
- Implement both blocking and streaming methods

#### FR-2.2: Required Functions
```python
# Basic (non-streaming) - for initial testing
def send_message(user_message: str) -> str:
    """Send message and return complete response"""
    pass

# Streaming - main implementation
def start_streaming_chat(user_message: str) -> bool:
    """Start streaming in background thread, return success"""
    pass

def get_streaming_chunks() -> list:
    """Return available chunks from queue (non-blocking)"""
    pass

def is_streaming_complete() -> bool:
    """Check if streaming has finished"""
    pass
```

#### FR-2.3: Streaming Implementation
- Use the Anthropic Python SDK's streaming capability
- Run streaming in a background thread
- Push chunks to a thread-safe queue
- Handle both thinking and text content blocks

### FR-3: Python.NET Bridge (C# PythonBridge.cs)

#### FR-3.1: Python Initialization
- Initialize Python runtime
- Set up Python path to find backend module
- Load the api module

#### FR-3.2: Bridge Methods
```csharp
public class PythonBridge
{
    // Initialize Python runtime
    public void Initialize();

    // Non-streaming (for testing)
    public string SendMessage(string message);

    // Streaming
    public bool StartStreamingChat(string message);
    public List<StreamChunk> PollStreamingChunks();
    public bool IsStreamingComplete();
}
```

#### FR-3.3: GIL Handling
- Acquire GIL before any Python calls: `using (Py.GIL())`
- Release GIL promptly to avoid blocking
- Don't hold GIL while waiting/sleeping

### FR-4: Anthropic API Integration (Python)

#### FR-4.1: Streaming Responses
- Use `client.messages.stream()`
- Display text as it arrives (not waiting for complete response)
- Handle stream completion gracefully

#### FR-4.2: Extended Thinking
- Enable extended thinking in API requests
- Display the thinking process to the user
- Visually distinguish thinking from final response
- Thinking should also stream in real-time

### FR-5: Error Handling

#### FR-5.1: API Errors (Python)
- Handle rate limiting gracefully
- Handle network connectivity issues
- Handle invalid API key scenarios
- Return error information to C#

#### FR-5.2: Bridge Errors (C#)
- Handle Python exceptions
- Handle GIL timeout scenarios
- Display user-friendly error messages

#### FR-5.3: Input Validation
- Handle empty messages appropriately
- Handle extremely long messages
- Prevent double-submission while processing

---

## Non-Functional Requirements

### NFR-1: User Interface (WinUI 3)

#### NFR-1.1: Visual Design
- Clean, modern interface
- Professional appearance (similar to ChatGPT, Claude.ai)
- Consistent spacing and alignment
- Readable fonts and appropriate sizes

#### NFR-1.2: Responsiveness
- Window should be resizable
- Layout should adapt to window size
- **No UI freezing during API calls** (critical!)
- Smooth scrolling

#### NFR-1.3: Threading
- All Python calls must be on background threads
- Use `DispatcherQueue.TryEnqueue()` for UI updates
- Capture dispatcher before entering `Task.Run()`

### NFR-2: Performance

#### NFR-2.1: Responsiveness
- UI should remain responsive during streaming
- No noticeable lag when typing
- Smooth streaming display (no stuttering)

#### NFR-2.2: GIL Management
- Minimize time holding the GIL
- Poll at reasonable intervals (100-500ms)
- Release GIL between polls

### NFR-3: Code Quality

#### NFR-3.1: C# Code
- Follow C# naming conventions (PascalCase public, camelCase local)
- Async/await for all I/O operations
- Proper disposal of resources

#### NFR-3.2: Python Code
- Follow PEP 8 style guide
- Type hints for public functions
- Thread-safe queue usage

#### NFR-3.3: Both Languages
- Logical file/folder organization
- Separation of concerns
- No hardcoded values (use constants/config)
- Error handling throughout

---

## Technical Specifications

### Required Dependencies

#### C# (.NET 8)
```xml
<PackageReference Include="Microsoft.WindowsAppSDK" Version="1.4.x" />
<PackageReference Include="pythonnet" Version="3.0.5" />
```

#### Python 3.12
```
anthropic>=0.25.0
python-dotenv>=1.0.0
```

### API Details

**Endpoint**: `https://api.anthropic.com/v1/messages`

**Request Body (Streaming with Thinking)**:
```json
{
  "model": "claude-sonnet-4-20250514",
  "max_tokens": 16000,
  "thinking": {
    "type": "enabled",
    "budget_tokens": 10000
  },
  "stream": true,
  "messages": [
    {
      "role": "user",
      "content": "Your message here"
    }
  ]
}
```

**Streaming Events to Handle**:
- `content_block_start` - Start of a content block (thinking or text)
- `content_block_delta` - Incremental content (the streaming part!)
- `content_block_stop` - End of a content block
- `message_stop` - End of response

---

## Sample Implementation Patterns

### Python: Streaming with Queue

```python
import threading
from queue import Queue
from anthropic import Anthropic

client = Anthropic()
chunk_queue = Queue()
streaming_complete = False

def start_streaming_chat(user_message: str) -> bool:
    global streaming_complete
    streaming_complete = False

    def stream_worker():
        global streaming_complete
        try:
            with client.messages.stream(
                model="claude-sonnet-4-20250514",
                max_tokens=16000,
                thinking={"type": "enabled", "budget_tokens": 10000},
                messages=[{"role": "user", "content": user_message}]
            ) as stream:
                for event in stream:
                    if event.type == "content_block_start":
                        chunk_queue.put({
                            "type": "block_start",
                            "block_type": event.content_block.type
                        })
                    elif event.type == "content_block_delta":
                        if hasattr(event.delta, "thinking"):
                            chunk_queue.put({
                                "type": "thinking",
                                "text": event.delta.thinking
                            })
                        elif hasattr(event.delta, "text"):
                            chunk_queue.put({
                                "type": "text",
                                "text": event.delta.text
                            })
        except Exception as e:
            chunk_queue.put({"type": "error", "message": str(e)})
        finally:
            streaming_complete = True

    thread = threading.Thread(target=stream_worker)
    thread.start()
    return True

def get_streaming_chunks() -> list:
    chunks = []
    while not chunk_queue.empty():
        try:
            chunks.append(chunk_queue.get_nowait())
        except:
            break
    return chunks

def is_streaming_complete() -> bool:
    return streaming_complete
```

### C#: Polling Pattern

```csharp
public async Task StreamChatAsync(string message)
{
    var dispatcher = DispatcherQueue; // Capture on UI thread

    await Task.Run(async () =>
    {
        using (Py.GIL())
        {
            dynamic api = Py.Import("backend.api");
            api.start_streaming_chat(message);
        }

        while (true)
        {
            List<dynamic> chunks;
            bool complete;

            using (Py.GIL())
            {
                dynamic api = Py.Import("backend.api");
                chunks = new List<dynamic>(api.get_streaming_chunks());
                complete = api.is_streaming_complete();
            }

            foreach (var chunk in chunks)
            {
                string type = chunk["type"].ToString();
                if (type == "text" || type == "thinking")
                {
                    string text = chunk["text"].ToString();
                    dispatcher.TryEnqueue(() => AppendText(text, type));
                }
            }

            if (complete && chunks.Count == 0)
                break;

            await Task.Delay(100); // Poll interval
        }
    });
}
```

---

## UI Mockup (Conceptual)

```
┌──────────────────────────────────────────────────────────────┐
│  AI Chat Assistant                                    [_][X] │
├──────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌────────────────────────────────────────────────────────┐  │
│  │ You                                                    │  │
│  │ How does photosynthesis work?                          │  │
│  └────────────────────────────────────────────────────────┘  │
│                                                              │
│  ┌────────────────────────────────────────────────────────┐  │
│  │ Claude                                                 │  │
│  │ ┌──────────────────────────────────────────────────┐   │  │
│  │ │ 💭 Thinking...                                   │   │  │
│  │ │ Let me explain photosynthesis step by step...    │   │  │
│  │ └──────────────────────────────────────────────────┘   │  │
│  │                                                        │  │
│  │ Photosynthesis is the process by which plants         │  │
│  │ convert sunlight into energy...                       │  │
│  │ [streaming text appears here...]                      │  │
│  └────────────────────────────────────────────────────────┘  │
│                                                              │
├──────────────────────────────────────────────────────────────┤
│  ┌────────────────────────────────────────────────┐  [Send]  │
│  │ Type your message...                           │          │
│  └────────────────────────────────────────────────┘          │
└──────────────────────────────────────────────────────────────┘
```

---

## Acceptance Criteria

### Minimum Viable Product (MVP)
- [ ] WinUI 3 application launches without errors
- [ ] User can type a message
- [ ] Python.NET bridge initializes successfully
- [ ] Message is sent to Claude API via Python backend
- [ ] Response is displayed
- [ ] **Streaming works** (text appears progressively)
- [ ] **Thinking is displayed**
- [ ] UI remains responsive during streaming
- [ ] Basic error handling exists
- [ ] README with setup instructions

### Full Submission
- [ ] All MVP criteria met
- [ ] UI is polished and professional
- [ ] Conversation history works within session
- [ ] Edge cases handled
- [ ] Code is clean and well-organized (both C# and Python)
- [ ] All documentation complete

---

## Out of Scope (Don't worry about these)

- User authentication/login
- Persistent storage across sessions (nice to have, not required)
- Multiple conversation threads
- File uploads/attachments
- Voice input/output
- Cross-platform support

---

## Advanced Bonus: Windows Installer

**This is optional but highly valued.** If you have time after completing the core requirements, consider creating a distributable installer.

### The Challenge

Create a Windows installer that:
1. Installs your application on any Windows 10/11 machine
2. **Does NOT expose the Python source code** (critical!)
3. Works without requiring Python to be pre-installed
4. Bundles all dependencies

### Why This Matters

In production, we can't ship raw `.py` files to customers - they contain proprietary logic and API keys could be extracted. You need to think about:
- How to compile/obfuscate Python code
- How to bundle the Python runtime
- How to package everything into a single installer

### Approaches to Consider

#### Option 1: Compile Python to Executable
```bash
# PyInstaller (easier but less protection)
pip install pyinstaller
pyinstaller --onefile --key=YOUR_SECRET_KEY backend/api.py

# Nuitka (compiles to C - better protection)
pip install nuitka
nuitka --standalone --onefile backend/api.py
```

#### Option 2: Package Everything
1. Compile Python backend with PyInstaller/Nuitka
2. Build C# app with compiled Python bundled
3. Create installer with WiX/Inno Setup/MSIX

### Deliverables (If Attempted)

1. **Working Installer**: `.msi` or `.exe` that installs the app
2. **INSTALLER_DOCUMENTATION.md**: Document your entire process:
   - Tools used and why
   - Step-by-step build process
   - How Python code is protected
   - How to reproduce the build
   - Any limitations or known issues
3. **Test on Clean Machine**: Verify it works without Python installed

### Evaluation

| Criteria | Points |
|----------|--------|
| Working installer | +3 |
| Python code protected (not plain .py) | +3 |
| Works on clean Windows (no Python) | +2 |
| Documentation of process | +2 |
| **Total** | **+10** |

### Hints

- Start with PyInstaller - it's the easiest
- Use `--onefile` to bundle everything
- Test on a VM or clean machine before submitting
- The C# side can use `Process.Start()` to launch a compiled Python exe instead of Python.NET (simpler for distribution)
- Alternatively, embed the compiled Python in your WinUI app's resources

**Don't sacrifice core functionality for this bonus** - only attempt if you've completed the main requirements.

---

## Hints and Tips

### Getting Python.NET Working
1. Install Python 3.12 from python.org (not Microsoft Store)
2. Install pythonnet: `pip install pythonnet`
3. In C#, set `Runtime.PythonDLL` path before initializing
4. Add your backend folder to Python path

### Common Python.NET Issues
- **DLL not found**: Set `Runtime.PythonDLL = @"C:\...\python312.dll"`
- **Module not found**: Add backend path to `sys.path`
- **GIL deadlock**: Don't call Python from UI thread

### Getting Streaming to Work
1. Start without streaming - just get a basic request/response working
2. Then implement the queue-based streaming in Python
3. Then implement polling in C#
4. Watch for GIL contention!

### Displaying Thinking
1. Thinking comes as a separate content block (type: "thinking")
2. It streams before the main response
3. Consider collapsible UI or different styling

### Common Pitfalls
- **UI freezes**: Python call on UI thread - move to `Task.Run()`
- **Nothing appears**: Forgetting to dispatch to UI thread
- **GIL deadlock**: Holding GIL while sleeping/waiting
- **Module not found**: Python path not set correctly

---

## Resources

- **WinUI 3**: https://learn.microsoft.com/en-us/windows/apps/winui/winui3/
- **Python.NET**: https://pythonnet.github.io/
- **Anthropic API**: https://docs.anthropic.com/
- **Anthropic Python SDK**: https://github.com/anthropics/anthropic-sdk-python
