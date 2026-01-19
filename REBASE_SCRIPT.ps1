# Git Rebase Script - Reorganizing Commits
# This script provides step-by-step instructions for reorganizing your commit history

Write-Host "Git Rebase Script for Reorganizing Commit History" -ForegroundColor Cyan
Write-Host "=================================================" -ForegroundColor Cyan
Write-Host ""

Write-Host "IMPORTANT: Create a backup branch first!" -ForegroundColor Yellow
Write-Host ""
Write-Host "Step 1: Create backup branch" -ForegroundColor Green
Write-Host "  git branch backup-before-rebase" -ForegroundColor White
Write-Host ""

Write-Host "Step 2: Check current commit history" -ForegroundColor Green
Write-Host "  git log --oneline -10" -ForegroundColor White
Write-Host ""

Write-Host "You have two options:" -ForegroundColor Yellow
Write-Host ""

Write-Host "OPTION A: Interactive Rebase (Recommended if commits not pushed)" -ForegroundColor Cyan
Write-Host "  This allows you to split large commits into smaller ones." -ForegroundColor Gray
Write-Host ""
Write-Host "  1. Start interactive rebase from initial commit:" -ForegroundColor White
Write-Host "     git rebase -i e22cd7f" -ForegroundColor Green
Write-Host ""
Write-Host "  2. In the editor, change 'pick' to 'edit' for large commits:" -ForegroundColor White
Write-Host "     edit aa2f0cf Implement complete ChatGPT clone..." -ForegroundColor Gray
Write-Host "     edit 1c7826d Release Beta 1.0..." -ForegroundColor Gray
Write-Host ""
Write-Host "  3. When rebase stops at aa2f0cf:" -ForegroundColor White
Write-Host "     git reset HEAD~1  # Undo commit, keep changes" -ForegroundColor Green
Write-Host "     git status        # See what files changed" -ForegroundColor Green
Write-Host ""
Write-Host "  4. Commit files in logical groups (see COMMIT_FILE_MAPPING.md):" -ForegroundColor White
Write-Host "     git add .gitignore ChatApp.sln App/App.csproj ..." -ForegroundColor Green
Write-Host "     git commit -m 'chore: set up WinUI 3 project structure and dependencies'" -ForegroundColor Green
Write-Host ""
Write-Host "  5. Continue for each logical group..." -ForegroundColor White
Write-Host "     git rebase --continue" -ForegroundColor Green
Write-Host ""

Write-Host "OPTION B: Soft Reset (Simpler but loses history)" -ForegroundColor Cyan
Write-Host "  This resets all commits but keeps all changes, then you recommit." -ForegroundColor Gray
Write-Host ""
Write-Host "  1. Reset to initial commit (keep all changes):" -ForegroundColor White
Write-Host "     git reset --soft e22cd7f" -ForegroundColor Green
Write-Host ""
Write-Host "  2. Check what's staged:" -ForegroundColor White
Write-Host "     git status" -ForegroundColor Green
Write-Host ""
Write-Host "  3. Unstage everything:" -ForegroundColor White
Write-Host "     git reset" -ForegroundColor Green
Write-Host ""
Write-Host "  4. Commit files in order (see COMMIT_FILE_MAPPING.md for exact files):" -ForegroundColor White
Write-Host "     # Commit 2: Project structure" -ForegroundColor Gray
Write-Host "     git add .gitignore ChatApp.sln App/App.csproj ..." -ForegroundColor Green
Write-Host "     git commit -m 'chore: set up WinUI 3 project structure and dependencies'" -ForegroundColor Green
Write-Host ""
Write-Host "     # Commit 3: Build fixes" -ForegroundColor Gray
Write-Host "     git add App/App.csproj" -ForegroundColor Green
Write-Host "     git commit -m 'fix: remove invalid RuntimeIdentifier and MSVC build tools package'" -ForegroundColor Green
Write-Host ""
Write-Host "     # Continue for each commit..." -ForegroundColor White
Write-Host ""

Write-Host "RECOMMENDED APPROACH:" -ForegroundColor Yellow
Write-Host "  Use Option B (soft reset) as it's simpler and you can carefully control" -ForegroundColor White
Write-Host "  what goes into each commit. Interactive rebase is complex when dealing" -ForegroundColor White
Write-Host "  with large commits that need significant splitting." -ForegroundColor White
Write-Host ""

Write-Host "See COMMIT_FILE_MAPPING.md for exact file lists for each commit." -ForegroundColor Cyan
Write-Host "See REBASE_PLAN.md for the overall strategy." -ForegroundColor Cyan
