# Agents

- Whatever is unclear is a question to the owner in the conversation, never a GitHub issue, each
  its own message with a `PushNotification`. The task it concerns waits for the answer; other work
  goes on. A subagent returns its question; the orchestrator asks.
- Delegate every change to the repository; the main thread orchestrates and keeps the results.
- A larger change starts with a proposal the owner approves; the approved proposal is the plan.
  A screen change is designed on the design canvas first. One model plans, another implements.
- Every subagent that writes to the repository gets `isolation: "worktree"`, with its own `.env`
  copy, port and database (run-app skill); scratch files go under the session scratchpad. The
  main checkout never holds a delegated branch, `--ignore-other-worktrees` included.
- Search the repository with `Grep`, `Glob` and `Read`, never the shell; the shell runs `git`,
  `gh` and the commands that build, run or change something.
