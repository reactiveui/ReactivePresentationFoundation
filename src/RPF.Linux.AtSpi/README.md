# RPF.Linux.AtSpi

This package lets Linux screen readers read an RPF app. It serves the UI Automation tree over AT-SPI, the Linux accessibility service.

## When you need it

Set these properties in your project. `ReactiveUI.RPF.Sdk` then adds the package.

```xml
<PropertyGroup>
  <RPFBackend>Portable</RPFBackend>
  <RPFEnableLinuxAtSpi>true</RPFEnableLinuxAtSpi>
</PropertyGroup>
```

## Start the bridge

The property starts nothing. Call this from your application:

```csharp
using RPF.Linux.AtSpi;

AtSpiBridgeWatcher? watcher = await AtSpiBridgeWatcher.WatchAsync(
    Application.Current, new AtSpiBridgeOptions(), CancellationToken.None);
```

The watcher starts the bridge when a screen reader is turned on. Call `DisposeAsync` when your app exits. Use `AtSpiBridge.StartAsync` to serve the app all the time. Both return `null` when they cannot connect.

## Limits

- Linux only.
- Screen reader support covers less than on Windows. Test with a real screen reader.

## Documentation

- [Accessibility](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/accessibility.md)

## License

MIT license. External libraries keep their own licenses.
