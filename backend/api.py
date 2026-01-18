"""
Backend API module for chat application.
This module is called from C# via Python.NET.
"""
import threading
from queue import Queue
from anthropic import Anthropic, APIError, RateLimitError, AuthenticationError
from dotenv import load_dotenv
import os

# Try to import config module for embedded API key
try:
    import config
except ImportError:
    config = None

# Initialize
load_dotenv()
client = None

# Streaming state
chunk_queue = Queue()
streaming_complete = False
streaming_error = None
conversation_history = []
streaming_lock = threading.Lock()

# Initialization error state
initialization_error = None

def initialize() -> bool:
    """Initialize the backend. Call once at startup."""
    global conversation_history, client, initialization_error
    
    # Clear any previous initialization error
    initialization_error = None
    
    try:
        # Try to get API key from embedded config first (for bundled executable)
        api_key = None
        if config:
            api_key = getattr(config, 'EMBEDDED_API_KEY', None)
            if api_key:
                print("Using embedded API key from config module")
        
        # Track diagnostic information for error messages
        embedded_key_status = "not checked"
        env_paths_checked = []
        env_loaded_from = None
        
        # Import modules needed for .env file resolution (used in both .env loading and error messages)
        import pathlib
        import sys
        
        # If no embedded key, try loading from .env file (for development)
        if not api_key:
            
            # Check embedded key status
            if config:
                embedded_key_value = getattr(config, 'EMBEDDED_API_KEY', None)
                if embedded_key_value is None:
                    embedded_key_status = "found but is None"
                else:
                    embedded_key_status = "found but empty/invalid"
            else:
                embedded_key_status = "config module not available"
            
            # Determine base path for .env file lookup
            if getattr(sys, 'frozen', False):
                # Running in a PyInstaller bundle
                if hasattr(sys, '_MEIPASS'):
                    # --onefile mode: .env should be next to the executable or in app root
                    # Installer puts chat_backend.exe in {app}\backend\chat_backend.exe
                    # and .env file in {app}\backend\.env
                    exe_dir = pathlib.Path(sys.executable).parent
                    app_root = exe_dir.parent  # Go up one level from backend to app root
                    env_paths_to_try = [
                        exe_dir / ".env",          # {app}\backend\.env (where installer puts it)
                        app_root / ".env"          # {app}\.env (app root fallback)
                    ]
                else:
                    # Regular bundle: use bundle directory
                    bundle_dir = pathlib.Path(sys.executable).parent
                    bundle_root = bundle_dir.parent  # App root
                    env_paths_to_try = [
                        bundle_dir / ".env",       # Next to executable
                        bundle_root / ".env"       # App root
                    ]
            else:
                # Running as a script (development mode)
                backend_dir = pathlib.Path(__file__).parent
                env_paths_to_try = [
                    backend_dir / ".env",
                    backend_dir.parent / ".env"
                ]
            
            # Store paths checked for error message
            env_paths_checked = [str(p) for p in env_paths_to_try]
            
            # Try each path
            env_loaded = False
            for env_path in env_paths_to_try:
                if env_path.exists():
                    load_dotenv(dotenv_path=env_path)
                    env_loaded = True
                    env_loaded_from = str(env_path)
                    break
            
            # Fall back to default behavior if no .env found
            if not env_loaded:
                load_dotenv()
            
            # Try to get API key from environment (loaded from .env)
            api_key = os.getenv("ANTHROPIC_API_KEY")
            if api_key:
                print("Using API key from .env file")
        
        # Last resort: check environment variable directly (not from .env file)
        if not api_key:
            api_key = os.getenv("ANTHROPIC_API_KEY")
        
        if not api_key:
            # Build detailed error message with diagnostic information
            error_lines = []
            error_lines.append("="*70)
            error_lines.append("ERROR: ANTHROPIC_API_KEY not found.")
            error_lines.append("="*70)
            error_lines.append("\nDiagnostic Information:")
            error_lines.append(f"  - Embedded key status: {embedded_key_status}")
            if env_paths_checked:
                error_lines.append(f"  - .env file paths checked:")
                for path in env_paths_checked:
                    exists = "✓" if pathlib.Path(path).exists() else "✗"
                    error_lines.append(f"    {exists} {path}")
            else:
                error_lines.append("  - .env file paths: (not checked - embedded key found)")
            error_lines.append(f"  - Environment variable ANTHROPIC_API_KEY: {'set' if os.getenv('ANTHROPIC_API_KEY') else 'not set'}")
            
            error_lines.append("\nHow to Fix:")
            error_lines.append("  1. Rebuild with embedded key: Set ANTHROPIC_API_KEY environment variable before building")
            error_lines.append("     PowerShell: $env:ANTHROPIC_API_KEY = 'sk-ant-your-key-here'")
            error_lines.append("     Then run: .\\installer\\build_installer.ps1")
            error_lines.append("  2. Provide .env file: Place a .env file in one of these locations:")
            if env_paths_checked:
                for path in env_paths_checked:
                    error_lines.append(f"     - {path}")
            error_lines.append("     Contents: ANTHROPIC_API_KEY=sk-ant-your-key-here")
            error_lines.append("  3. Set environment variable: Set ANTHROPIC_API_KEY on your system")
            error_lines.append("="*70)
            
            # Store the detailed error message
            detailed_error = "\n".join(error_lines)
            initialization_error = detailed_error
            
            # Also print to stderr for logging
            print(detailed_error)
            return False
        
        client = Anthropic(api_key=api_key)
        conversation_history = []
        return True
    except Exception as e:
        error_msg = f"Initialization error: {e}"
        initialization_error = error_msg
        print(error_msg)
        import traceback
        traceback.print_exc()
        return False

def get_initialization_error() -> str:
    """Get the detailed initialization error message, if any."""
    global initialization_error
    return initialization_error or ""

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
