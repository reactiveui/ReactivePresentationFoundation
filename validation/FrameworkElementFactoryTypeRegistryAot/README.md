# Framework element factory constructor registration

`FrameworkElementFactory` uses ordinary reflection when `RPF.ReflectionFallbackEnabled` is enabled.
The RPF generator registers directly named `typeof` arguments to factory constructors and direct
assignments to the factory's `Type` property. Generated registrations are available even if the
reflection switch is disabled after module initialization. When the switch is disabled, register
other exact element types before loading a template, including child factories:

```csharp
RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(MyElement));
```

Registration preserves the public parameterless constructor and retains the normal
`Activator.CreateInstance(Type)` exception behavior. Missing registrations fail explicitly and can
be added before retrying. The switch is disabled by the RPF build assets for trimmed and Native AOT
publishes. Runtime-resolved types, including BAML factory types, are not discovered by this generator;
inaccessible and open types require explicit registration in an accessible scope. Module initializer
ordering is unspecified, so code loading templates in another initializer must ensure registration
has occurred first.

This source-linked fixture also checks `TextElementSplitTypeRegistry` with minimal run and span contracts. The
generator registers nameable concrete source declarations and directly constructed closed subtypes without creating
them. Other exact runtime types need `RPF.TextElementSplitTypeRegistry.Register(typeof(MyRun))` before registered-only
splitting. The fixture checks generated and explicit registrations, late failure for missing or throwing constructors,
and retry after a missing registration. Open, inaccessible, alias-only and indirectly supplied types may need explicit
registration; module initializer ordering is unspecified. Managed custom-run and custom-span tests exercise real
editing; this fixture does not establish full Native AOT text editing support.

This source-linked fixture exercises the registry and generator with a minimal factory contract
under strict Native AOT. `validation/FrameworkElementFactoryRegistration` separately exercises real
templates in a managed registered-only process. Neither fixture establishes Native AOT support for
the complete template or folder-dialog pipeline.

On Fedora WSL, the focused strict Linux x64 Native AOT publish and all three registry tests passed.
The managed real-template fixture passed on Windows and Linux. A forced reanalysis of the folder
dialog smoke on the synchronized `cc7c54e1c` snapshot with this change applied reported 360 analysis
errors instead of 361; the former factory-construction `IL2077` was absent. The full publish still
failed and did not verify a new executable. macOS x64 cross-compilation passed on Windows; native
macOS execution was not tested.

After adding generated registrations, the source-linked Linux x64 Native AOT fixture passed four
tests, including construction through a generated registration. The managed template fixture and
the separate late-switch fixture cover the real framework path; they do not establish end-to-end
Native AOT template loading. Forced folder-dialog reanalysis on the same synchronized snapshot
still reported 360 analysis errors and none attributed to the new factory registration code; the
publish failed and no new dialog executable was verified.
