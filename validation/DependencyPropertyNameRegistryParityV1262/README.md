# DependencyProperty exact name registry prerequisite (V1262)

This C#-only cohort implements the internal canonical `DependencyProperty.FromName` lookup. Public converters and type-converter attributes are intentionally deferred to their own implementations. All registration and metadata calls in the fixture are statically typed public WPF API calls; reflection invokes only the real internal `FromName` method because it has no public lookup API. No field probing or private-state mutation substitutes for the lookup.

## Canonical source

The complete `dotnet/wpf` `v10.0.0` source and MIT license are retained in `records/`:

- Source: https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/DependencyProperty.cs
- Source SHA-256: `388074493afec6d0bc5318edf4849b25ec06d224e2f81624d2e53772ef48ae2f`
- License: https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT
- License SHA-256: `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`

Relevant canonical scopes: RegisterCommon lines 249–313; AddOwner lines 730–772; FromName lines 959–985; constructor/strong registration inventory lines 1052–1094 and 1166–1169. The full file was reviewed, including registration wrappers, metadata setup/application, key equality and lifetime.

## Behavior and boundaries

The exact `(owner Type, ordinal name)` dictionary retains successful registrations. `FromName` validates name then owner, initializes the requested type before looking it up, and repeats through base types including `object`, returning immediately on the first match. Fieldless registrations work. A derived registration shadows the same name on a base type. Only Register-family operations and AddOwner publish names; OverrideMetadata does not.

AddOwner follows canonical behavior: null metadata is optional, an owner with existing metadata can be added without replacing that metadata, and read-only properties accept owners when no metadata override is requested. Duplicate exact owner/name registration is rejected before metadata application, with no parameter name on the duplicate ArgumentException. Existing RegisterCore argument validation order, initial metadata application/read-only authority, and failure-before-publication behavior are retained.

Canonical locking uses one lock for the duplicate check and a later lock for publication; callbacks run between these scopes. A registration that starts while an earlier registration's metadata callback is running can succeed, and the last publication replaces the indexed value. AddOwner has the same behavior. The fixture explicitly checks these races; no pending-name reservation or stronger atomicity policy was introduced. The successful-registration inventory keeps both successful identities alive, even when only the last is returned by name. RPF's existing failed-metadata atomicity and metadata model remain unchanged; this cohort does not attempt to replace the complete WPF metadata implementation or its failure side effects.

The metadata-default snapshot inventory now strongly retains successful registrations, and supports added owners without manufacturing metadata entries. Existing metadata overrides still participate in metadata-default snapshot applicability; that internal snapshot behavior is separate from name ownership.

## Fixtures

- `Genuine/RegistryGenuine.csproj`: compiles `RegistryCalls.cs` against the Microsoft Windows Desktop reference assemblies.
- `SourceSdk/RegistrySourceSdk.csproj`: compiles the identical caller through the actual source SDK. Supply `RpfRuntimeDirectory` and `RPFCompilerPath` for a frozen producer cohort containing this implementation.
- `Observer/RegistryObserver.csproj`: loads the selected fixture in an isolated assembly load context against the supplied runtime. Invoke `<runtime-directory> <fixture.dll> <method>`. Success marker is `31`.
- `tests/RPF.WindowsBase.Tests/DependencyPropertyNameRegistryTests.cs`: direct focused TUnit tests; only internal lookup is reached through a bound reflection delegate.

Run `RunAll` once in a fresh process/context, or run each method in a fresh context: `FieldlessAndShadowing`, `OwnersAndOverrides`, `RegistrationFailures`, `LazyInitialization`, `Lifetime`, `ConcurrentPublication`, `ConcurrentOwnerPublication`. `Common` aliases `RunAll`. Repeating methods in the same context intentionally violates canonical unique registration names.

The fixture covers exact lookup, ordinal case, null/empty/whitespace lookup inputs, object fallback, interface/value misses, inherited fieldless names, same-name shadowing, attached/read-only registrations, added owners with and without metadata, unrelated metadata-only types, duplicate/invalid/null owner cases, metadata application and validation failure, callback reentry, initializer ordering and exception propagation, strong identity/default/metadata/collectible-owner lifetime, and deterministic canonical concurrent publication.

Coverage scope must include every new method in `DependencyProperty.NameRegistry.cs`, both complete AddOwner overloads, the complete modified RegisterCore, CaptureApplicableDefaults, and AppliesTo. Existing registration/default/metadata cases remain relevant; root owns execution, analyzer feedback, source and genuine-consumer verification, coverage evidence and Git integration. No build/test results are claimed by the implementation agent.

## Existing test conflicts reported to root

`DependencyPropertyIdentityTests.NumericIdentityDoesNotRetainDeadRegistrations` expects collection and directly contradicts the selected strong canonical lifetime. `DependencyPropertyMetadataTests` registers the same `Counter` name on the same `OriginalOwner` in three distinct tests. Canonical duplicate rejection requires independent fixture names or owner types. These existing tests are not modified by this implementation cohort.

## Accepted recovery-v1271 evidence — 2026-10-17

The [sealed dossier](../../docs/validation/dependency-property-name-registry-2026-10-17/README.md) supersedes the implementation-only status above. Registry-second passed all 17 focused tests with a bounded exit 0, no timeout/error; complete changed-method scope reached 67/67 executable lines and 32/32 branches. The earlier 31/32 branch coverage failure remains in history. The corrected strong-lifetime oracle and independent repeated registration names are retained in the frozen tests.

`SourceSdk/RegistrySnapshotCalls.cs` adds the RPF snapshot regression and an owner/name collision check. The genuine RegistryCalls fixture compiled against official Microsoft WindowsDesktop 10.0.13 references. The identical public caller also compiled through the real RPF SDK; RunAll returned 31. A separate good-actor SnapshotMetadataCallbackTermination run returned 31 after strict restoration. The negative control used a separate mutant actor with an outer RegistrationGate held across metadata access: the mutant built successfully and the bounded observer exited 2 with TimeoutException, without a launcher timeout. The real operation calls CanFreeze before CloneCurrentValue; the error's Clone wording describes the whole callback sequence.

The frozen actor has six verified modules and 1,051 PDB/source documents. Sources, receipts, fixtures, guidance, history and verification tool sources are archived without DLL/PDB or bin/obj output. See the [behavior guide](../../docs/dependency-property-name-registry.md) for lookup, publication races, lifetime and lock boundaries. No official Windows runtime execution or full dependency-property/style/binding parity is claimed.
