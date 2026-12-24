# RPF.Wayland

This package is a C# client for the Wayland protocol, which Linux desktops use to show windows.

## When you need it

You do not add it yourself. `RPF.Platform.Linux` brings it in. Its one public type is `WaylandProtocolException`.

## Limits

- The compositor (the program that puts windows on screen) must offer `wl_compositor`, `wl_shm` and `xdg_wm_base`. Without them RPF throws `WaylandProtocolException`.

## Documentation

- [Linux](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/linux.md)

## License

MIT license. External libraries keep their own licenses.
