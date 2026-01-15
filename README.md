# Full-Stack Developer Take-Home Assignment

## Welcome!

Congratulations on making it to the technical assessment phase of our interview process. This take-home assignment is designed to simulate a real day-to-day task you might encounter at our startup.

**Important**: Everything you do from this point forward is being evaluated. This includes your time estimation accuracy, code quality, documentation, Git practices, problem-solving approach, and communication skills.

---

## The Challenge

Build a **Windows Desktop Chat Application** that interfaces with the Anthropic Claude API, featuring real-time streaming responses and extended thinking capabilities.

### What You're Building

A desktop application that closely mimics the ChatGPT interface experience:
- A clean, professional chat interface
- Text input field for user messages
- Real-time streaming of AI responses (text appears as it's generated)
- Display of the AI's "thinking" process (extended thinking feature)
- A polished, production-ready feel

### Why This Matters

At our startup, we're building AI-powered desktop applications using a hybrid architecture. This challenge tests your ability to:
1. Build a WinUI 3 frontend with C#/.NET
2. Create a Python backend for AI processing
3. Bridge the two using Python.NET (pythonnet)
4. Handle real-time streaming data across the bridge
5. Write clean, maintainable code in multiple languages
6. Document your work effectively

---

## Required Technology Stack

**This is not optional.** You must use the following technologies to simulate our real production environment:

### Frontend (C# / .NET 8)
- **Framework**: WinUI 3 (Windows App SDK)
- **Language**: C#
- **Target**: Windows 10/11 Desktop

### Backend (Python)
- **Language**: Python 3.12
- **API Client**: Anthropic Python SDK (`pip install anthropic`)
- **Purpose**: All AI/API logic lives here

### Bridge Layer
- **Library**: Python.NET (pythonnet 3.0.5+)
- **Purpose**: Allows C# to call Python code directly

### Why This Architecture?

This mirrors our production setup where:
- The UI is built with native Windows technologies (WinUI 3) for performance and native feel
- AI/ML logic lives in Python where the ecosystem is strongest
- Python.NET bridges the two, allowing seamless interop

**This is a real challenge we face daily** - making streaming work smoothly across the Python.NET bridge is non-trivial!

---

## Deliverables

### 1. Working Application
- A Windows desktop app that can be cloned and run from GitHub
- WinUI 3 frontend in C#
- Python backend with Anthropic API integration
- Python.NET bridge connecting them
- Must compile and run without errors
- Should handle edge cases gracefully

### 2. Documentation
- `README.md` in your project with setup and run instructions
- Clear explanation of your architecture decisions
- Any known limitations or future improvements

### 3. Completed Templates (in this folder)
- `BLOCKERS_AND_SOLUTIONS.md` - Document challenges and how you solved them
- `TIME_ESTIMATION.md` - Your initial estimates vs actual time spent
- `presentation_outline.md` - Outline for your final presentation

### 4. Presentation
- Use the provided Google Slides template
- Walk us through your solution, decisions, and learnings
- Be prepared to discuss trade-offs and alternatives

### 5. GitHub Repository
- All code pushed to your assigned repository
- Meaningful commit messages
- Regular commits showing your progress (not just one final commit!)

---

## Technical Requirements

### Must Have
- [ ] WinUI 3 chat interface with input field and send button
- [ ] Python backend with Anthropic Claude API integration
- [ ] Python.NET bridge connecting C# frontend to Python backend
- [ ] Real-time streaming of responses (text appears progressively)
- [ ] Extended thinking display (show what Claude is "thinking")
- [ ] Clean, professional UI (think ChatGPT-like)
- [ ] Error handling for API failures
- [ ] README with setup instructions

### Nice to Have (Bonus Points)
- [ ] Message history/conversation persistence
- [ ] Copy message functionality
- [ ] Markdown rendering for responses
- [ ] Code syntax highlighting
- [ ] Loading indicators/animations
- [ ] Dark/light theme toggle
- [ ] Keyboard shortcuts (Enter to send, etc.)
- [ ] Graceful handling of Python.NET GIL issues

### Advanced Bonus: Windows Installer (Big Plus!)
- [ ] Create a Windows installer (.msi or .exe) that can be distributed
- [ ] **Critical**: The installer must NOT expose the Python source code
- [ ] Document your approach to protecting/bundling the Python backend
- [ ] Include installation instructions for end users
- [ ] The installer should work on a clean Windows machine (no Python pre-installed)

**This is a significant bonus** - it shows you can think about deployment and distribution, not just development. Consider:
- How do you bundle Python with the app?
- How do you protect your Python source code from being easily readable?
- What tools can compile/obfuscate Python code?
- How do you handle dependencies?

If you deliver a working installer with documented process, it will be a major plus in the evaluation.

---

## Project Structure

Your project should follow this structure:

```
YourProject/
├── App/                          # C# WinUI 3 Frontend
│   ├── App.xaml                  # Application entry
│   ├── App.xaml.cs
│   ├── MainWindow.xaml           # Main window
│   ├── MainWindow.xaml.cs
│   ├── ChatPage.xaml             # Chat interface
│   ├── ChatPage.xaml.cs
│   ├── Services/
│   │   └── PythonBridge.cs       # Python.NET integration
│   └── App.csproj
├── backend/                      # Python Backend
│   ├── api.py                    # Main API module (C# calls this)
│   ├── __init__.py
│   └── requirements.txt          # Python dependencies
├── .env                          # API key (DO NOT COMMIT)
├── .gitignore
└── README.md
```

---

## API Information

### Anthropic API Key
Your API key will be provided separately via secure channel.

**IMPORTANT**:
- Never commit your API key to GitHub
- Use environment variables or a `.env` file (add to `.gitignore`)
- The key has usage limits - use it wisely

### Key API Features to Implement

1. **Streaming Responses**: Use the streaming endpoint to show text as it generates
2. **Extended Thinking**: Enable and display Claude's thinking process

Refer to `ANTHROPIC_API_REFERENCE.md` for quick-start guidance.

---

## The Real Challenge: Streaming Across Python.NET

Here's the tricky part that mirrors our real production challenges:

### The Problem
When you call Python from C# via Python.NET, you need to handle the Global Interpreter Lock (GIL). If your Python code is streaming responses in a background thread, and your C# code is trying to poll for results, they compete for the GIL.

### Approaches to Consider
1. **Queue-based polling**: Python pushes chunks to a queue, C# polls periodically
2. **Callback-based**: Python calls back to C# when data arrives
3. **Subprocess**: Run Python as a separate process with IPC

### What We're Evaluating
- Do you understand the GIL problem?
- Can you implement a working solution?
- How do you handle thread safety?
- Does the UI remain responsive during streaming?

---

## Evaluation Criteria

You will be evaluated on the following (see `EVALUATION_RUBRIC.md` for details):

| Category | Weight | What We're Looking For |
|----------|--------|----------------------|
| **Time Estimation** | 15% | Accuracy of your initial estimate |
| **Code Quality** | 25% | Clean, readable, maintainable C# and Python code |
| **Functionality** | 20% | Does it work? Does streaming work across the bridge? |
| **UI/UX Polish** | 15% | Professional look and feel |
| **Documentation** | 10% | Clear, helpful documentation |
| **Git Practices** | 10% | Commit frequency, message quality |
| **Presentation** | 5% | Communication and explanation skills |

---

## Timeline

1. **After receiving this assignment**: Submit your time estimate (see `TIME_ESTIMATION.md`)
2. **Development period**: As estimated by you
3. **Final submission**: Push all code and complete all templates
4. **Presentation**: Scheduled after submission

**Note**: We value realistic estimates over optimistic ones. The Python.NET bridge adds complexity - factor that in!

---

## Important Links

| Resource | Link |
|----------|------|
| **GitHub Repository** | `[TO BE PROVIDED BY CTO]` |
| **Google Slides** | `[TO BE PROVIDED BY CTO]` |
| **API Key** | Sent separately via secure channel |
| **Submission Deadline** | `[TO BE PROVIDED BY CTO]` |
| **Contact for Emergencies** | `[TO BE PROVIDED BY CTO]` |

---

## Getting Started

### Step 1: Read Everything First
- Read this entire README
- Review `PROJECT_REQUIREMENTS.md` for detailed specs
- Check `ANTHROPIC_API_REFERENCE.md` for API guidance
- Look at `EVALUATION_RUBRIC.md` to understand scoring

### Step 2: Submit Your Time Estimate
- Fill out `TIME_ESTIMATION.md` with your initial estimate
- Break down the work into tasks
- This should be done BEFORE you start coding

### Step 3: Set Up Your Environment

**Prerequisites**:
- Visual Studio 2022 with WinUI 3 / Windows App SDK workload
- .NET 8 SDK
- Python 3.12 (from python.org)
- Windows 10/11

**Python Setup**:
```bash
# Install Python dependencies
pip install anthropic pythonnet python-dotenv
```

**Environment Variables**:
Create a `.env` file in your project root:
```
ANTHROPIC_API_KEY=sk-ant-xxxxx
```

### Step 4: Clone and Initial Commit
- Clone your assigned GitHub repository
- Set up your development environment
- Make your first commit (project setup)

### Step 5: Build Incrementally
1. Get WinUI 3 app running with basic UI
2. Set up Python backend with basic API call
3. Get Python.NET bridge working
4. Add streaming support
5. Add extended thinking display
6. Polish UI

Commit frequently (at least every 1-2 hours of work)!

### Step 6: Polish and Document
- Test your application thoroughly
- Complete all documentation
- Prepare your presentation

### Step 7: Submit
- Ensure all code is pushed
- All templates are completed
- Notify us that you're done

---

## Questions?

If you have questions about the requirements:
1. First, try to find the answer yourself (this is part of the test!)
2. Document your assumption in `BLOCKERS_AND_SOLUTIONS.md`
3. If truly blocked, reach out via the provided communication channel

Remember: How you handle ambiguity is also being evaluated. Senior developers often need to make reasonable assumptions and move forward.

---

## Tips for Success

1. **Start Simple**: Get a basic request/response working before tackling streaming
2. **Test the Bridge First**: Make sure C# can call Python before building the full app
3. **Commit Often**: We want to see your progress, not just the final result
4. **Document As You Go**: Don't leave documentation for the end
5. **Test Edge Cases**: What happens with empty input? API errors? Long responses?
6. **Be Creative**: The more polished and professional it looks, the better
7. **Ask Smart Questions**: If you must ask, show that you've done your research first

### Specific Tips for This Stack

- **Python.NET**: Read the pythonnet documentation carefully
- **GIL Issues**: If UI freezes, it's probably GIL-related
- **WinUI 3 Threading**: Use `DispatcherQueue` for UI updates from background threads
- **Debugging**: Log extensively in both C# and Python to trace issues

---

## Resources

- **WinUI 3 Docs**: https://learn.microsoft.com/en-us/windows/apps/winui/winui3/
- **Python.NET Docs**: https://pythonnet.github.io/
- **Anthropic API**: https://docs.anthropic.com/
- **Windows App SDK**: https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/

---

Good luck! We're excited to see what you build.

This challenge is hard - that's intentional. It reflects real work at our startup. Show us how you tackle complex problems!
