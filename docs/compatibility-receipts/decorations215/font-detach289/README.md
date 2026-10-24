# Run split inherited-font ownership, increment 289

This tested increment separates physical text-container ownership from logical inheritance. It remains part of the incomplete document/WPF parity task.

A split clone owns transferred characters before its cached Text property initializes. Inherited formatting publishes sequentially during logical detach and reattachment; an observer failure stops that phase. Committed inherited values remain observable when descendant publication is interrupted. Fresh and retained pointers still belong to the physical host while logical Parent and Paragraph are null.

A retained child can subsequently accept pointer insertion, CLR assignment, direct SetValue and SetCurrentValue. The text journal uses actual prior physical characters, rather than an uninitialized cached Text value. Initial equal-empty assignment keeps the physical characters, matching WPF; empty replacement, ClearValue and pointer deletion after a nonempty replacement clear them.

## Current validation

Strict Debug net10.0 and net11.0 Presentation builds and dependencies report zero warnings/errors. Per TFM, six disjoint Presentation groups pass 2943 cases, the new font and edit tests add nine, and seven relevant Skia classes add 41. That is **2993 per TFM, 5986 executions, zero failures/skips**. [test-summary.json](test-summary.json) records filters, expected counts and actual summaries. Final copied PresentationFramework DLLs in both test consumers match the corresponding product DLL.

The initial two font tests failed before implementation. The final identical net10 test DLL also ran against the preserved framework from before the buffer correction: five of six buffer tests failed, with initial empty assignment passing. Restoring the final framework made all six pass. Exact test/framework hashes and both outputs are archived under final-parent/buffer-*; no assertion or final test binary changed between these red/green executions.

A fresh nine-case net10 Cobertura run was inspected once through the Mtpunittest MCP class query. It covers current changes but is not a full union or patch gate. The older 328-case reports and coverage remain historical under initial-implementation/. All assertions are awaited TUnit assertions. Native console programs record observations; they run outside repository imports against genuine WPF 10.0.13 and raw RPF DLLs.

## Native and Linux evidence

The final inherited-font oracle matches all 16 native WPF font/text callbacks. Early failure 1 and 2 traces match exactly, including exception identity, physical ranges, empty initial clone Text and the descendant font cache frontier (clone 40 while source is 12 after failed source publication).

Eleven scoped linux-x64 NativeAOT programs publish and exit zero. Ten complete traces match native WPF after line-ending normalization: 65/46/18/150/9/8/6/16/3/4 lines, 325 total. The added nine-scenario post-failure edit oracle matches child cached values, physical child ranges and host text. Its eight unread-parent cache differences remain visible in [native-post-edit.txt](native-post-edit.txt), [rpf-post-edit.txt](rpf-post-edit.txt) and the Linux trace. Do not describe all eleven outputs as completely matching.

[linux-comparison.json](linux-comparison.json) and [parent-verification.json](parent-verification.json) retain the exact scope. Detailed publish warnings remain archived: no warning points at the changed Documents/TextBlock paths, but framework trimming warnings elsewhere remain. No warning-free or complete NativeAOT support is claimed. The binding local-value fixture uses its previously explicit application reflection root; general reflective binding trimming remains open.

[linux-verify.sh](linux-verify.sh) is an operational overlay harness for the existing RPF-Fedora45 snapshot at /root/rpf-cleanup-validation, running as normal user rpf. It overlays the changed/current Documents and TextBlock sources and builds Release/net10 PresentationFramework with existing reference outputs. This is not a full rebuild of every current source on Linux or a portable provisioning script.

## Mandatory next work

The deferred Run.Text current-value mechanism remains absent. Native effective getters cache a deferred value; ReadLocalValue, local enumeration and GetValueSource do not cache it. Local APIs still evaluate the deferred current projection. Native reports Local, expression=false, coerced=true and current=true. [DeferredReadOracle.cs](DeferredReadOracle.cs) and its native traces establish this distinction. The required implementation is a genuine internal deferred-current entry integrated with existing WindowsBase modifier/publication machinery and independently authoritative physical Run storage, without new public API, expression substitution, read flags or fabricated callback OldValue.

A locally formatted source can produce native Text OldValue=a, NewValue=a after physical splitting, while RPF retains abcd->a. Equal SetCurrentValue after replacement also resets a native retained anchor to offset zero, while RPF leaves it at one; [native-equal-current-anchor.txt](native-equal-current-anchor.txt) and its RPF countertrace remain explicit. The pointer-edit regression deliberately reads Source.Text before editing: native caches abcd in that case. Unread-parent behavior is the separate unmatched counterexample, not a passing legacy expectation.

Physical lift failure 4 is also unresolved: native has source.Parent=null, empty source.Text and host bcdRN; current RPF retains source.Text abcd and projects abcdbcdRN. Native transient Paragraph.Inlines enumeration throws InvalidCastException; RPF exposes two Runs. Preserve first-failure semantics while implementing that frontier. Ordinary detached pointers, broader context callbacks, deeper reentrant editing, Span serialization, exact collection API and full WPF/NativeAOT compatibility remain incomplete.

## Reproduction and retained evidence

Build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj with -c Debug -f <tfm> -p:RPFPlatformTargetFrameworks=<tfm> -m:1 -nr:false. Execute its fresh DLL with --treenode-filter <filter> --progress off --no-ansi, using test-summary.json. The extra filter is /*/*/(TextBlockFontDetachTests|TextBlockFontEarlyFailureEditTests)/*. Skia uses its separate project/DLL. Copy only one selected oracle source into a scratch directory with NativeOracle.csproj or RpfOracle.csproj; supply an absolute FrameworkDllDirectory for RPF. Do not compile all loose oracle entry points together.

identities.tsv hashes current source, probe and Windows binary inputs. evidence.zip losslessly preserves 150 members: 47278207 original bytes compressed to 2059536 bytes. Every member was read back and SHA256 checked. evidence-manifest.tsv hashes each member; evidence.sha256 hashes the archive. Initial implementation records, pre-buffer parent validation, final parent diagnostics and normalized-input originals remain distinguished inside the archive. Frozen binaries remain in ignored scratch artifacts. Published loose probe text uses LF; original executed input bytes remain archived when normalization changed them.
