# Evaluation Rubric

## Overview

This document outlines exactly how your submission will be evaluated. Use this as a checklist to ensure you're meeting all criteria.

**Note**: This project uses a specific tech stack (WinUI 3 + C# frontend, Python backend, Python.NET bridge). Evaluation criteria reflect this architecture.

---

## Scoring Breakdown

| Category | Weight | Max Points |
|----------|--------|------------|
| Time Estimation Accuracy | 15% | 15 |
| Code Quality | 25% | 25 |
| Functionality | 20% | 20 |
| UI/UX Polish | 15% | 15 |
| Documentation | 10% | 10 |
| Git Practices | 10% | 10 |
| Presentation | 5% | 5 |
| **Total** | **100%** | **100** |

---

## 1. Time Estimation Accuracy (15 points)

We're evaluating your ability to scope work and estimate realistically.

| Score | Criteria |
|-------|----------|
| **15** | Estimate within 10% of actual time. Clear task breakdown. |
| **12** | Estimate within 25% of actual time. Reasonable task breakdown. |
| **9** | Estimate within 50% of actual time. Some task breakdown. |
| **6** | Estimate off by 50-100%. Minimal task breakdown. |
| **3** | Estimate off by >100% or no estimate provided. |
| **0** | No time tracking submitted. |

**What we're looking for**:
- Did you break down the work into logical tasks?
- Were your estimates realistic (not overly optimistic or pessimistic)?
- Did you account for learning time (Python.NET, Anthropic API)?
- Did you factor in the complexity of the bridge layer?
- Did you track actual time spent honestly?

---

## 2. Code Quality (25 points)

The largest portion because this reflects your daily work quality. **We evaluate both C# and Python code.**

### Structure & Organization (10 points)
| Score | Criteria |
|-------|----------|
| **10** | Excellent separation: C# for UI, Python for API, clean bridge. Logical folders. |
| **7** | Good structure. Clear separation between frontend and backend. Minor issues. |
| **4** | Basic structure. Some mixing of concerns between layers. |
| **2** | Poor organization. Hard to tell what's frontend vs backend. |
| **0** | No discernible structure. Everything mixed together. |

**Specific criteria**:
- C# code in `App/` folder with proper organization
- Python code in `backend/` folder
- Clear `PythonBridge.cs` service class
- Proper `.csproj` configuration for Python.NET

### Readability & Style (8 points)
| Score | Criteria |
|-------|----------|
| **8** | C#: PascalCase conventions. Python: PEP 8 style. Both self-documenting. |
| **6** | Mostly consistent in both languages. Minor style issues. |
| **4** | Inconsistent between or within languages. Some confusing code. |
| **2** | Hard to read. Very inconsistent formatting. |
| **0** | Unreadable code in either language. |

**Specific criteria**:
- C#: PascalCase for public, camelCase for local, _camelCase for private fields
- Python: snake_case for functions/variables, type hints for public functions
- Both: Meaningful variable names, clean formatting

### Best Practices (7 points)
| Score | Criteria |
|-------|----------|
| **7** | API key secure. Proper GIL handling. Error handling in both languages. |
| **5** | Minor issues. Mostly proper error handling. |
| **3** | Some security/GIL issues. Missing error handling in places. |
| **1** | API key exposed. GIL deadlocks. Major error handling gaps. |
| **0** | Critical security issues. No error handling. |

**Specific criteria**:
- API key in `.env` file, loaded via `python-dotenv`
- GIL acquired with `using (Py.GIL())` and released promptly
- Python exceptions handled before propagating to C#
- C# exceptions don't crash the app

---

## 3. Functionality (20 points)

Does it actually work?

### Core Features (12 points)
| Feature | Points |
|---------|--------|
| WinUI 3 application launches without errors | 1 |
| Python.NET bridge initializes successfully | 2 |
| Can send messages to Anthropic API via Python backend | 2 |
| Receives and displays responses | 2 |
| **Streaming works** (text appears progressively across bridge) | 3 |
| **Extended thinking is displayed** | 2 |

### Robustness (8 points)
| Score | Criteria |
|-------|----------|
| **8** | All edge cases handled. UI never freezes. Graceful error recovery. |
| **6** | Most edge cases handled. Minor GIL issues don't crash app. |
| **4** | Basic error handling. Some edge cases cause UI freeze. |
| **2** | Minimal handling. Frequent UI freezes or crashes. |
| **0** | No error handling. App crashes regularly. |

**Specific criteria**:
- Empty input handled
- API errors shown to user gracefully
- Long responses don't freeze UI
- Python exceptions don't crash C# app

---

## 4. UI/UX Polish (15 points)

How professional does it look and feel?

### Visual Design (8 points)
| Score | Criteria |
|-------|----------|
| **8** | Professional WinUI 3 look. Consistent with Windows 11 design language. |
| **6** | Clean and functional. Uses WinUI 3 controls appropriately. |
| **4** | Basic but usable. Default styling with minimal customization. |
| **2** | Rough appearance. Misaligned or inconsistent elements. |
| **0** | Unusable or extremely unprofessional. |

**Specific criteria**:
- Proper use of WinUI 3 controls (TextBox, Button, ListView/ItemsControl)
- Consistent spacing and margins
- Clear visual distinction between user and AI messages
- Proper window resizing behavior

### User Experience (7 points)
| Score | Criteria |
|-------|----------|
| **7** | Smooth streaming display. Good loading feedback. UI never freezes. |
| **5** | Mostly smooth. Some minor hitches during streaming. |
| **3** | Usable but laggy. Limited feedback during operations. |
| **1** | Confusing UX. UI freezes during API calls. |
| **0** | Unusable. |

**Specific criteria**:
- Loading indicator while waiting for response
- Smooth text streaming (no stuttering)
- Clear thinking vs response distinction
- Auto-scroll to latest message

---

## 5. Documentation (10 points)

Can someone else understand and run your project?

### README Quality (5 points)
| Score | Criteria |
|-------|----------|
| **5** | Complete setup: Python install, pip requirements, .NET build, .env setup. Screenshots. |
| **4** | Good instructions. Minor gaps in setup steps. |
| **3** | Basic instructions work but missing some environment details. |
| **1** | Instructions incomplete or incorrect. Missing Python/C# setup. |
| **0** | No README or unusable. |

**Must include**:
- Python 3.12 installation steps
- `pip install` requirements
- `.env` file setup instructions
- How to build and run the C# app
- Any known issues or limitations

### Template Completion (5 points)
| Score | Criteria |
|-------|----------|
| **5** | All templates completed thoughtfully. Detailed blockers doc with Python.NET issues. |
| **4** | All templates completed. Some sections brief. |
| **3** | Most templates completed. |
| **1** | Templates incomplete. |
| **0** | Templates not submitted. |

---

## 6. Git Practices (10 points)

How you work is as important as what you produce.

### Commit Frequency (5 points)
| Score | Criteria |
|-------|----------|
| **5** | Regular commits (every 1-2 hours). Clear progress visible. |
| **4** | Good commit frequency. Some gaps. |
| **3** | Moderate commits. Progress somewhat visible. |
| **1** | Few large commits. Difficult to see progress. |
| **0** | Single commit with all code. |

### Commit Quality (5 points)
| Score | Criteria |
|-------|----------|
| **5** | Meaningful messages. Commits show logical progression (UI → Bridge → Backend → Streaming). |
| **4** | Good messages. Mostly logical commits. |
| **3** | Basic messages. Some unclear commits. |
| **1** | Poor messages ("fixed stuff", "updates", "asdf"). |
| **0** | No messages or all meaningless. |

---

## 7. Presentation (5 points)

Can you communicate your work effectively?

| Score | Criteria |
|-------|----------|
| **5** | Clear explanation of architecture. Good demo of streaming. Articulate about Python.NET challenges. |
| **4** | Good presentation. Minor communication issues. |
| **3** | Adequate presentation. Some difficulty explaining bridge layer. |
| **2** | Basic presentation. Struggled with technical questions. |
| **0** | No presentation or unable to explain architecture. |

**We'll ask about**:
- Why you chose your approach for the Python.NET bridge
- How you handled GIL issues
- Trade-offs you considered
- What you'd do differently

---

## Bonus Points (Up to +20)

Extra credit for going above and beyond:

| Bonus | Points |
|-------|--------|
| Unit tests (C# and/or Python) | +2 |
| Exceptional UI polish (animations, transitions) | +2 |
| Elegant GIL handling solution | +2 |
| Conversation persistence | +1 |
| Markdown rendering | +1 |
| Code syntax highlighting | +1 |
| Dark/light theme | +1 |
| Keyboard shortcuts | +1 |

### Advanced Bonus: Windows Installer (+10 points)

| Criteria | Points |
|----------|--------|
| Working installer (.msi or .exe) that installs the app | +3 |
| Python backend is protected (not plain .py files) | +3 |
| Works on clean Windows machine (no Python pre-installed) | +2 |
| Documentation of the installer creation process | +2 |

**What we're looking for**:
- Did you research and choose appropriate tools? (PyInstaller, Nuitka, cx_Freeze, etc.)
- Is the Python source code protected from casual inspection?
- Does the installer bundle Python runtime and dependencies?
- Can a non-developer install and run the app?
- Is the process documented so we could reproduce it?

**Tools to consider** (not exhaustive):
- **PyInstaller**: Bundles Python into executable, can use `--key` for encryption
- **Nuitka**: Compiles Python to C, provides better protection
- **cx_Freeze**: Creates executables from Python scripts
- **WiX Toolset / Inno Setup / NSIS**: For creating Windows installers
- **MSIX**: Modern Windows packaging format

This is a significant differentiator - most candidates won't attempt it.

---

## Red Flags (Automatic Deductions)

| Issue | Deduction |
|-------|-----------|
| API key committed to repository | -10 |
| Plagiarized code without attribution | -20 |
| Application doesn't compile/run | -15 |
| Lies about time spent | -15 |
| No streaming (batch responses only) | -10 |
| **Used different tech stack** (not WinUI 3 + Python.NET) | -15 |
| Python code runs but bridge not implemented | -10 |

---

## Scoring Guide

| Total Score | Rating |
|-------------|--------|
| 90-100+ | Exceptional - Strong hire recommendation |
| 80-89 | Excellent - Hire recommendation |
| 70-79 | Good - Likely hire with minor concerns |
| 60-69 | Adequate - Hire with reservations |
| 50-59 | Below Average - Unlikely to hire |
| <50 | Poor - Do not hire |

---

## Final Notes

- **The bridge is the hard part**: We know Python.NET streaming is challenging. Show us you can work through difficult problems.
- **Be honest**: Admitting you struggled with GIL issues is better than pretending you didn't.
- **Show your work**: Regular commits help us understand your process.
- **Quality over quantity**: A working MVP with smooth streaming is better than a feature-rich app that freezes.
- **Communication matters**: Explain your architecture decisions in your docs and presentation.

Good luck!
