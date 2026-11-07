# Framework element factory constructor registration

`FrameworkElementFactory` uses ordinary reflection when `RPF.ReflectionFallbackEnabled` is enabled.
When that switch is disabled, register every exact element type used by a factory before loading a
template, including child factories:

```csharp
RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(MyElement));
```

Registration preserves the public parameterless constructor and retains the normal
`Activator.CreateInstance(Type)` exception behavior. Missing registrations fail explicitly and can
be added before retrying. The switch is disabled by the RPF build assets for trimmed and Native AOT
publishes. Factory element types are not automatically discovered by this registry.

This source-linked fixture exercises the registry with a registered-only guard under strict Native
AOT. `validation/FrameworkElementFactoryRegistration` separately exercises real templates in a
managed registered-only process. Neither fixture establishes Native AOT support for the complete
template or folder-dialog pipeline.

On Fedora WSL, the focused strict Linux x64 Native AOT publish and all three registry tests passed.
The managed real-template fixture passed on Windows and Linux. A forced reanalysis of the folder
dialog smoke on the synchronized `cc7c54e1c` snapshot with this change applied reported 360 analysis
errors instead of 361; the former factory-construction `IL2077` was absent. The full publish still
failed and did not verify a new executable. macOS x64 cross-compilation passed on Windows; native
macOS execution was not tested.
