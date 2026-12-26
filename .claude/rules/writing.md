# Writing

Applies to every text produced: documentation, AI instructions, code comments, commit messages,
pull requests, comments, issues, chat.

- Say it in the fewest words that still hold.
- Write plain declarative sentences. No metaphors, no aphorisms, no rhetorical structure.
- State what holds, not why. Give a reason only where the text misleads without it. An ADR
  states its reason and the alternatives it replaced.
- No filler: no recaps, no lead-in sentences, no narrating a diff in words.
- Report a verification by its result, not its protocol.
- Never write about mutation-testing a test, about how many rounds something took, or about
  what was removed and why.
- No tables of evidence, no pasted SQL, no pasted tool output.
- Comment code in one or two lines, only where the code cannot say it. Rationale goes in the
  commit message.
- An SDD states a product rule or a product limit, never how the code implements it.
- English: code with its comments, commit messages, pull request titles, script output, workflow
  step names and the AI instructions (`CLAUDE.md`, `.claude/**`). Czech: documentation, ADRs,
  SDDs, the vision and UI strings. Chat follows the user's language.
- A pull request description, a comment, an issue and every other GitHub text is English, then
  the same in Czech below a `---` line; a description's Czech part opens with its Czech title as
  a heading.
