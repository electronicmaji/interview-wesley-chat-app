"""
HTTP server for chat application.
Communicates with C# via HTTP REST API.
"""
import os
from flask import Flask, request, jsonify
from flask_cors import CORS
from api import (
    initialize,
    start_streaming_chat,
    get_streaming_chunks,
    is_streaming_complete,
    get_streaming_error,
    get_initialization_error,
    clear_history
)

app = Flask(__name__)
CORS(app)  # Allow C# to call from localhost

# Read authentication token from environment variable
# This token is set by C# when starting the Python process
AUTH_TOKEN = os.getenv("CHAT_APP_AUTH_TOKEN")

@app.before_request
def validate_auth_token():
    """Validate authentication token on all requests except /health endpoint."""
    # Skip validation for health check endpoint (used during server startup)
    if request.path == "/health":
        return None
    
    # Get token from request header
    request_token = request.headers.get("X-Auth-Token")
    
    # Validate token exists and matches expected value
    if not AUTH_TOKEN:
        return jsonify({"error": "Server authentication not configured"}), 500
    
    if not request_token or request_token != AUTH_TOKEN:
        return jsonify({"error": "Unauthorized"}), 401
    
    return None  # Continue processing the request

@app.route('/health', methods=['GET'])
def health():
    """Health check endpoint to verify server is running."""
    return jsonify({"status": "ok"})

@app.route('/initialize', methods=['POST'])
def handle_initialize():
    """Initialize the backend."""
    try:
        result = initialize()
        if not result:
            # Get detailed error message from api.py if available
            detailed_error = get_initialization_error()
            if detailed_error:
                error_message = detailed_error
            else:
                # Fallback to generic message if no detailed error available
                error_message = "Failed to initialize. Check that ANTHROPIC_API_KEY is set in .env file in the backend directory."
            return jsonify({"error": error_message}), 400
        return jsonify({"result": result})
    except Exception as e:
        return jsonify({"error": str(e)}), 500

@app.route('/start_streaming_chat', methods=['POST'])
def handle_start_streaming_chat():
    """Start streaming chat with a user message."""
    try:
        data = request.json or {}
        message = data.get("message", "")
        if not message:
            return jsonify({"error": "Message is required"}), 400
        
        result = start_streaming_chat(message)
        return jsonify({"result": result})
    except Exception as e:
        return jsonify({"error": str(e)}), 500

@app.route('/poll_streaming_chunks', methods=['GET'])
def handle_poll_streaming_chunks():
    """Get streaming chunks from the queue."""
    try:
        chunks = get_streaming_chunks()
        # Convert chunks to serializable format
        # Chunks should already be dictionaries from api.py
        serializable_chunks = []
        for chunk in chunks:
            if isinstance(chunk, dict):
                # Already a dictionary, use it directly
                serializable_chunks.append(chunk)
            else:
                # If it's not a dict (shouldn't happen, but handle it safely)
                # Try to convert to dict by accessing attributes - NEVER use .get() on objects
                chunk_dict = {}
                try:
                    if hasattr(chunk, "type"):
                        chunk_dict["type"] = str(getattr(chunk, "type", ""))
                    if hasattr(chunk, "text"):
                        chunk_dict["text"] = str(getattr(chunk, "text", ""))
                    if hasattr(chunk, "block_type"):
                        chunk_dict["block_type"] = str(getattr(chunk, "block_type", ""))
                    if hasattr(chunk, "message"):
                        chunk_dict["message"] = str(getattr(chunk, "message", ""))
                    serializable_chunks.append(chunk_dict)
                except Exception as e:
                    # If we can't convert it, skip it and log the error
                    print(f"Error converting chunk to dict: {e}, chunk type: {type(chunk)}")
                    continue
        return jsonify({"result": serializable_chunks})
    except Exception as e:
        import traceback
        traceback.print_exc()
        return jsonify({"error": str(e)}), 500

@app.route('/is_streaming_complete', methods=['GET'])
def handle_is_streaming_complete():
    """Check if streaming is complete."""
    try:
        result = is_streaming_complete()
        return jsonify({"result": result})
    except Exception as e:
        return jsonify({"error": str(e)}), 500

@app.route('/get_streaming_error', methods=['GET'])
def handle_get_streaming_error():
    """Get streaming error if any."""
    try:
        result = get_streaming_error()
        return jsonify({"result": result or ""})
    except Exception as e:
        return jsonify({"error": str(e)}), 500

@app.route('/clear_history', methods=['POST'])
def handle_clear_history():
    """Clear conversation history."""
    try:
        result = clear_history()
        return jsonify({"result": result})
    except Exception as e:
        return jsonify({"error": str(e)}), 500

if __name__ == "__main__":
    # Run on localhost port 8765
    print("Starting HTTP server on http://localhost:8765")
    app.run(host='127.0.0.1', port=8765, debug=False)
