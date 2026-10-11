# Shader effect constructor registration

`RPF.ShaderEffectTypeRegistry` is an additive RPF API for preserving the exact
constructor metadata used by `ShaderEffect`'s inherited clone implementation.
Register each concrete custom effect with
`ShaderEffectTypeRegistry.Register(typeof(CustomEffect))`, and set the
`RPF.ShaderEffectReflectionFallbackEnabled` runtime host configuration option to
`false` with `Trim="true"` when publishing Native AOT. Both public and private
parameterless constructors are supported. Registration does not invoke a constructor.

The default reflection fallback retains ordinary WPF-style construction for
unregistered types. Registered-only cloning rejects a missing exact registration
with `InvalidOperationException`. An effect that overrides `CreateInstanceCore`
continues to supply its own construction implementation.

The main fixture references the source PresentationCore project. Its three TUnit
tests exercise a private constructor through all four Freezable clone variants,
check copied padding and frozen state, reject invalid/unregistered types, and
check missing-constructor and throwing-constructor exceptions. Managed runs pass
on Windows and Fedora 45 (3/3 on each), with zero build warnings or errors.

Publish with `dotnet publish validation/ShaderEffectAot/ShaderEffectAot.csproj
-c Release -r win-x64 -m:1 -p:MinVerVersionOverride=0.1.0` (or `linux-x64` on
Fedora), then run the generated native executable. The fixture enables AOT and
strict compiler, trimmer and native compiler warnings as errors in its project.

Full-framework strict native publication fails on both Windows and Fedora 45 in
existing generated XAML metadata roots: `System.Type.MakeArrayType` and
`MakeGenericType` (`IL3050`, `IL2026`), reflection over annotated `System.Type`
members (`IL2111`), and `ArrayExtension.ProvideValue` calling
`ArrayList.ToArray(Type)` (`IL3050`). Those errors are retained; no warnings are
suppressed. The full-framework native executable was not produced or run.

`RegistryNative` isolates the exact production registry source in a small library
with a minimal shader base-type stand-in. Its separate TUnit native consumer
checks that dynamic code is unavailable and the reflection fallback is disabled,
then tests private constructor activation, missing registration, invalid
registration and exception wrapping. This tests the registry's AOT metadata
contract; it does not test real Freezable cloning or the complete framework under
Native AOT. The source-linked library uses the same ordinary library compilation
model as PresentationCore, while native publication performs strict trim/AOT
analysis of the consumer and its library.

The bounded native fixture publishes successfully with strict warnings and passes
2/2 tests on Windows and Fedora 45. It retains documentation generation but sets
`PublishDocumentationFile=false` for the test executable: the Fedora SDK otherwise
tries to copy an XML file from a managed output directory absent during native
publication. This changes publication content only and suppresses no diagnostics.

For the managed framework check, build the main fixture with `-p:PublishAot=false`
and run its generated executable. For the bounded native check, publish
`validation/ShaderEffectAot/RegistryNative/RegistryNative.csproj` and run the
published executable. Windows uses SDK 11.0.100; Fedora 45 uses the available
11.0.100-rc.3.26522.148 SDK, both targeting net10.0. macOS has not been verified.
