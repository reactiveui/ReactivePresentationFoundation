# Control gallery

An ordinary WPF application demonstrating the controls currently supported by the portable XAML compiler: Grid, StackPanel, Border, TextBlock, Label, TextBox, CheckBox, Button, ItemsControl, ContentControl, ContentPresenter and UserControl.

Type into the editor to update its bound preview, disable the action to exercise a named template trigger, and add drafts to the observable collection. Refresh the live binding diagnostics to inspect the installed two-way and one-way definitions, verify bound dependency properties, and demonstrate that `SetCurrentValue` preserves the editor binding. The sample uses two-way bindings, binding introspection, current-value updates, focus styling, implicit and explicit styles, data templates, template bindings, wrapped text and dynamic resources.

The application project differs from `ControlGallery.csproj.before` only by replacing `Microsoft.NET.Sdk` with `RPF.Sdk`. Both native WPF and portable builds use the same XAML and C# sources. This is a gallery of the implemented subset, not a claim that every WPF control is supported.

Run the repository smoke command to publish both backends, compare the SDK-only project change, and execute the TUnit checks. `RPFAdvancedProbeSource` adds test-only startup instrumentation; normal application builds do not include it. The probe inserts synthetic committed Unicode text through the control input pipeline; it does not inject operating-system keys.
