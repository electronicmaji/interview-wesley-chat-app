"""
Backend API module for chat application.
This module is called from C# via Python.NET.
"""
import threading
from queue import Queue
from anthropic import Anthropic, APIError, RateLimitError, AuthenticationError
from dotenv import load_dotenv
import os

# Initialize
load_dotenv()
client = None

# Streaming state
chunk_queue = Queue()
streaming_complete = False
streaming_error = None
conversation_history = []
streaming_lock = threading.Lock()

def initialize() -> bool:
    """Initialize the backend. Call once at startup."""
    global conversation_history, client
    
    try:
        # Load environment variables
        # Try loading from backend directory first, then parent directories
        import pathlib
        backend_dir = pathlib.Path(__file__).parent
        env_path = backend_dir / ".env"
        
        # Try backend/.env first, then search parent directories
        if env_path.exists():
            load_dotenv(dotenv_path=env_path)
        else:
            # Try project root .env
            root_env = backend_dir.parent / ".env"
            if root_env.exists():
                load_dotenv(dotenv_path=root_env)
            else:
                # Fall back to default behavior (searches current dir and parents)
                load_dotenv()
        
        # Initialize Anthropic client
        api_key = os.getenv("ANTHROPIC_API_KEY")
        if not api_key:
            print("ERROR: ANTHROPIC_API_KEY not found in environment variables.")
            print(f"Please create a .env file in the backend directory ({backend_dir}) or project root.")
            print("The .env file should contain: ANTHROPIC_API_KEY=sk-ant-your-key-here")
            return False
        
        client = Anthropic(api_key=api_key)
        conversation_history = []
        return True
    except Exception as e:
        print(f"Initialization error: {e}")
        import traceback
        traceback.print_exc()
        return False

def send_message(user_message: str) -> str:
    """Non-streaming message - for testing only."""
    global conversation_history, client
    
    if not client:
        raise Exception("Backend not initialized. Call initialize() first.")
    
    if not user_message or not user_message.strip():
        raise ValueError("Message cannot be empty")

    conversation_history.append({
        "role": "user",
        "content": user_message
    })

    try:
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
    except AuthenticationError:
        raise Exception("Invalid API key. Please check your ANTHROPIC_API_KEY.")
    except RateLimitError:
        raise Exception("Rate limit exceeded. Please wait and try again.")
    except APIError as e:
        raise Exception(f"API error: {e.message}")
    except Exception as e:
        raise Exception(f"Unexpected error: {str(e)}")

def start_streaming_chat(user_message: str) -> bool:
    """Start streaming chat in background thread."""
    global streaming_complete, streaming_error, conversation_history, client
    
    if not client:
        raise Exception("Backend not initialized. Call initialize() first.")
    
    if not user_message or not user_message.strip():
        raise ValueError("Message cannot be empty")
    
    with streaming_lock:
        streaming_complete = False
        streaming_error = None

        # Clear queue
        while not chunk_queue.empty():
            try:
                chunk_queue.get_nowait()
            except:
                break

        # Add to history
        conversation_history.append({
            "role": "user",
            "content": user_message
        })

    def worker():
        global streaming_complete, streaming_error, conversation_history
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
                        # event.content_block is an object (ThinkingBlock or TextBlock), access .type attribute directly
                        block_type = "unknown"
                        try:
                            if hasattr(event, "content_block") and event.content_block is not None:
                                # Access .type attribute directly - it's an object, not a dict
                                block_type = event.content_block.type
                        except Exception as e:
                            print(f"Error accessing content_block.type: {e}")
                            block_type = "unknown"
                        
                        chunk_queue.put({
                            "type": "block_start",
                            "block_type": block_type
                        })
                    elif event.type == "content_block_delta":
                        if hasattr(event.delta, "thinking") and event.delta.thinking:
                            chunk_queue.put({
                                "type": "thinking",
                                "text": event.delta.thinking
                            })
                        elif hasattr(event.delta, "text") and event.delta.text:
                            full_response += event.delta.text
                            chunk_queue.put({
                                "type": "text",
                                "text": event.delta.text
                            })
                    elif event.type == "content_block_stop":
                        # For content_block_stop, we don't need the block type
                        # Just mark that the block stopped
                        chunk_queue.put({
                            "type": "block_stop"
                        })
                    elif event.type == "message_stop":
                        chunk_queue.put({
                            "type": "message_stop"
                        })

            # Add to history
            if full_response:
                conversation_history.append({
                    "role": "assistant",
                    "content": full_response
                })

        except AuthenticationError as e:
            streaming_error = "Invalid API key. Please check your ANTHROPIC_API_KEY."
            chunk_queue.put({"type": "error", "message": streaming_error})
        except RateLimitError as e:
            streaming_error = "Rate limit exceeded. Please wait and try again."
            chunk_queue.put({"type": "error", "message": streaming_error})
        except APIError as e:
            streaming_error = f"API error: {e.message}"
            chunk_queue.put({"type": "error", "message": streaming_error})
        except Exception as e:
            streaming_error = f"Unexpected error: {str(e)}"
            chunk_queue.put({"type": "error", "message": streaming_error})
        finally:
            with streaming_lock:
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
    with streaming_lock:
        return streaming_complete

def get_streaming_error() -> str:
    """Get error message if any."""
    return streaming_error or ""

def clear_history() -> bool:
    """Clear conversation history."""
    global conversation_history
    conversation_history = []
    return True

def get_history_length() -> int:
    """Get the number of messages in conversation history."""
    return len(conversation_history)
