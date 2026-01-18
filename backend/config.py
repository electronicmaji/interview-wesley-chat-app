"""
Configuration module for embedded API key.
This file is modified during build to embed the API key in the executable.
"""

# Embedded API key - set at build time from ANTHROPIC_API_KEY environment variable
# If None or empty, the app will fall back to .env file (for development)
EMBEDDED_API_KEY = None
