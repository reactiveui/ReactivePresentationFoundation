# Using Daybreak to improve RPF

This is a handoff for an agent working in an account with access to the OpenAI
Daybreak plugin. Use Daybreak to find, investigate and help fix security issues
in RPF while preserving WPF compatibility. Daybreak is a security workflow; it
does not by itself prove WPF API, behavior, visual or platform parity.

OpenAI describes [Daybreak](https://openai.com/daybreak/) as a Codex security
plugin for code scans, investigating findings and reviewing proposed fixes.
[Defense Factory](https://openai.com/daybreak/defense-factory/) can investigate
findings and prepare patches. [Red Team](https://openai.com/daybreak/red-team/)
is an optional, access-dependent feature for authorized application testing;
its current product description focuses on web applications. Check the actual
features and instructions available in the other account rather than assuming
that every feature or model is enabled.

## Before starting

1. Open the intended RPF checkout and read its current `AGENTS.md`,
   [missing API and behavior inventory](missing-api-by-assembly.md), and
   [validation catalog](../validation/COHORTS.md). Inspect `git status` and
   `git worktree list`; this repository may contain ongoing, uncommitted work.
2. Discover and follow the installed Daybreak plugin's current instructions.
   Use its actual UI or documented tools; do not invent commands or claim a scan
   ran if the plugin, repository connection, or required access is unavailable.
3. Scope investigations to RPF source and test applications that the owner has
   authorized. Preserve existing changes, avoid overwriting another checkout,
   and do not remove worktrees until their work is safely preserved and merged.
   Use synthetic inputs and isolated test data when exercising risky cases.

## Useful first investigations

Treat these as questions to investigate, not known vulnerabilities:

- Review runtime and compiled XAML/BAML parsing and resource loading in
  `src/RPF.System.Xaml`, `src/RPF.Xaml.Compiler`, and related readers. Look for
  unsafe handling of untrusted documents, paths, resource URIs, type resolution,
  deserialization, and denial-of-service inputs. Establish the actual trust
  boundary and expected WPF behavior before recommending restrictions.
- Review the Windows Shell, GTK and Cocoa file/folder dialog paths, including
  custom places, symlinks, path normalization, cancellation and races between
  validation and use. Compare observable behavior with the applicable WPF
  version and test on real platforms where possible.
- Review designer and build tooling under `Plugins/`, `build/`, and `tools/`
  for unsafe process invocation, project or package input handling, untrusted
  paths, dependency substitution, and generated-file handling.
- Review release and package ownership checks, including the current
  System.Xaml/WindowsBase permission forwarder and package-asset work. Check
  actual packaged files and dependency graphs, including no-build and custom
  asset paths. Inspect the current checkout first: candidates in worktrees may
  be uncommitted and may differ from `main`.

Use the plugin's scan or investigation workflow on a bounded area. For each
finding, record the affected revision and paths, the input and trust boundary,
the evidence and impact, a reproducible authorized test, and whether it is
confirmed, unconfirmed or a false positive. Avoid recording secrets or private
data in reports. If a proposed fix changes WPF-visible behavior, measure that
behavior against WPF 11 and document any necessary compatibility tradeoff.

## From finding to verified change

1. Reproduce the issue and add a focused regression test. Use TUnit and TUnit
   assertions; use the `Mtpunittestmcp` server for test coverage where available.
   Consult the validation catalog before creating a new oracle.
2. Fix the cause in code. Keep WPF's required API and behavior as the baseline;
   additional APIs must be additive and documented. Do not silence analyzers
   when the underlying issue can be fixed.
3. Run the relevant tests on Windows and Fedora 45, including real package or
   native UI checks when the finding involves those paths. Record skips,
   failures, host/runtime versions and limitations. Compile macOS targets when
   the required host or workload is available. Follow the performance and
   profiling requirements in `AGENTS.md` for executable changes.
4. Update [missing-api-by-assembly.md](missing-api-by-assembly.md) with the
   evidence and outstanding work. Do not remove an inventory entry or claim
   parity until its implementation and required platform tests are complete.
   Demonstrate applicable functionality in the showcase, the intended sole
   sample application.
5. Preserve unrelated work, stage only the intended batch, and follow the
   repository's current main-branch, Conventional Commit, pull and push
   instructions. Include verified and unverified platforms in the commit.

If Daybreak proposes a fix but cannot run a platform or test, retain the finding
and state the gap explicitly. Do not infer successful testing from a scan or a
generated patch.

The [9 December 2026 security review](daybreak-security-review-2026-12-09.md)
records two source-review findings and their fixes. Daybreak was not
available for that review; its findings are not described as scan results.
