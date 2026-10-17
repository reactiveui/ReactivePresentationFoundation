# CalendarDateRange evidence seal — 2026-10-17

Accepted cohort: recovery-v1256, .NET 10 only. The archive retains receipts, physical actor hashes, six-module PDB/source proof (1,047 documents), frozen harness, upstream guidance/license, the two product sources, original V1199 verification tool sources and coverage tool sources. No build artifacts or binaries are included.

Accepted behavior: bounded launcher exit 0, eight tests passed, none failed, no timeout/error; official-reference caller exit 0 against six physical application-directory actors. CallerHost Program ignores CLI arguments: ClosureGuard uses AppContext.BaseDirectory plus Assembly.Load and verifies physical loaded locations; this is not an explicit AssemblyLoadContext loader. Official WindowsDesktop 10.0.13 references are metadata/compile input, not Windows runtime oracle execution.

Accepted coverage: whole two files via harness/changed-lines.json, 40/40 executable lines and 14/14 branches, both 100%. Metadata: rawEqual=true, semanticEqual=true, 313 actual leaf mutation controls rejected. Strict framework third build and net10 facade: zero warnings/errors. No other target-framework acceptance is claimed by this seal.

History is deliberately retained: v1241 had five passing tests and 38/38 lines, 14/14 branches, but FAILED public-accessor CompilerGeneratedAttribute metadata equality. Its raw comparison and contract diff are not acceptance evidence. v1256 first/second framework build failures record style/canonical-delegate-suppression issues preceding the accepted third build.

PropertyChanged now forwards public accessors to a private field-like PropertyChangedCore event, retaining compiler atomic subscription updates while matching SDK public metadata. Three additional cases cover null/duplicate/removal subscriptions, reentrant invocation snapshots and concurrent add/remove. This does not assert fully synchronized date mutation.

System.Xaml receiver validation is separate and remains pending with one failing fixture; this Calendar seal does not accept it. This seal does not claim whole-WPF parity, a Windows-runtime replay, all-framework success or a clean-main build.

SHA256SUMS authenticates every other archive member. The adjacent outer SHA256SUMS authenticates this README and evidence.tar.gz. Verification is read-only: extract to a temporary directory and run sha256sum -c SHA256SUMS there; verify the outer manifest in this directory. Original absolute receipt paths identify the captured environment and are not portable execution instructions.
