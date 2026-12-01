---
name: feedback-test-cadence
description: "Don't run the full PlayMode suite (about 3.5 min) for small tweaks; only once in a while or when a feature is added"
metadata:
  node_type: memory
  type: feedback
  originSessionId: d31fd6f8-6ec1-4baf-9211-2f743a9736dc
  modified: 2026-12-01T12:30:45.952Z
---

Don't run the full PlayMode test suite for small changes (a tuning number, a share, a doc). Run it once in a while, or
when a feature is added. The user stopped a full run for a one-number change (the air combo's fall share, 2026-12-02):
"otherwise it just takes way too much time".

**Why:** the full suite takes about 200 s and holds the editor in play mode, so the user can't play meanwhile.

**How to apply:** for a tweak, compile (and rebuild if assets need it), and at most run the one test class that covers
it (`--filter`); say in the report that the full suite wasn't run. Run the full suite for a new feature or system, after
a batch of changes, or before a commit that bundles several of them. This overrides the verify skill's "run the whole
suite before finishing" for small changes. Related: [[feedback-live-check-guard]].
