# RPF.Accessibility

This package copies RPF's UI Automation tree into a compact table. UI Automation is the tree that describes your UI to screen readers. Linux and other platform bridges read the table from their own threads.

## When you need it

You do not add it yourself. `RPF.Platform` and `RPF.Linux.AtSpi` bring it in.

The type you may set is `AccessibilityOptions`, the base of the Linux bridge options:

```csharp
using RPF.Linux.AtSpi;

var options = new AtSpiBridgeOptions { ApplicationName = "Notes" };
```

## Limits

- The package on its own does not talk to a screen reader.

## Documentation

- [Accessibility](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/accessibility.md)

## License

MIT license. External libraries keep their own licenses.
