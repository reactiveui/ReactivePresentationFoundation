# Registered XAML dependency-property field lookup

The XAML object writer resolves a markup extension's target property by looking for a public static `<Name>Property` field on the runtime target type, or on the declaring type for an attachable member. The normal reflection path remains enabled by default.

Trimmed and Native AOT applications can opt into registered-only lookup at publish time:

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled" Value="false" Trim="true" />
```

Register every exact runtime target type and attachable property declaring type needed by the writer before lookup:

```csharp
RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(MyControl));
```

Registration preserves public fields and does not eagerly initialize the owner. Lookup uses the original reflection overload and binding flags, including inherited and hidden fields; missing registrations throw when lookup is required. Ordinary properties and fields with other types still follow the writer's existing fallback behavior. The generator registers nameable types passed directly to the framework's `GetXamlType(typeof(T))` overload, as well as directly constructed reference-type roots and stable-local constructions assigned to `XamlObjectWriterSettings.RootObjectInstance`. The generated initializer is guarded by this switch. Indirect lookups, replaceable or runtime-selected owners, derived types and other paths can still require manual exact registrations. If the switch changes after module initialization, register explicitly. Preserving fields may expose further trimming or Native AOT diagnostics.

The focused fixture tests generated and manual registration, inherited, hidden and missing fields in strict Linux Native AOT. Integration fixtures test manual and generated dependency-property registrations and ordinary CLR targets through the real writer on Windows and Linux; the fallback fixture tests default reflection. These checks do not establish complete XAML or folder-dialog Native AOT support.

A clean Fedora folder-dialog publish at commit `7b3aa34ac` failed with 353 emitted IL analysis-error lines, including two from writer dependency-property field discovery. An incremental publish of that snapshot with this change and the field reflection switch disabled emitted 351 such lines and no longer reported those two diagnostics. Other diagnostics remain and no dialog executable was verified; the incremental snapshot reused managed build outputs.
