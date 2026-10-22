# Arc sweep validation — 22 October 2026

All 95 selected Linux net10.0 geometry/drawing cases pass without failures or skips,
including five new sweep-direction cases. Both valid directions work through the
constructor/setter; invalid constructor, setter and SetValue inputs throw. Rejected
assignments preserve effective/local state and produce no Changed event.

The product assemblies built successfully in the initial full build. That build
identified one test analyzer error requiring a static lambda. After correction,
the presentation-test build with BuildProjectReferences=false passes with zero
warnings/errors. Both build logs are retained. No suppression was introduced.

The scoped ArcSegment declared-accessible surface has no missing/extra rows against
genuine WPF 10.0.13. It excludes most attributes, recursive annotations and runtime
behavior. The adjacent C# auditor uses the argument conventions from the
[text-run receipt](../text-run-contracts-2026-10-22/README.md); its embedded caller
is general coverage rather than an arc runtime comparison.

See [behavior and pinned source](../../arc-sweep-validation.md). These checks execute
RPF on Linux and inspect WPF references/source; they do not execute Windows WPF or
certify full arc/geometry compatibility.
