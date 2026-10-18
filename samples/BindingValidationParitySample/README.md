# Binding validation parity sample

This project is one shared WPF source tree that runs as Microsoft WPF on Windows, Portable RPF on Windows, and pure Portable RPF on Linux through X11 or native Wayland.

It adapts the official Microsoft WPF `BindValidation` and `BusinessLayerValidation` patterns into a composed, deterministic scenario. The sample exercises:

- a custom `ValidationRule` that rejects raw nonnumeric and out-of-range input before source mutation;
- accepted inclusive minimum and maximum boundaries;
- `IDataErrorInfo` validation after the source value has been published;
- two simultaneous `INotifyDataErrorInfo` errors, stable one-error removal, and asynchronous recovery without value mutation;
- setter exceptions captured through `ValidatesOnExceptions` and transformed by `UpdateSourceExceptionFilter`;
- attached `Validation.HasError` and `Validation.Errors` state;
- bubbling `Validation.Error` added/removed events at the containing `Window`;
- a `Validation.HasError` style trigger plus a durable inline error message in a reusable `UserControl`;
- canonical nested `<Binding>` property-element compilation plus a keyed Binding resource whose ordered `<Binding.ValidationRules>` collection is created entirely in shared XAML;
- WPF-compatible implicit `int`-to-`string` conversion for a direct `TextBlock.Text` binding without an application converter;
- recovery that clears both expression and attached element state.

Run with `--full` or set `RPF_VALIDATION_PARITY_SCENARIO=full` to execute every transition. A successful run ends with a visible `PASS` receipt containing `xaml-object=True`, `custom-rejected=True`, both boundary results, business-layer source publication and recovery, `notify-multiple=True`, `notify-delta=True`, asynchronous recovery, exception rejection and recovery, and `events=5/5`.

The portable implementation currently exposes `Validation.ErrorTemplate` and validation adorner-site properties for API compatibility, while this sample deliberately uses a style trigger and inline feedback so the visible result is identical on every backend. Rendering WPF's default out-of-band adorner overlay is a separate portable overlay-layer capability; it is not classified as Windows-only.

This sample validates the single-binding pipeline. `BindingGroup` and transactional multi-binding or row-level validation remain a separate portable framework gap; they are not Windows-only and are outside this sample's parity claim.

The age Binding, converter reference, and custom rule are declared once in shared XAML. The portable compiler now supports keyed Binding resources, canonical dependency-property `<Binding>` object elements, ordered `<Binding.ValidationRules>` population, custom rules with scalar properties, the public framework data/exception rules, and the same Binding options already accepted by inline markup. Arbitrary Binding child properties such as `<Binding.Converter>` and the wider WPF Binding option surface remain future compiler work; use supported attributes and resources for those values.

Native Direct3D sharing, HWND/`VisualTarget` hosting, Windows shell integration, COM/OLE, and Windows UI Automation remain Windows-only and are outside this sample.
