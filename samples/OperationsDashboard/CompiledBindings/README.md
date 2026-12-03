# Compiled bindings showcase

This workspace in the Operations Dashboard showcase uses `x:DataType` and `{x:Bind ...}` with typed generated accessors. It targets .NET 10 and .NET 11.

Build RPF's local development packages first, following the repository's local SDK workflow, then launch the Operations Dashboard and open Compiled Bindings:

```powershell
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App/OperationsDashboard.App.csproj -f net10.0
```

The first name editor commits on LostFocus, matching the WPF default for `TextBox.Text`. The second commits on every change. The read-only greeting updates from model notifications. Buttons replace a nested address and the entire DataContext; the city display demonstrates unavailable/null fallback handling. The item template declares its own typed source. The session label uses OneTime.

The delayed note editor uses an ordinary two-way `Binding` with a 600 ms delay. Its readout shows the source value, so typing demonstrates coalesced updates alongside compiled bindings in the same workspace.

An ordinary XPath binding selects a message from an XML document. The adjacent button changes the document so the bound text updates through XML change notifications.

The asynchronous example uses an intentionally slow model getter to show the fallback while the value is retrieved away from the window's dispatcher.

The border background binds a nonvisual brush's Color to Accent. The adjacent TextBlock contains a bound Run, demonstrating inherited DataContext through inline content. Replacing the address also changes the accent color.

This is an RPF extension sample, so its compiled-binding markup requires the portable backend. Existing WPF application sources can continue using ordinary `{Binding ...}`. See [compiled binding documentation](../../../docs/compiled-bindings.md) for syntax and Native AOT boundaries.

To validate these same sources directly against the repository SDK without packaging a feed, run:

```powershell
dotnet build validation/COHORTS.md (cohort CompiledBindingsSample); license: third-party/dotnet-wpf/LICENSE.TXT -c Release -f net10.0
dotnet build validation/COHORTS.md (cohort CompiledBindingsSample); license: third-party/dotnet-wpf/LICENSE.TXT -c Release -f net11.0
```

The source adapter builds the XAML compiler as a tool dependency and imports the same SDK targets used by packaged consumers.
