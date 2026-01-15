# Git Best Practices Guide

## Why Git Practices Matter

At our startup, we work collaboratively on complex codebases. Good Git practices:
- Make code reviews easier
- Help track down bugs (git bisect works best with atomic commits)
- Show your thinking process to the team
- Make it easy to revert changes if needed

**Your Git history tells a story. Make it a good one.**

---

## Commit Frequency

### The Rule
Commit at least every 1-2 hours of work, or whenever you complete a logical unit.

### Good Patterns
- Commit after getting something working
- Commit before making significant changes
- Commit when you reach a "checkpoint" you might want to return to
- Commit at the end of each work session

### Bad Patterns
- One giant commit at the end with everything
- Committing every single line change
- Going days without commits
- Only committing when "done"

---

## Commit Messages

### Format
```
<type>: <short description>

[optional longer description]

[optional footer]
```

### Types
- `feat`: New feature
- `fix`: Bug fix
- `refactor`: Code change that doesn't fix a bug or add a feature
- `style`: Formatting, whitespace, etc.
- `docs`: Documentation only changes
- `test`: Adding or modifying tests
- `chore`: Maintenance tasks, dependencies, etc.

### Good Examples
```
feat: add streaming response display to chat window

Implemented Server-Sent Events parsing for real-time text display.
Text now appears character by character as the API streams.
```

```
fix: prevent UI freeze during API calls

Moved API calls to background thread to keep UI responsive.
Added loading indicator while waiting for response.
```

```
refactor: extract API client into separate service class

Improves testability and separates concerns between UI and API logic.
```

```
style: format code with prettier

No functional changes.
```

### Bad Examples
```
updates
```

```
fixed stuff
```

```
WIP
```

```
asdfasdf
```

```
commit
```

```
please work
```

---

## Branching (Optional for This Project)

While you can work on `main` for this simple project, using branches is a plus:

### If Using Branches
```bash
# Create feature branch
git checkout -b feature/streaming-implementation

# Work, commit, work, commit...

# When done, merge back
git checkout main
git merge feature/streaming-implementation
```

### Branch Names
- `feature/description` - new features
- `fix/description` - bug fixes
- `refactor/description` - code improvements

---

## What NOT to Commit

### Never Commit
- API keys or secrets
- `.env` files with real credentials
- `node_modules/` or equivalent dependency folders
- Build output (`dist/`, `bin/`, etc.)
- IDE settings (unless intentional)
- OS files (`.DS_Store`, `Thumbs.db`)

### Use .gitignore
Create a `.gitignore` file:
```
# Environment
.env
.env.local

# Dependencies
node_modules/
packages/

# Build output
dist/
bin/
obj/

# IDE
.idea/
.vscode/
*.suo
*.user

# OS
.DS_Store
Thumbs.db

# Logs
*.log
```

---

## Sample Commit History

Here's what a good project history looks like:

```
abc1234 docs: complete README with setup instructions
def5678 feat: add error handling for API failures
ghi9012 style: polish UI with consistent spacing
jkl3456 feat: implement extended thinking display
mno7890 fix: resolve streaming buffer issue
pqr1234 feat: add real-time streaming response
stu5678 feat: basic API integration working
vwx9012 feat: create chat UI layout
yza3456 chore: set up project structure and dependencies
bcd7890 chore: initial project setup
```

Notice how each commit:
- Has a clear type prefix
- Describes what changed
- Is a logical unit of work
- Tells the story of development

---

## Git Commands Reference

### Basic Workflow
```bash
# Check what's changed
git status

# Stage specific files
git add filename.js

# Stage all changes
git add .

# Commit with message
git commit -m "feat: add new feature"

# Push to remote
git push origin main
```

### Useful Commands
```bash
# View commit history
git log --oneline

# View what changed in last commit
git show

# View uncommitted changes
git diff

# Undo last commit (keep changes)
git reset --soft HEAD~1

# Discard uncommitted changes to a file
git checkout -- filename.js
```

### If You Make a Mistake
```bash
# Amend last commit message (before pushing)
git commit --amend -m "new message"

# Undo last commit but keep changes
git reset --soft HEAD~1

# Completely undo last commit (dangerous!)
git reset --hard HEAD~1
```

---

## Checklist Before Final Submission

- [ ] No API keys in commit history
- [ ] `.gitignore` properly configured
- [ ] Multiple meaningful commits (not just 1-2)
- [ ] Commit messages follow convention
- [ ] No "WIP" or placeholder commits
- [ ] All code is pushed to remote
- [ ] Repository is accessible

---

## How We Review Your Git History

We will run these commands on your repo:

```bash
# Count commits
git rev-list --count HEAD

# View commit history
git log --oneline

# Check for secrets (automated scan)
git log -p | grep -i "api_key\|secret\|password"

# View commit frequency by date
git log --format="%ad" --date=short | uniq -c
```

Make sure your history tells a positive story!
