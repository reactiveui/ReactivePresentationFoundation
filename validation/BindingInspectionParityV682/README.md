# Binding inspection caller

`Shared/Caller.cs` is compiled unchanged by `Genuine/Genuine.csproj` against Microsoft WPF references and by `SourceSdk/SourceSdk.csproj` against RPF. `Focused/Focused.csproj` runs its five entry points under the portable runtime: ordinary, visual and content targets, null guards, and physical foreign-thread access. Each successful entry returns 31.

The caller checks supported `OneTime`/`OneWay` authored definition identity, installed expression identity, an unrelated property, `SetCurrentValue`, replacement, `ClearBinding`, `ClearValue`, and replacement with a normal value. `Metadata/Program.cs` compares selected public XML/PE names, flags and parameter shapes and separately reports raw type owners. It does not establish strict physical assembly identity.

Build the product dependencies before the portable fixture. The recorded focused run used the actual product project reference with normal dependency builds. Build the genuine project with Release, nullable analysis and warnings as errors; its `RecordReferences` target retains the actual reference paths. Compilation against Microsoft references is not native execution. The source SDK fixture uses explicit physical references; it does not test implicit package selection.

The [2026-10-17 evidence capsule](../../docs/validation/binding-inspection-2026-10-17/README.md) retains source, actors, logs, metadata and changed-line coverage. The initial product build and initial focused build failed and are retained as failed history; they do not waive acceptance checks. Native WPF exception ordering and behavior remain unverified. This fixture does not expand aggregate bindings or establish full `BindingOperations` parity.
