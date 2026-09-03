# docs/ - the method this repo works by

Four documents, none of them about the app itself. They describe **how** work happens here; what the
tool does is in the root [README.md](../README.md), and what changed is in
[CHANGELOG.md](../CHANGELOG.md). Universal conventions are not restated in any of them - those live in
the SZA canon, referenced from [CLAUDE.md](../CLAUDE.md).

| Document | What it answers |
|---|---|
| [SPEC_LIFECYCLE.md](SPEC_LIFECYCLE.md) | How a ticket is born, moves and closes - one Markdown file per ticket, its status a line you keep honest. Tooling-agnostic. |
| [VALIDATION.md](VALIDATION.md) | What "done" means: the evidence ladder and the post-change discipline that a check passed **in this run**, not that it was intended to. |
| [CODE_QUALITY.md](CODE_QUALITY.md) | The anti-slop list - the patterns an assistant or a tired human emits that look fine and quietly rot the tree. |
| [AGENT_MEMORY.md](AGENT_MEMORY.md) | Persistent agent memory as a method: what survives between sessions and why a past decision went the way it did. |
