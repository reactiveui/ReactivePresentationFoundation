# SelectionChangedEventArgs evidence seal — 2026-10-17

Accepted cohort: recovery-v1271, .NET 10 only. This corrects the existing generated API and migrates the manually maintained class and delegate out of schema/selection-events.cs.template and schema/wpf-events.json. No full Selector/ItemsControl integration is claimed.

Accepted behavior: bounded launcher exit 0; four tests passed, none failed or skipped, no timeout/error. Official WindowsDesktop 10.0.13 compiled caller exit 0 against six physical application-directory RPF assemblies. ClosureGuard uses AppContext.BaseDirectory and Assembly.Load and checks physical locations; this is not an explicit AssemblyLoadContext loader. Official references are compile/metadata inputs, not a Windows runtime oracle execution.

Accepted coverage: 15/15 executable lines (100%) in the entire payload class file; zero reported branches (N/A). The delegate declaration is metadata-only with no executable sequence points, so coverage is N/A. The frozen manifest and scope preparation source retain this distinction. Class complete declared public/protected metadata: rawEqual=true, semanticEqual=true, 141 actual leaf mutation controls rejected. Separate complete delegate declaration comparison: rawEqual=true, semanticEqual=true, 143 actual leaf mutation controls rejected. Nullable attribute encoding alone is normalized, retaining effective nullability.

Strict framework third build and net10 facade build: zero warnings/errors. Six-module PDB identity and complete source proof passed for 1,051 documents. The archive retains full extracted document contents, identity receipts, original retained source tree, physical actor hashes, frozen harness, upstream guidance/license, product/schema sources and verification/coverage tool sources. No binaries, symlinks or bin/obj directories are included.

Historical framework first/second failures and the first focused-test build failure remain under history; they are not acceptance evidence. No other target-framework acceptance, Windows WPF runtime replay, whole-WPF parity or clean-main build is claimed.

SHA256SUMS authenticates every other archive member. The adjacent outer SHA256SUMS authenticates this README and evidence.tar.gz. Verification is read-only: extract to a temporary directory and run sha256sum -c SHA256SUMS there; verify the outer manifest in this directory. Original absolute receipt paths identify the captured environment and are not portable execution instructions.
