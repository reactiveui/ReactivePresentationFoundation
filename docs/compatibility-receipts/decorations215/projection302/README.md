# Binding local-value projection parity

This C# change exposes the installed local BindingExpression from ReadLocalValue and GetLocalValueEnumerator on legacy FrameworkElement bindings. It preserves current-value precedence, excludes template bindings from local expression slots, and snapshots binding identities before deferred callbacks can replace them. Internal resource-style cache keys continue to observe stored producer values. TextBlock baseline serialization follows native WPF's expression cast behavior.

## Evidence

- Twenty new TUnit cases cover resolved/unresolved bindings, pending Binding.DoNothing, current and coerced values, source updates, disposed installed bindings, captured enumeration, template exclusions, mixed current-only slots, provider reentry, text/baseline serialization and ancestor style changes.
- TDD: the initial local projection cohort failed two cases before the fix and passed all four afterward. The later consumer cohort failed three of six cases before its fixes and passed all six afterward. Existing raw-storage, effective-value and notification assertions remain independent of corrected public local-value assertions.
- Genuine native WPF probes on .NET 10.0.13 and .NET 11 RC3 supply nineteen semantic rows per target. Portable RPF probes match them on Windows and Fedora after normalizing object hash labels and omitting the native IsCurrent diagnostic from the still-incomplete DependencyPropertyHelper API.
- Strict whole-solution Release builds pass both targets on Windows and Fedora, with zero warnings/errors. Core/WindowsBase/Presentation cohort: Windows 13784 passed, 2 expected Linux-only skips; Fedora 13786 passed, zero failures/skips.
- Canonical verification: Windows 17261 passed, 30 expected skips; Fedora 17253 passed, 22 expected skips. Four Windows and two Fedora dashboard smoke routes pass five cases each. Both feeds verify thirty-nine package identities and eight framework assembly members against current build bytes.
- All twelve changed C# source files match Windows/Fedora bytes. Source hashes include normalized Git blob identities. Both archives were reopened and every member SHA-256 checked against their manifests.
- MTP inspected fresh raw Cobertura data. Added-line coverage is the union of raw line hits; raw branch results are retained without the automatic merger's branch-loss behavior.

## Reproduction and limits

Build with `dotnet build RPF.slnx -c Release -m:2 -nr:false --disable-build-servers -warnaserror --no-restore`. Run the three core test modules using `dotnet test --test-modules` with both target output paths, serialized modules and Cobertura collection. On Fedora use the private session wrapper and reviewed external Servo engine paths. Canonical verification uses fresh local packages followed by `dotnet run --file tools/Build.cs -- verify --skip-pack`; complete commands and output are inside final-evidence.zip. Native and portable probe sources/build commands and results are in native-proofs.zip.

The Fedora workspace is a source-synchronized existing mirror, not a fresh Git checkout. Native WPF ran on Windows; Linux runs are RPF comparisons against those observations. This receipt proves the stated projection and consumer cases, not complete WPF API/behavior parity, hardware support or full-framework Native AOT acceptance. Exact value-source helper APIs, other equality controls and allocation measurements remain queued. No new public projection API was introduced.
