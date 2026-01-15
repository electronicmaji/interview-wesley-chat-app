# Blockers and Solutions Log

## Instructions

Document every significant blocker you encounter during this project. This helps us understand:
1. Your problem-solving approach
2. Your research skills
3. Your perseverance
4. Your ability to learn quickly

**Be honest!** Everyone encounters blockers. What matters is how you handle them.

---

## Template

For each blocker, fill out the following:

### Blocker #[Number]: [Brief Title]

**Date/Time Encountered**: [When you hit this issue]

**Time Spent on This Issue**: [How long before you solved it]

**Description**:
[Describe the problem you encountered. What were you trying to do? What happened instead?]

**Error Messages** (if applicable):
```
[Paste any error messages here]
```

**What I Tried**:
1. [First thing you tried]
2. [Second thing you tried]
3. [etc.]

**Resources Consulted**:
- [Link to documentation, Stack Overflow, etc.]
- [Other resources]

**Solution**:
[How did you ultimately solve it? Be specific.]

**What I Learned**:
[What will you do differently next time? What did this teach you?]

---

## Example Entry

### Blocker #1: UI freezing when calling Python from C#

**Date/Time Encountered**: Day 1, 3:00 PM

**Time Spent on This Issue**: 1.5 hours

**Description**:
I had the Python.NET bridge working and could call my Python `send_message()` function from C#. However, when I clicked the Send button, the entire WinUI 3 application would freeze until the API response came back. The window showed "Not Responding" in the title bar.

**Error Messages**: None - it was a threading/architecture issue

**What I Tried**:
1. Checked if the API call was working - it was, just slow
2. Tried adding `async` to my button click handler - didn't help
3. Realized the Python call was blocking the UI thread
4. Wrapped the call in `Task.Run()` but then got GIL errors

**Resources Consulted**:
- https://pythonnet.github.io/ (Python.NET docs on GIL)
- https://learn.microsoft.com/en-us/windows/apps/winui/winui3/ (WinUI threading)
- Stack Overflow questions about Python.NET threading

**Solution**:
The issue was that I was calling Python directly on the UI thread. I needed to:
1. Move Python calls to a background thread with `Task.Run()`
2. Acquire the GIL inside the background thread
3. Use `DispatcherQueue.TryEnqueue()` to update UI from the background thread

```csharp
var dispatcher = DispatcherQueue; // Capture BEFORE Task.Run

await Task.Run(() =>
{
    using (Py.GIL())
    {
        dynamic api = Py.Import("backend.api");
        string result = api.send_message(message);

        dispatcher.TryEnqueue(() => {
            DisplayResponse(result);
        });
    }
});
```

**What I Learned**:
- Never call Python.NET from the UI thread
- Must capture DispatcherQueue before entering Task.Run()
- GIL must be acquired within the same thread that uses it
- WinUI 3 threading is similar to WPF but uses DispatcherQueue instead of Dispatcher

---

## Your Blockers

### Blocker #1: [Title]

**Date/Time Encountered**:

**Time Spent on This Issue**:

**Description**:


**Error Messages**:
```

```

**What I Tried**:
1.
2.
3.

**Resources Consulted**:
-

**Solution**:


**What I Learned**:


---

### Blocker #2: [Title]

**Date/Time Encountered**:

**Time Spent on This Issue**:

**Description**:


**Error Messages**:
```

```

**What I Tried**:
1.
2.
3.

**Resources Consulted**:
-

**Solution**:


**What I Learned**:


---

### Blocker #3: [Title]

**Date/Time Encountered**:

**Time Spent on This Issue**:

**Description**:


**Error Messages**:
```

```

**What I Tried**:
1.
2.
3.

**Resources Consulted**:
-

**Solution**:


**What I Learned**:


---

(Add more blocker entries as needed)

---

## Summary

**Total blockers encountered**: [Number]

**Total time spent on blockers**: [Total time]

**Most challenging blocker**: [Which one and why]

**Key learnings from this project**:
1.
2.
3.

---

## Reflection Questions

Answer these after completing the project:

1. **Which blocker took the longest to solve? Why?**


2. **Is there a blocker you would approach differently if you encountered it again?**


3. **What resources were most helpful for solving your blockers?**


4. **Did you encounter any blockers you couldn't fully solve? How did you work around them?**

