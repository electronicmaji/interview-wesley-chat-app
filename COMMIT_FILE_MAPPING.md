# Commit File Mapping - Detailed Breakdown

This document shows exactly which files should be in each commit based on the blockers timeline.

## Commit 1: Initial Project Setup (chore)
**Commit Hash**: `e22cd7f` (keep as-is)
**Type**: `chore`
**Message**: `chore: initial project setup`

**Files** (already correct):
- ANTHROPIC_API_REFERENCE.md
- BLOCKERS_AND_SOLUTIONS.md (template)
- EVALUATION_RUBRIC.md
- GIT_BEST_PRACTICES.md
- GOOGLE_SLIDES_INSTRUCTIONS.md
- INSTALLER_DOCUMENTATION_TEMPLATE.md
- PROJECT_REQUIREMENTS.md
- QUICKSTART_CHECKLIST.md
- README.md (initial)
- TIME_ESTIMATION.md
- presentation_outline.md

---

## Commit 2: Project Structure Setup (chore)
**Type**: `chore`
**Message**: `chore: set up WinUI 3 project structure and dependencies`

**Files** (from aa2f0cf):
- .gitignore
- ChatApp.sln
- App/App.csproj (initial with NuGet packages, NO fixes yet)
- App/App.xaml
- App/App.xaml.cs
- App/MainWindow.xaml (minimal)
- App/MainWindow.xaml.cs (minimal, NO icon/title bar code yet)
- App/app.manifest
- App/Styles/Colors.xaml
- App/Styles/Styles.xaml
- backend/__init__.py
- backend/requirements.txt

**Key Point**: This should have the project files but NOT the fixes for Blockers #1-2 yet.

---

## Commit 3: Build Configuration Fixes (fix)
**Type**: `fix`
**Message**: `fix: remove invalid RuntimeIdentifier and MSVC build tools package`

**Files** (modifications from aa2f0cf or 1c7826d):
- App/App.csproj

**Changes**:
- Remove `<RuntimeIdentifiers>win10-x64</RuntimeIdentifiers>`
- Remove `<PublishProfile>win10-$(Platform).pubxml</PublishProfile>`
- Remove `<PackageReference Include="Microsoft.Windows.SDK.BuildTools" Version="10.0.26100.1" />`

**Note**: These fixes resolve Blockers #1 and #2.

---

## Commit 4: Basic UI Components (feat)
**Type**: `feat`
**Message**: `feat: create basic chat UI layout and components`

**Files** (from aa2f0cf):
- App/Pages/ChatPage.xaml (initial version, NO KeyboardAccelerator yet)
- App/Pages/ChatPage.xaml.cs (initial version, NO EnterKey_Invoked yet)
- App/Controls/MessageBubble.xaml (initial version, NO animation removal yet)
- App/Controls/MessageBubble.xaml.cs (initial version, NO namespace fixes yet)
- App/Controls/ThinkingIndicator.xaml
- App/Controls/ThinkingIndicator.xaml.cs
- App/Models/Message.cs
- App/Models/StreamChunk.cs

**Key Point**: Basic UI structure, but may have initial errors that need fixes in later commits.

---

## Commit 5: XAML Parser Fix (fix)
**Type**: `fix`
**Message**: `fix: remove unsupported XAML animations causing parser errors`

**Files** (modification):
- App/Controls/MessageBubble.xaml

**Changes**:
- Remove `<UserControl.Resources>` section with `animations:Implicit.ShowAnimations`

**Note**: This fixes Blocker #3.

---

## Commit 6: Compilation Fixes (fix)
**Type**: `fix`
**Message**: `fix: resolve namespace and compilation errors for WinUI 3 compatibility`

**Files** (modifications):
- App/Controls/MessageBubble.xaml.cs
- App/Pages/ChatPage.xaml.cs
- Any other files with compilation errors

**Changes**:
- Add `using Windows.UI;` for `Color` type
- Add `#nullable enable` directives
- Add `new` keyword to `HorizontalAlignmentProperty` and `HorizontalAlignment`
- Replace `e.KeyModifiers` with `CoreWindow.GetKeyState()` for Shift key detection
- Add `using Windows.UI.Core;` for CoreWindow

**Note**: This fixes Blocker #4.

---

## Commit 7: Python Backend - Basic API (feat)
**Type**: `feat`
**Message**: `feat: implement Python backend with Anthropic API integration`

**Files** (from aa2f0cf):
- backend/api.py (initial version with Python.NET approach)
- backend/build_backend.py
- backend/requirements-build.txt

**Key Point**: This is the initial Python backend before the HTTP switch.

---

## Commit 8: Python.NET Bridge - Initial (feat)
**Type**: `feat`
**Message**: `feat: implement Python.NET bridge for C# to Python communication`

**Files** (from aa2f0cf):
- App/Services/PythonBridge.cs (Python.NET version)

**Key Point**: This is the initial Python.NET implementation that will be replaced.

---

## Commit 9: Architecture Change - HTTP Switch (feat)
**Type**: `feat`
**Message**: `feat: switch from Python.NET to HTTP-based communication architecture`

**Files** (major modifications/additions):
- App/Services/PythonBridge.cs (replace Python.NET with HttpClient)
- backend/http_server.py (new file - Flask HTTP server)
- backend/api.py (may have minor updates for HTTP compatibility)
- App/App.csproj (remove pythonnet package reference if present)
- backend/requirements.txt (add flask and flask-cors)

**Changes**:
- Remove all Python.NET code from PythonBridge.cs
- Implement HTTP communication with HttpClient
- Create Flask server with REST endpoints (/health, /initialize, /start_streaming_chat, etc.)
- Update requirements.txt

**Note**: This fixes Blocker #5 - major architectural change.

---

## Commit 10: Path Resolution Fix (fix)
**Type**: `fix`
**Message**: `fix: implement path resolution for backend directory discovery`

**Files** (modification):
- App/Services/PythonBridge.cs (improve FindBackendDirectory method)

**Changes**:
- Add multiple path resolution strategies
- Check current working directory
- Check parent directory
- Traverse up from AppDomain.BaseDirectory up to 6 levels

**Note**: This fixes Blocker #6.

---

## Commit 11: Python Detection Fix (fix)
**Type**: `fix`
**Message**: `fix: improve Python executable detection to bypass Windows Store aliases`

**Files** (modifications from 1c7826d):
- App/Services/PythonBridge.cs (improve FindPythonExecutable, add ValidatePythonExecutable)

**Changes**:
- Check common Python installation paths directly
- Prioritize direct installations over py.exe launcher
- Add ValidatePythonExecutable method that runs `python --version` and checks for Store alias messages
- Reject executables that show Store alias messages

**Note**: This fixes Blocker #7.

---

## Commit 12: Server Initialization Fix (fix)
**Type**: `fix`
**Message**: `fix: implement health check polling for Python server initialization`

**Files** (modifications from 1c7826d):
- App/Services/PythonBridge.cs (add WaitForServerReadyAsync method, improve InitializeAsync)

**Changes**:
- Implement health check polling with exponential backoff
- Poll /health endpoint until server responds
- Set proper timeout (10 seconds for server startup)
- Remove server reuse logic (causes token mismatch issues)

**Note**: This fixes Blocker #8.

---

## Commit 13: Streaming Fix (fix)
**Type**: `fix`
**Message**: `fix: resolve ThinkingBlock attribute access error during streaming`

**Files** (modifications from 1c7826d):
- backend/api.py (fix content_block.type access)
- backend/http_server.py (improve chunk serialization)

**Changes**:
- Change from `event.content_block.get("type")` to `event.content_block.type`
- Add safe chunk serialization using `hasattr()` and `getattr()`
- Handle both dictionary and object types in chunks

**Note**: This fixes Blocker #9.

---

## Commit 14: Icon and Title Bar (feat)
**Type**: `feat`
**Message**: `feat: add custom application icon and title bar styling`

**Files** (from 1c7826d):
- App/App.csproj (add ApplicationIcon property)
- App/MainWindow.xaml.cs (add SetWindowIcon and CustomizeTitleBar methods)
- App/Assets/app-icon.ico
- App/Assets/app-icon.png
- App/Assets/chat-icon.svg
- App/Assets/create-ico.ps1
- App/Assets/create-icon.ps1
- App/Assets/convert-icon.ps1
- App/Assets/README-ICON.md

**Changes**:
- Add `<ApplicationIcon>Assets\app-icon.ico</ApplicationIcon>` to App.csproj
- Implement title bar color customization in CustomizeTitleBar()
- Implement icon loading logic in SetWindowIcon()

**Note**: This fixes Blocker #10.

---

## Commit 15: Enter Key Fix (fix)
**Type**: `fix`
**Message**: `fix: implement Enter key to send messages functionality`

**Files** (modifications from 1c7826d):
- App/Pages/ChatPage.xaml (add KeyboardAccelerator)
- App/Pages/ChatPage.xaml.cs (add EnterKey_Invoked method, update MessageInput_PreviewKeyDown)

**Changes**:
- Add KeyboardAccelerator for Enter key without modifiers
- Implement EnterKey_Invoked handler
- Update MessageInput_PreviewKeyDown to detect Shift+Enter for newlines

**Note**: This fixes Blocker #11.

---

## Commit 16: UI Polish - Padding and Colors (fix)
**Type**: `fix`
**Message**: `fix: improve UI layout and theme support`

**Files** (modifications from recent work):
- App/Pages/ChatPage.xaml (add right padding to MessagesPanel)
- App/Pages/ChatPage.xaml.cs (add GetMessageTextColor method)

**Changes**:
- Add right padding (180px) to MessagesPanel to prevent title bar overlap
- Add GetMessageTextColor method for theme-aware text colors

**Note**: This is a UI polish fix, not a blocker.

---

## Commit 17: Security Implementation (feat)
**Type**: `feat`
**Message**: `feat: implement authentication/encryption for Python backend security`

**Files** (from 036b5ee):
- App/Services/PythonBridge.cs (add token generation, KillExistingServersOnPort, token headers)
- backend/http_server.py (add token validation in before_request)

**Changes**:
- Generate secure random token (32 bytes, base64) in PythonBridge constructor
- Pass token via CHAT_APP_AUTH_TOKEN environment variable to Python
- Add X-Auth-Token header to all HTTP requests (except /health)
- Add @app.before_request decorator to validate token on all endpoints (except /health)
- Implement KillExistingServersOnPort() to kill old servers before starting new one

**Note**: This fixes Blocker #12.

---

## Commit 18: Documentation Updates (docs)
**Type**: `docs`
**Message**: `docs: complete project documentation for beta 1.0 release`

**Files** (from 1c7826d):
- ARCHITECTURE.md
- DEVELOPMENT.md
- PROJECT_MAP.md
- README.md (updated)
- BLOCKERS_AND_SOLUTIONS.md (from 3536253)

**Note**: Documentation should come after features are complete.

---

## Commit 19: Beta 1.0 Release (chore)
**Type**: `chore`
**Message**: `chore: beta 1.0 release`

**Files** (if any):
- Tag: `v1.0.0-beta` or similar
- Any final documentation updates

**Note**: This is a release marker.
