---
name: feedback-commit-checkpoints
description: User wants a commit checkpoint before each new chunk of work; never push without an explicit OK
metadata:
  type: feedback
---

Before starting a new chunk of work, make sure the previous work is committed. When something is finished, offer to commit it. Do not push to GitHub until the user says so.

**Why:** The user asked for "commit before continuing" twice: before moving the project into the repo and before starting new features. Pushing has never been approved.

**How to apply:** At the end of a feature, list what is uncommitted and offer a commit. Commit only when asked. Ask before `git push`.
