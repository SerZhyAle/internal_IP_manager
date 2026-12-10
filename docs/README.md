# docs/ - the method this repo works by

None of these documents is about the app's features. They describe **how** work happens here and what the app
can touch; what the tool does is in the root [README.md](../README.md), and what changed is in
[CHANGELOG.md](../CHANGELOG.md). Universal conventions are not restated in any of them - those live in
the SZA canon, referenced from [CLAUDE.md](../CLAUDE.md).

| Document | What it answers |
|---|---|
| [SPEC_LIFECYCLE.md](SPEC_LIFECYCLE.md) | How a ticket is born, moves and closes - one Markdown file per ticket, its status a line you keep honest. Tooling-agnostic. |
| [VALIDATION.md](VALIDATION.md) | What "done" means: the evidence ladder and the post-change discipline that a check passed **in this run**, not that it was intended to. |
| [CODE_QUALITY.md](CODE_QUALITY.md) | The anti-slop list - the patterns an assistant or a tired human emits that look fine and quietly rot the tree. |
| [AGENT_MEMORY.md](AGENT_MEMORY.md) | Persistent agent memory as a method: what survives between sessions and why a past decision went the way it did. |
| [UI_DESIGN.md](UI_DESIGN.md) | The product's UI profile under the shared UI contracts: tokens, permanent variants, the command and settings inventories, and what the release run measures. |
| [SECURITY.md](SECURITY.md) | What the app can touch and send (permission and network inventories) and how it treats input it did not write. |
| [contracts/README.md](contracts/README.md) | The shared contracts this repo holds a role in, one pointer file each, and the contracts it declares no role in. |
| [DOCUMENT_REGISTRY.jsonl](DOCUMENT_REGISTRY.jsonl) | The registry of every maintained document in this folder: topic, area, change triggers, role. |

The built app's `--capture <folder>` harness (`src/UiCapture.vb`) writes the generated UI screenshots and
`report.txt` to the chosen folder. See [UI_DESIGN.md](UI_DESIGN.md#6-what-the-release-run-measures) for the release scenarios.

## Provenance of the four method documents

`SPEC_LIFECYCLE.md`, `VALIDATION.md`, `CODE_QUALITY.md` and `AGENT_MEMORY.md` are condensed local adaptations
of the same-named files in `kit/docs/` of the universal-agent-kit (kit commit `277aac7`, 2026-11-11), not
mirrors. They are 157, 104, 81 and 138 lines against the kit's 291, 417, 187 and 189, and they are not
refreshed from the kit: the universal evidence and ticket rules live in the canon, and these files keep the
form this repo works by, including the 5-second line between releases.
