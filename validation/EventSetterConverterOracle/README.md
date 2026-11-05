# EventSetterHandlerConverter genuine WPF oracle

Runs TUnit against genuine WindowsDesktop 10.0.13, with repository analyzers and warnings as errors. Both runtime frameworks are pinned to 10.0.13 and runtime roll-forward is disabled. No RPF projects are referenced.

```powershell
dotnet run --project validation/EventSetterConverterOracle -- --report-trx
```

Observed contract:

- Public sealed System.Windows.Markup.EventSetterHandlerConverter derives from TypeConverter and has a public parameterless constructor. It overrides CanConvertFrom(ITypeDescriptorContext, Type), CanConvertTo(ITypeDescriptorContext, Type), ConvertFrom(ITypeDescriptorContext, CultureInfo, object), and ConvertTo(ITypeDescriptorContext, CultureInfo, object, Type).
- CanConvertFrom accepts only string, even without context; CanConvertTo always returns false.
- ConvertFrom validates null context before null source, with ArgumentNullException parameter names typeDescriptorContext and source respectively.
- Non-null custom contexts are rejected with ArgumentException(typeDescriptorContext) before any GetService call. Supplying service provider interfaces does not grant access: WPF checks the exact internal System.Xaml ServiceProviderContext runtime type.
- ConvertTo throws NotSupportedException for a string destination, even for null value/context; a null destination produces NullReferenceException from TypeConverter.GetConvertToException.
- Genuine XAML binding trims the handler name, uses case-sensitive matching and binds public, private, inherited public, inherited protected and inherited private instance methods.
- A normal static (object, RoutedEventArgs) handler, missing method, incompatible signature, empty name and wrong-case name fail with XamlParseException wrapping ArgumentException.
- Handler before Event fails with a raw NullReferenceException because conversion dereferences the not-yet-assigned Event. Event before Handler succeeds.

Successful and failed XAML details are written to bin/Debug/net10.0-windows/handler-*.txt. TUnit TRX and HTML reports are under the same directory's TestResults folder.

Windows execution only. Linux and macOS cannot run genuine WPF. This oracle makes no Native AOT claim. The available Mtpunittestmcp server exposes coverage inspection only; its project-coverage call cannot inspect genuine WPF without an instrumented Cobertura report.

Verified 2026-11-05 on Windows: 13 tests passed, 0 failed, 0 skipped (776 ms). Build completed with repository analyzers and warnings as errors, without suppressions.

Trusted-context extension verified 2026-11-05: a genuine markup extension receives MS.Internal.Xaml.ServiceProviderContext. Direct ConvertFrom with integer source 42 throws NotSupportedException with message `EventSetterHandlerConverter cannot convert from System.Int32.` for both EventSetter and Root targets. A string source `Handler` with a Root target throws NotSupportedException with message `EventSetterHandlerConverter cannot convert from System.String.`. These are direct conversion exceptions caught inside ProvideValue, without XAML exception wrapping. Reports are `trusted-{nonString}-{setterTarget}.txt` in the output directory.

Extended Windows verification: 16 tests passed, 0 failed, 0 skipped (1.004 seconds), with repository analyzers and warnings as errors and no suppressions.

## RPF comparison

`EventSetterHandlerConverterTests` exercises the same handler-binding, trusted
context, metadata, and error cases against RPF, including a parsed click handler.
On Windows and Fedora Linux, 22 focused tests and 53 existing event and button
regression tests passed on each platform. The Windows solution build and a
macOS-target cross-build passed with no warnings or errors; the tests were not
run on a macOS host.

The click event used in the comparison is registered with its WPF handler type.
Some other existing built-in events remain unregistered and cannot yet be used
with this text-XAML conversion path.

Handler names require method metadata at runtime, and `RoutedEvent` references
its converter by name. Trimmed and Native AOT execution of these paths has not
been verified; the current System.Xaml package blocks those publish modes.
