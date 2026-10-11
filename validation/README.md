# Validation

Completed validation work is recorded in the [catalog](COHORTS.md): one row per cohort with what it checked, where a longer record exists, and the commit to recover its sources from. The harness folders of completed cohorts are not kept in the working tree; they are in the Git history. Read the catalog before starting new validation so that work already done is not repeated.

What remains in this folder:

- [COHORTS.md](COHORTS.md): the catalog, and the rules for adding to it.
- [current/](current/): the summaries of the last full retest: [cleanup](current/cleanup.md), [Windows](current/windows.md), [Linux](current/linux.md) and [Fedora KDE WSL2 setup](current/wsl2.md). They distinguish completed tests, failures, skips and remaining work.
- Folders that a test project, a library project, a workflow or a script still uses (oracle sources and fixtures compiled into `tests/`, bitmap and font fixtures, the Windows capture workflow), and the Native AOT publish fixtures (`*Aot`), which are run again when the code they cover changes. The catalog lists each with its purpose.
- `wsl2/`, `SetupWsl2.sh`, `ConfigureWsl2.sh`, `VerifyWsl2.sh` and `RunLinuxSession.sh`: the repeatable Fedora 45 KDE test machine. Start with the [Windows WSL2 setup guide](../docs/fedora-wsl2-setup.md).

Historical PASS, HOLD and failure observations refer to their original source commits and environments. They establish scoped evidence, not complete WPF, Native AOT, rendering or platform support. Current acceptance requires freshly built tests and explicit platform probes; keep new results under the ignored `artifacts/` folder.
