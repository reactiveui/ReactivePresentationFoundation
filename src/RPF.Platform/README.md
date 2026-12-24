# RPF.Platform

This package connects portable RPF apps to desktop windows on Windows and macOS. It also holds the window code that the Linux backend shares.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable executable projects and starts it for you.

To run the portable backend on Windows:

```sh
dotnet run -p:RPFBackend=Portable
```

## Limits

- macOS needs a `net10.0-macos` or `net11.0-macos` target framework and the macOS workload. A plain `net10.0` app throws `PlatformNotSupportedException` on macOS.
- Treat macOS support as unproven. Test on your own Mac.

## Documentation

- [Backends and platforms](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/backends-and-platforms.md)
- [Windows](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/windows.md)
- [macOS](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/macos.md)

## License

MIT license. External libraries keep their own licenses.
