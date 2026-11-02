# Repository agent instructions

## Goal

Reach full WPF 10.0.13 public API parity in RPF, working on Windows, Linux and macOS.

## Work tracking

- [docs/missing-api-by-assembly.md](docs/missing-api-by-assembly.md) is the single list of work. It lists the WPF types RPF does not have, with their missing member counts.
- Pick the next entry from that list and implement it. Do not claim, lock, reserve, or hand off tasks. No coordination files, tokens, leases, or queues are used.
- When a type is complete (implemented, matches WPF, tests pass), remove its entry and recompute the table totals in the same commit.
- Other agents may be working in the repo. Read the current file before editing it. Never revert changes you did not make. Stage only the files you changed.

## Implementation

- Match the WPF public API exactly: names, signatures, dependency properties and routed events. Extra RPF features must be additive and documented.
- Choose the implementation in this order:
  1. Native AOT-compatible C#.
  2. Standard C# where AOT-incompatible code is unavoidable.
  3. Rust only for operating-system interactions that C# cannot reach. Keep Rust behind a C# interface.
- Prefer composition over inheritance.
- Fix analyzer findings in code. Suppress one only when the WPF contract requires it, and give a justification. If unsure, ask the user.
- Avoid Python and Node.

## Tests

- Add tests for every new or changed behavior.
- Use TUnit, with TUnit assertions only.

## Platforms

- Target Windows, Linux and macOS.
- Verify on Linux and Windows. macOS targets must compile where a macOS host or workload is available. State in the commit message which platforms were verified and which were not.
- Do not use GitHub Actions for local verification.
- Do not claim parity or Native AOT support for an area until its inventory entries are removed and its tests pass on the verified platforms.

## Commits and pull requests

- Commit to `main` until full WPF parity is reached.
- Use Conventional Commits for commit messages and pull request titles: https://www.conventionalcommits.org/en/v1.0.0/
- Use unsigned commits.
- One commit per batch: code, tests, and the updated inventory doc together.

## Tools

- Use skills and MCP servers when a task clearly needs them.
- Use sub-agents only for independent pieces of work. Do not use them to coordinate or reserve work.
- Treat memory and build caches as hints. Verify against the current source before relying on them.
