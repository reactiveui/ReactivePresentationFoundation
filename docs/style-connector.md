# IStyleConnector

`System.Windows.Markup.IStyleConnector` declares one method in PresentationFramework:

```csharp
void Connect(int connectionId, object target);
```

Generated component code can implement this interface to connect an identifier to a constructed style or template target. The interface declares no implementation, inherited interfaces, properties, fields, or events. Its `target` parameter has the genuine reference's oblivious nullability contract; the declaration does not enforce a non-null target.

This addition supplies the interface contract only. It does not implement style BAML loading, event hookup, generated component code, or compiler support. Consumer-side tests demonstrate interface dispatch, identifier preservation, object identity, and a null target against the product assembly.

The complete declared contract matches Microsoft.WindowsDesktop.App.Ref 10.0.13 metadata. Two focused tests and an unchanged caller compiled against that genuine reference pass against the product on .NET 10.0.13. Strict builds also pass for net8.0, net9.0, net10.0 and net11.0 with zero warnings and zero errors. The interface has zero executable product lines, so line coverage is not applicable. See the [validation record](validation/style-connector-2026-10-17/README.md) for authority, raw comparisons, controls, build evidence, and scope limits.
