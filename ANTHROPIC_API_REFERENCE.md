# Anthropic API Quick Reference (Python Backend)

## Overview

This guide will help you get started with the Anthropic Claude API using **Python** as your backend. Since the architecture requires a Python backend bridged to a C# frontend via Python.NET, all API calls should be made from Python.

For full documentation, visit: https://docs.anthropic.com/

---

## Authentication

### API Key
Your API key will be provided separately. **Never commit it to Git!**

### Using Environment Variables

**Create a `.env` file in your project root**:
```
ANTHROPIC_API_KEY=sk-ant-xxxxx
```

**Load it in Python**:
```python
from dotenv import load_dotenv
import os

load_dotenv()  # Load from .env file
api_key = os.getenv("ANTHROPIC_API_KEY")
```

**Or use system environment variable** (Windows PowerShell):
```powershell
$env:ANTHROPIC_API_KEY = "sk-ant-xxxxx"
```

---

## Installation

```bash
pip install anthropic python-dotenv
```

---

## Basic API Call (Non-Streaming)

Start here to test your setup before adding streaming complexity.

```python
from anthropic import Anthropic
from dotenv import load_dotenv

load_dotenv()
client = Anthropic()  # Reads ANTHROPIC_API_KEY from environment

def send_message(user_message: str) -> str:
    """Simple non-streaming message - good for testing"""
    response = client.messages.create(
        model="claude-sonnet-4-20250514",
        max_tokens=1024,
        messages=[
            {"role": "user", "content": user_message}
        ]
    )
    return response.content[0].text

# Test it
if __name__ == "__main__":
    result = send_message("Hello, Claude!")
    print(result)
```

---

## Streaming API Call

This is what you need for real-time text display.

### Simple Streaming (Console)
```python
from anthropic import Anthropic

client = Anthropic()

def stream_message(user_message: str):
    """Stream response to console"""
    with client.messages.stream(
        model="claude-sonnet-4-20250514",
        max_tokens=1024,
        messages=[{"role": "user", "content": user_message}]
    ) as stream:
        for text in stream.text_stream:
            print(text, end="", flush=True)
    print()  # Newline at end
```

### Queue-Based Streaming (For Python.NET Bridge)

This is the pattern you'll need for the C# bridge:

```python
import threading
from queue import Queue
from anthropic import Anthropic
from dotenv import load_dotenv

load_dotenv()
client = Anthropic()

# Thread-safe queue for passing chunks to C#
chunk_queue = Queue()
streaming_complete = False
streaming_error = None

def start_streaming_chat(user_message: str) -> bool:
    """
    Start streaming in a background thread.
    C# will poll get_streaming_chunks() to receive data.
    """
    global streaming_complete, streaming_error
    streaming_complete = False
    streaming_error = None

    def stream_worker():
        global streaming_complete, streaming_error
        try:
            with client.messages.stream(
                model="claude-sonnet-4-20250514",
                max_tokens=16000,
                thinking={
                    "type": "enabled",
                    "budget_tokens": 10000
                },
                messages=[{"role": "user", "content": user_message}]
            ) as stream:
                current_block_type = None

                for event in stream:
                    if event.type == "content_block_start":
                        current_block_type = event.content_block.type
                        chunk_queue.put({
                            "type": "block_start",
                            "block_type": current_block_type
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

                    elif event.type == "content_block_stop":
                        chunk_queue.put({
                            "type": "block_stop",
                            "block_type": current_block_type
                        })

        except Exception as e:
            streaming_error = str(e)
            chunk_queue.put({
                "type": "error",
                "message": str(e)
            })
        finally:
            streaming_complete = True

    thread = threading.Thread(target=stream_worker, daemon=True)
    thread.start()
    return True

def get_streaming_chunks() -> list:
    """
    Get all available chunks from the queue (non-blocking).
    Call this repeatedly from C# to get streaming data.
    """
    chunks = []
    while not chunk_queue.empty():
        try:
            chunk = chunk_queue.get_nowait()
            chunks.append(chunk)
        except:
            break
    return chunks

def is_streaming_complete() -> bool:
    """Check if streaming has finished"""
    return streaming_complete

def get_streaming_error() -> str:
    """Get error message if streaming failed"""
    return streaming_error or ""
```

---

## Extended Thinking

Extended thinking shows Claude's reasoning process before the final response.

### How It Works
1. Enable thinking with `thinking={"type": "enabled", "budget_tokens": N}`
2. Response contains two content blocks:
   - First: `type="thinking"` - Claude's reasoning (streams first)
   - Second: `type="text"` - The actual response

### Non-Streaming with Thinking
```python
response = client.messages.create(
    model="claude-sonnet-4-20250514",
    max_tokens=16000,
    thinking={
        "type": "enabled",
        "budget_tokens": 10000  # Max tokens for thinking
    },
    messages=[{"role": "user", "content": "What's 15% of 847?"}]
)

# Parse response
for block in response.content:
    if block.type == "thinking":
        print("THINKING:", block.thinking)
    elif block.type == "text":
        print("RESPONSE:", block.text)
```

### Streaming with Thinking
See the queue-based streaming example above - it handles both thinking and text blocks.

---

## Streaming Event Types

When streaming, you'll receive these events:

| Event Type | Description | What to Do |
|------------|-------------|------------|
| `content_block_start` | New content block beginning | Check `content_block.type` for "thinking" or "text" |
| `content_block_delta` | Incremental content | Extract `delta.thinking` or `delta.text` |
| `content_block_stop` | Content block ended | Mark block as complete |
| `message_stop` | Entire message ended | Stop polling |

### Event Flow Example
```
1. content_block_start (type="thinking")
2. content_block_delta (thinking="Let me...")
3. content_block_delta (thinking=" think about...")
4. content_block_stop
5. content_block_start (type="text")
6. content_block_delta (text="The answer...")
7. content_block_delta (text=" is 127.05")
8. content_block_stop
9. message_stop
```

---

## Multi-turn Conversations

Maintain conversation history for context:

```python
class ChatSession:
    def __init__(self):
        self.messages = []
        self.client = Anthropic()

    def send(self, user_message: str) -> str:
        # Add user message to history
        self.messages.append({
            "role": "user",
            "content": user_message
        })

        # Send with full history
        response = self.client.messages.create(
            model="claude-sonnet-4-20250514",
            max_tokens=1024,
            messages=self.messages
        )

        # Add assistant response to history
        assistant_message = response.content[0].text
        self.messages.append({
            "role": "assistant",
            "content": assistant_message
        })

        return assistant_message

# Usage
session = ChatSession()
print(session.send("Hi, I'm Alex"))
print(session.send("What's my name?"))  # Claude remembers!
```

For streaming with history, store messages similarly and pass the full list to the stream call.

---

## Error Handling

```python
from anthropic import Anthropic, APIError, RateLimitError, AuthenticationError

client = Anthropic()

try:
    response = client.messages.create(
        model="claude-sonnet-4-20250514",
        max_tokens=1024,
        messages=[{"role": "user", "content": "Hello"}]
    )
except AuthenticationError:
    print("Invalid API key!")
except RateLimitError:
    print("Rate limited - wait and retry")
except APIError as e:
    print(f"API error: {e.message}")
except Exception as e:
    print(f"Unexpected error: {e}")
```

### Common Error Codes

| Code | Meaning | Solution |
|------|---------|----------|
| 401 | Invalid API key | Check your API key |
| 429 | Rate limited | Wait and retry with backoff |
| 500 | Server error | Retry with backoff |
| 529 | Overloaded | Wait and retry |

---

## Available Models

| Model | Speed | Best For |
|-------|-------|----------|
| `claude-sonnet-4-20250514` | Fast | Most tasks (recommended) |
| `claude-3-5-haiku-20241022` | Fastest | Quick responses, testing |
| `claude-opus-4-20250514` | Slower | Complex reasoning |

**Recommendation**: Use `claude-sonnet-4-20250514` for this project.

---

## Quick Test Script

Save this as `test_api.py` to verify your setup:

```python
"""Test script - run this first to verify your setup works"""
from anthropic import Anthropic
from dotenv import load_dotenv
import os

# Load environment
load_dotenv()

# Check API key
api_key = os.getenv("ANTHROPIC_API_KEY")
if not api_key:
    print("ERROR: ANTHROPIC_API_KEY not found!")
    print("Create a .env file with: ANTHROPIC_API_KEY=sk-ant-xxxxx")
    exit(1)

print(f"API Key found: {api_key[:10]}...")

# Test basic call
print("\nTesting basic API call...")
client = Anthropic()
response = client.messages.create(
    model="claude-sonnet-4-20250514",
    max_tokens=100,
    messages=[{"role": "user", "content": "Say 'Hello, World!'"}]
)
print(f"Response: {response.content[0].text}")

# Test streaming
print("\nTesting streaming...")
with client.messages.stream(
    model="claude-sonnet-4-20250514",
    max_tokens=100,
    messages=[{"role": "user", "content": "Count from 1 to 5"}]
) as stream:
    for text in stream.text_stream:
        print(text, end="", flush=True)
print()

# Test thinking
print("\nTesting extended thinking...")
response = client.messages.create(
    model="claude-sonnet-4-20250514",
    max_tokens=8000,
    thinking={"type": "enabled", "budget_tokens": 5000},
    messages=[{"role": "user", "content": "What is 2+2?"}]
)
for block in response.content:
    if block.type == "thinking":
        print(f"Thinking: {block.thinking[:100]}...")
    elif block.type == "text":
        print(f"Response: {block.text}")

print("\n✅ All tests passed! Your setup is working.")
```

---

## Python Backend Template (api.py)

Here's a complete template for your Python backend:

```python
"""
Backend API module for chat application.
This module is called from C# via Python.NET.
"""
import threading
from queue import Queue
from anthropic import Anthropic
from dotenv import load_dotenv
import os

# Initialize
load_dotenv()
client = Anthropic()

# Streaming state
chunk_queue = Queue()
streaming_complete = False
streaming_error = None
conversation_history = []

def initialize() -> bool:
    """Initialize the backend. Call once at startup."""
    global conversation_history
    conversation_history = []
    return True

def send_message(user_message: str) -> str:
    """Non-streaming message - for testing only."""
    global conversation_history

    conversation_history.append({
        "role": "user",
        "content": user_message
    })

    response = client.messages.create(
        model="claude-sonnet-4-20250514",
        max_tokens=4096,
        messages=conversation_history
    )

    assistant_message = response.content[0].text
    conversation_history.append({
        "role": "assistant",
        "content": assistant_message
    })

    return assistant_message

def start_streaming_chat(user_message: str) -> bool:
    """Start streaming chat in background thread."""
    global streaming_complete, streaming_error, conversation_history
    streaming_complete = False
    streaming_error = None

    # Clear queue
    while not chunk_queue.empty():
        chunk_queue.get_nowait()

    # Add to history
    conversation_history.append({
        "role": "user",
        "content": user_message
    })

    def worker():
        global streaming_complete, streaming_error
        full_response = ""

        try:
            with client.messages.stream(
                model="claude-sonnet-4-20250514",
                max_tokens=16000,
                thinking={"type": "enabled", "budget_tokens": 10000},
                messages=conversation_history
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
                            full_response += event.delta.text
                            chunk_queue.put({
                                "type": "text",
                                "text": event.delta.text
                            })
                    elif event.type == "content_block_stop":
                        chunk_queue.put({
                            "type": "block_stop"
                        })

            # Add to history
            if full_response:
                conversation_history.append({
                    "role": "assistant",
                    "content": full_response
                })

        except Exception as e:
            streaming_error = str(e)
            chunk_queue.put({"type": "error", "message": str(e)})
        finally:
            streaming_complete = True

    thread = threading.Thread(target=worker, daemon=True)
    thread.start()
    return True

def get_streaming_chunks() -> list:
    """Get available chunks from queue."""
    chunks = []
    while not chunk_queue.empty():
        try:
            chunks.append(chunk_queue.get_nowait())
        except:
            break
    return chunks

def is_streaming_complete() -> bool:
    """Check if streaming is done."""
    return streaming_complete

def get_streaming_error() -> str:
    """Get error message if any."""
    return streaming_error or ""

def clear_history() -> bool:
    """Clear conversation history."""
    global conversation_history
    conversation_history = []
    return True
```

---

## Resources

- **Full Documentation**: https://docs.anthropic.com/
- **API Reference**: https://docs.anthropic.com/en/api/messages
- **Streaming Guide**: https://docs.anthropic.com/en/api/streaming
- **Extended Thinking**: https://docs.anthropic.com/en/docs/build-with-claude/extended-thinking
- **Python SDK**: https://github.com/anthropics/anthropic-sdk-python

---

## Tips for This Project

1. **Start with test_api.py** - Make sure your API key and Python setup work
2. **Get non-streaming working first** - Then add complexity
3. **Test Python standalone** - Before integrating with C#
4. **Use the queue pattern** - It's the cleanest for Python.NET
5. **Handle errors in Python** - Don't let exceptions propagate to C#
6. **Log extensively** - Add print statements while debugging
