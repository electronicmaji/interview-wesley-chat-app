# System Architecture - Beta 1.0

## Overview

This document describes the architecture of the ChatGPT clone desktop application, built with WinUI 3 frontend and Python backend, communicating via HTTP REST API.

## System Architecture

```mermaid
graph TB
    subgraph Frontend["WinUI 3 Frontend (C#/.NET 8)"]
        ChatPage["ChatPage.xaml<br/>UI Layer"]
        MainWindow["MainWindow.xaml<br/>Window Management"]
        PythonBridge["PythonBridge.cs<br/>HTTP Client Service"]
    end
    
    subgraph Communication["HTTP Communication Layer"]
        HttpClient["HttpClient<br/>C# HTTP Client"]
        FlaskServer["Flask HTTP Server<br/>Python"]
    end
    
    subgraph Backend["Python Backend"]
        HttpServer["http_server.py<br/>REST API Endpoints"]
        ApiModule["api.py<br/>Business Logic"]
        Queue["Thread-Safe Queue<br/>Streaming Chunks"]
    end
    
    subgraph External["External Services"]
        AnthropicAPI["Anthropic Claude API<br/>AI Service"]
    end
    
    ChatPage -->|Uses| PythonBridge
    PythonBridge -->|HTTP Requests| HttpClient
    HttpClient -->|REST API| FlaskServer
    FlaskServer -->|Calls| HttpServer
    HttpServer -->|Imports| ApiModule
    ApiModule -->|Streams to| Queue
    ApiModule -->|API Calls| AnthropicAPI
    Queue -->|Polled by| HttpServer
    HttpServer -->|Returns JSON| FlaskServer
    FlaskServer -->|JSON Response| HttpClient
    HttpClient -->|Updates UI| ChatPage
```

## Data Flow

### Message Sending Flow

```mermaid
sequenceDiagram
    participant User
    participant ChatPage
    participant PythonBridge
    participant HttpClient
    participant FlaskServer
    participant ApiModule
    participant AnthropicAPI
    
    User->>ChatPage: Types message & clicks Send
    ChatPage->>PythonBridge: StartStreamingChatAsync(message)
    PythonBridge->>HttpClient: POST /start_streaming_chat
    HttpClient->>FlaskServer: HTTP POST with JSON body
    FlaskServer->>ApiModule: start_streaming_chat(message)
    ApiModule->>AnthropicAPI: Start streaming request
    AnthropicAPI-->>ApiModule: Stream events
    ApiModule->>ApiModule: Queue chunks (thinking/text)
    ApiModule-->>FlaskServer: Return success
    FlaskServer-->>HttpClient: JSON response
    HttpClient-->>PythonBridge: Success
    PythonBridge-->>ChatPage: Return
    
    loop Polling Loop
        ChatPage->>PythonBridge: PollStreamingChunksAsync()
        PythonBridge->>HttpClient: GET /poll_streaming_chunks
        HttpClient->>FlaskServer: HTTP GET
        FlaskServer->>ApiModule: get_streaming_chunks()
        ApiModule->>ApiModule: Dequeue chunks from queue
        ApiModule-->>FlaskServer: Return chunk list
        FlaskServer-->>HttpClient: JSON array of chunks
        HttpClient-->>PythonBridge: List<StreamChunk>
        PythonBridge-->>ChatPage: Chunks
        ChatPage->>ChatPage: Update UI via DispatcherQueue
    end
    
    ChatPage->>PythonBridge: IsStreamingCompleteAsync()
    PythonBridge->>HttpClient: GET /is_streaming_complete
    HttpClient->>FlaskServer: HTTP GET
    FlaskServer->>ApiModule: is_streaming_complete()
    ApiModule-->>FlaskServer: Boolean result
    FlaskServer-->>HttpClient: JSON response
    HttpClient-->>PythonBridge: Complete status
    PythonBridge-->>ChatPage: Streaming complete
```

## Component Architecture

### Frontend Components

#### ChatPage (`App/Pages/ChatPage.xaml` / `ChatPage.xaml.cs`)
- **Purpose**: Main chat interface UI
- **Responsibilities**:
  - Display messages (user and assistant)
  - Handle user input (TextBox with Enter/Shift+Enter support)
  - Manage streaming UI updates
  - Auto-scroll to latest message
  - Error display and handling
- **Key Features**:
  - Markdown rendering for AI responses (using CommunityToolkit MarkdownTextBlock)
  - Thinking indicator display
  - Loading states
  - Thread-safe UI updates via `DispatcherQueue`

#### MainWindow (`App/MainWindow.xaml` / `MainWindow.xaml.cs`)
- **Purpose**: Application window management
- **Responsibilities**:
  - Window initialization
  - Title bar customization (dark theme matching body)
  - Application icon setting
  - Window lifecycle management

#### PythonBridge (`App/Services/PythonBridge.cs`)
- **Purpose**: HTTP client service for backend communication
- **Responsibilities**:
  - Start Python HTTP server process
  - Health check polling
  - HTTP request/response handling
  - JSON serialization/deserialization
  - Error handling and retry logic
  - Process lifecycle management
- **Key Methods**:
  - `InitializeAsync()`: Start server and initialize backend
  - `StartStreamingChatAsync(string message)`: Start streaming chat
  - `PollStreamingChunksAsync()`: Get streaming chunks
  - `IsStreamingCompleteAsync()`: Check streaming status
  - `ClearHistoryAsync()`: Clear conversation history

#### Message Models (`App/Models/`)
- **Message.cs**: Represents a chat message (user or assistant)
  - `Role`: MessageRole enum (User/Assistant)
  - `Content`: Message text content
  - `Thinking`: Extended thinking content
  - `IsStreaming`: Streaming state flag
- **StreamChunk.cs**: Represents a streaming chunk
  - `Type`: Chunk type (thinking/text/error)
  - `Text`: Chunk text content
  - `BlockType`: Content block type
  - `Message`: Error message (if type is error)

### Backend Components

#### HTTP Server (`backend/http_server.py`)
- **Purpose**: Flask-based REST API server
- **Responsibilities**:
  - Expose REST endpoints for C# frontend
  - Handle CORS for localhost communication
  - JSON request/response handling
  - Error handling and status codes
  - Route requests to api.py functions
- **Endpoints**:
  - `GET /health`: Health check endpoint
  - `POST /initialize`: Initialize backend with API key
  - `POST /start_streaming_chat`: Start streaming chat
  - `GET /poll_streaming_chunks`: Get available chunks
  - `GET /is_streaming_complete`: Check streaming status
  - `GET /get_streaming_error`: Get streaming error if any
  - `POST /clear_history`: Clear conversation history

#### API Module (`backend/api.py`)
- **Purpose**: Core business logic and Anthropic API integration
- **Responsibilities**:
  - Initialize Anthropic client with API key
  - Manage conversation history
  - Handle streaming from Anthropic API
  - Queue streaming chunks (thread-safe)
  - Handle extended thinking blocks
  - Error handling and recovery
- **Key Functions**:
  - `initialize()`: Initialize client and load API key
  - `start_streaming_chat(message)`: Start background streaming thread
  - `get_streaming_chunks()`: Dequeue available chunks
  - `is_streaming_complete()`: Check if streaming finished
  - `get_streaming_error()`: Get error message if streaming failed
  - `clear_history()`: Reset conversation history

## Design Decisions

### Why HTTP Instead of Python.NET?

**Initial Approach**: Python.NET (pythonnet) was attempted but abandoned due to:
1. **GIL (Global Interpreter Lock) Issues**: Python.NET requires careful GIL management, leading to deadlocks and UI freezes
2. **Python Version Compatibility**: pythonnet had compatibility issues with Python 3.13+ (missing symbols like `_PyThreadState_UncheckedGet`)
3. **Process Isolation**: HTTP approach provides better isolation - if Python crashes, C# can handle it gracefully
4. **Debugging**: HTTP endpoints are easier to debug (can test with curl/Postman)
5. **Flexibility**: HTTP allows for future scaling (could move Python to separate machine)

**Final Solution**: HTTP REST API using Flask (Python) and HttpClient (C#)

### Why Flask for HTTP Server?

- **Lightweight**: Minimal dependencies, fast startup
- **Simple**: Easy to understand and maintain
- **CORS Support**: Flask-CORS handles cross-origin requests easily
- **JSON Handling**: Built-in JSON support
- **Development**: Easy to debug and test

### Streaming Architecture: Queue-Based Polling

**Pattern**: Producer-Consumer with Thread-Safe Queue

1. **Producer (Python Background Thread)**:
   - Receives streaming events from Anthropic API
   - Converts events to chunk dictionaries
   - Puts chunks into thread-safe `queue.Queue`

2. **Consumer (C# Polling Loop)**:
   - Polls `/poll_streaming_chunks` endpoint every 100ms
   - Python dequeues chunks and returns them
   - C# updates UI via `DispatcherQueue.TryEnqueue()`

**Why This Approach?**
- Avoids GIL contention (Python thread doesn't block C#)
- Simple to implement and debug
- Reliable (no callback complexity)
- UI remains responsive (polling is async)

### Error Handling Strategy

**Frontend (C#)**:
- Try-catch blocks around all async operations
- User-friendly error messages displayed in UI
- Graceful degradation (disable send button on errors)
- Debug logging via `System.Diagnostics.Debug.WriteLine`

**Backend (Python)**:
- Exception handling in all API functions
- HTTP status codes (400, 500) for errors
- Error messages in JSON responses
- Traceback logging for debugging

**Communication**:
- HTTP status codes indicate success/failure
- JSON error objects with descriptive messages
- Timeout handling (10s for server startup, 30s for requests)

## Technology Stack

### Frontend
- **Framework**: WinUI 3 (Windows App SDK 1.8)
- **Language**: C# (.NET 8)
- **UI Library**: CommunityToolkit.WinUI.UI.Controls (MarkdownTextBlock)
- **HTTP Client**: System.Net.Http.HttpClient
- **JSON**: System.Text.Json

### Backend
- **Language**: Python 3.8-3.14+
- **Web Framework**: Flask 3.0+
- **CORS**: Flask-CORS 4.0+
- **API Client**: Anthropic Python SDK
- **Environment**: python-dotenv

### Communication
- **Protocol**: HTTP/1.1
- **Format**: JSON
- **Port**: 8765 (localhost)
- **CORS**: Enabled for localhost

## API Contract

### Base URL
```
http://localhost:8765
```

### Endpoints

#### GET /health
Health check endpoint to verify server is running.

**Response**:
```json
{
  "status": "ok"
}
```

#### POST /initialize
Initialize the backend with API key from `.env` file.

**Request**: None (empty body)

**Response**:
```json
{
  "result": true
}
```

**Error Response** (400):
```json
{
  "error": "Failed to initialize. Check that ANTHROPIC_API_KEY is set in .env file in the backend directory."
}
```

#### POST /start_streaming_chat
Start streaming chat with a user message.

**Request**:
```json
{
  "message": "Hello, how are you?"
}
```

**Response**:
```json
{
  "result": true
}
```

**Error Response** (400):
```json
{
  "error": "Message is required"
}
```

#### GET /poll_streaming_chunks
Get available streaming chunks from the queue.

**Response**:
```json
{
  "result": [
    {
      "type": "thinking",
      "text": "Let me think about this..."
    },
    {
      "type": "text",
      "text": "Hello! I'm doing well, thank you."
    }
  ]
}
```

**Chunk Types**:
- `"thinking"`: Extended thinking content
- `"text"`: Regular text content
- `"block_start"`: Content block started (with `block_type`)
- `"block_stop"`: Content block stopped
- `"message_stop"`: Message streaming complete
- `"error"`: Error occurred (with `message`)

#### GET /is_streaming_complete
Check if streaming has completed.

**Response**:
```json
{
  "result": true
}
```

#### GET /get_streaming_error
Get error message if streaming failed.

**Response**:
```json
{
  "result": "Error message here or empty string"
}
```

#### POST /clear_history
Clear conversation history.

**Request**: None (empty body)

**Response**:
```json
{
  "result": true
}
```

## Threading Model

### Frontend Threading
- **UI Thread**: All UI updates must be on UI thread
- **Background Threads**: HTTP requests run on thread pool
- **DispatcherQueue**: Used to marshal updates from background to UI thread
- **Pattern**: `DispatcherQueue.TryEnqueue(() => { /* UI update */ })`

### Backend Threading
- **Main Thread**: Flask server runs on main thread
- **Background Thread**: Streaming worker thread handles Anthropic API
- **Queue**: Thread-safe `queue.Queue` for chunk communication
- **Lock**: `threading.Lock` for streaming state synchronization

## Security Considerations

1. **API Key**: Stored in `.env` file (gitignored), loaded at runtime
2. **Localhost Only**: HTTP server binds to `127.0.0.1` (localhost only)
3. **CORS**: Enabled only for localhost communication
4. **No Authentication**: Not needed for local desktop app
5. **Process Isolation**: Python process runs separately, crashes don't affect C# app

## Performance Characteristics

- **Polling Interval**: 100ms (balance between responsiveness and CPU usage)
- **Server Startup**: ~1-2 seconds (Python process + Flask initialization)
- **Streaming Latency**: Near real-time (depends on Anthropic API response time)
- **Memory**: Minimal overhead (queue-based approach, no large buffers)
- **CPU**: Low usage (polling is lightweight, most work is I/O)

## Future Architecture Considerations

1. **WebSocket Support**: Could replace polling with WebSocket for lower latency
2. **Separate Process**: Could package Python as separate executable
3. **Multiple Conversations**: Add conversation management
4. **Persistence**: Add database for conversation history
5. **Authentication**: Add user authentication if needed
6. **Distributed**: Could move Python backend to separate server
