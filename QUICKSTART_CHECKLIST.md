# Quick Start Checklist

Use this checklist to ensure you don't miss anything!

**Required Tech Stack**: WinUI 3 (C#/.NET 8) + Python.NET + Python Backend

---

## Important Links (Get These First!)

| Resource | Link |
|----------|------|
| GitHub Repository | `[TO BE PROVIDED BY CTO]` |
| Google Slides | `[TO BE PROVIDED BY CTO]` |
| Submission Deadline | `[TO BE PROVIDED BY CTO]` |

---

## Before You Start Coding

### Read All Documentation
- [ ] Read `README.md` completely
- [ ] Read `PROJECT_REQUIREMENTS.md` for architecture and specs
- [ ] Review `EVALUATION_RUBRIC.md` to understand scoring
- [ ] Review `ANTHROPIC_API_REFERENCE.md` for Python API patterns
- [ ] Read `GIT_BEST_PRACTICES.md`

### Submit Time Estimate
- [ ] **Complete the "Initial Estimate" section in `TIME_ESTIMATION.md`** (BEFORE coding!)
- [ ] Break down tasks for all layers (Python backend, Bridge, WinUI 3 frontend)
- [ ] Account for learning time if new to any technology

### Environment Setup
- [ ] Install Python 3.12 from python.org (NOT Microsoft Store)
- [ ] Install Visual Studio 2022 with WinUI 3 / Windows App SDK workload
- [ ] Install .NET 8 SDK
- [ ] Verify Python: `python --version` shows 3.12.x

### Python Dependencies
```bash
pip install anthropic pythonnet python-dotenv
```

### Verify API Key
- [ ] Create `.env` file with `ANTHROPIC_API_KEY=sk-ant-xxxxx`
- [ ] Test API key with `test_api.py` script (see ANTHROPIC_API_REFERENCE.md)
- [ ] Add `.env` to `.gitignore`

### Repository Setup
- [ ] Clone your assigned GitHub repository
- [ ] Make your first commit (project setup, .gitignore)

---

## Development Order (Recommended)

### Phase 1: Python Backend (Get API Working)

- [ ] Create `backend/` folder
- [ ] Create `backend/api.py`
- [ ] Implement `send_message()` (non-streaming)
- [ ] Test API call works in Python standalone
- [ ] Add streaming with `start_streaming_chat()`, `get_streaming_chunks()`
- [ ] Test streaming works in Python standalone
- [ ] Add extended thinking support
- [ ] **Commit**: "feat: implement Python backend with streaming"

### Phase 2: WinUI 3 Basic App

- [ ] Create new WinUI 3 project in Visual Studio
- [ ] Create basic window with chat layout
- [ ] Add TextBox for input
- [ ] Add Button for send
- [ ] Add ScrollViewer/ListView for messages
- [ ] **Commit**: "feat: create WinUI 3 chat UI layout"

### Phase 3: Python.NET Bridge

- [ ] Add pythonnet NuGet package to project
- [ ] Create `Services/PythonBridge.cs`
- [ ] Initialize Python runtime with correct DLL path
- [ ] Add backend folder to Python sys.path
- [ ] Test basic Python call from C#
- [ ] **Commit**: "feat: set up Python.NET bridge"

### Phase 4: Integration (Non-Streaming First)

- [ ] Call `send_message()` from C# on button click
- [ ] Display response in chat
- [ ] Run Python calls on background thread (avoid UI freeze)
- [ ] Use `DispatcherQueue.TryEnqueue()` for UI updates
- [ ] **Commit**: "feat: integrate non-streaming chat"

### Phase 5: Streaming Integration

- [ ] Call `start_streaming_chat()` from C#
- [ ] Implement polling loop with `get_streaming_chunks()`
- [ ] Handle GIL properly (acquire/release between polls)
- [ ] Display streaming text in real-time
- [ ] Display thinking separately from response
- [ ] **Commit**: "feat: implement streaming across bridge"

### Phase 6: Polish & Error Handling

- [ ] Add loading indicator during API calls
- [ ] Handle empty input
- [ ] Handle API errors gracefully
- [ ] Style user vs AI messages differently
- [ ] Style thinking block differently
- [ ] Auto-scroll to latest message
- [ ] Test edge cases
- [ ] **Commit**: "feat: add error handling and UI polish"

---

## During Development

- [ ] Commit every 1-2 hours (minimum)
- [ ] Use meaningful commit messages (see `GIT_BEST_PRACTICES.md`)
- [ ] Document blockers in `BLOCKERS_AND_SOLUTIONS.md` as they happen
- [ ] Track your time in `TIME_ESTIMATION.md`
- [ ] Test frequently - don't wait until the end!

---

## Core Features Checklist

### Must Have (Required)
- [ ] WinUI 3 application launches without errors
- [ ] Python.NET bridge initializes successfully
- [ ] Python backend handles Anthropic API calls
- [ ] Chat input field works
- [ ] Send button sends messages
- [ ] Messages are sent to Anthropic API via Python
- [ ] Responses are displayed
- [ ] **Streaming works** (text appears progressively)
- [ ] **Extended thinking is displayed**
- [ ] UI does NOT freeze during API calls
- [ ] Multi-turn conversation works (context maintained)
- [ ] Basic error handling (API errors, empty input)

### Nice-to-Have (Bonus)
- [ ] Markdown rendering
- [ ] Code syntax highlighting
- [ ] Copy message functionality
- [ ] Loading indicators/animations
- [ ] Dark/light theme
- [ ] Keyboard shortcuts (Enter to send)
- [ ] Conversation persistence

### Advanced Bonus: Windows Installer (+10 points)
- [ ] Create installer (.msi or .exe)
- [ ] Python code is NOT exposed (compiled/obfuscated)
- [ ] Works on clean Windows (no Python pre-installed)
- [ ] Create `INSTALLER_DOCUMENTATION.md` with full process
- [ ] Test on a clean machine or VM

---

## Before Final Submission

### Code Quality
- [ ] No API keys in code or Git history
- [ ] `.gitignore` includes `.env`, `bin/`, `obj/`, `__pycache__/`
- [ ] C# code follows conventions (PascalCase, etc.)
- [ ] Python code follows PEP 8 (snake_case, type hints)
- [ ] Comments where needed (not excessive)

### Project Structure Verified
```
YourProject/
├── App/                      # C# WinUI 3 Frontend
│   ├── App.xaml
│   ├── MainWindow.xaml
│   ├── ChatPage.xaml (or similar)
│   ├── Services/
│   │   └── PythonBridge.cs
│   └── App.csproj
├── backend/                  # Python Backend
│   ├── api.py
│   ├── __init__.py
│   └── requirements.txt
├── .env                      # NOT committed
├── .gitignore
└── README.md
```

### Documentation
- [ ] README.md in your project repo with:
  - [ ] Python 3.12 installation steps
  - [ ] pip install requirements
  - [ ] .env setup instructions
  - [ ] How to build and run
  - [ ] Architecture explanation
  - [ ] Known limitations
- [ ] `BLOCKERS_AND_SOLUTIONS.md` completed
- [ ] `TIME_ESTIMATION.md` fully completed (initial + actual + analysis)
- [ ] `presentation_outline.md` completed

### Git
- [ ] All code pushed to remote
- [ ] Multiple meaningful commits (not just 1-2)
- [ ] Commits show logical progression
- [ ] No secrets in commit history

### Testing
- [ ] App runs on a fresh clone (test your setup instructions!)
- [ ] Python backend works standalone
- [ ] Bridge initializes without errors
- [ ] Streaming displays correctly
- [ ] Thinking displays correctly
- [ ] Edge cases tested (empty input, long messages, API errors)
- [ ] UI doesn't freeze

### Presentation
- [ ] Slides prepared in Google Slides template
- [ ] Demo tested and working
- [ ] Backup screenshots/video ready
- [ ] Practiced presentation
- [ ] Prepared for questions about:
  - [ ] Python.NET bridge approach
  - [ ] GIL handling
  - [ ] Architecture decisions
  - [ ] Trade-offs considered

---

## Submission

- [ ] All code pushed to GitHub
- [ ] All templates completed in this folder
- [ ] Google Slides presentation ready
- [ ] Notify us that you're done!

---

## Common Issues & Quick Fixes

| Issue | Quick Fix |
|-------|-----------|
| Python DLL not found | Set `Runtime.PythonDLL = @"C:\...\python312.dll"` |
| Module not found | Add backend path to `sys.path` before import |
| UI freezes | Move Python calls to `Task.Run()` |
| UI not updating | Use `DispatcherQueue.TryEnqueue()` |
| GIL deadlock | Don't hold GIL while sleeping/waiting |
| Streaming not working | Check queue is being populated in Python |

---

## Timeline Reminder

1. **Read everything first** (don't skip!)
2. **Submit time estimate BEFORE coding**
3. **Get Python backend working first** (standalone)
4. **Then get bridge working** (basic call)
5. **Then integrate UI** (non-streaming first)
6. **Then add streaming** (the hard part)
7. **Then polish and handle errors**
8. **Complete all documentation**
9. **Prepare and practice presentation**
10. **Submit and notify**

---

Good luck! The Python.NET bridge is challenging - that's intentional. Show us how you work through hard problems!
