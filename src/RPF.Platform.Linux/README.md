# RPF.Platform.Linux

This package gives portable RPF apps their windows, input and clipboard on Linux, through Wayland.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable executable projects and calls it at startup. You write no setup code.

It takes desktop colors from GTK 3 when GTK is installed. Without GTK, RPF uses its own colors.

## Limits

- You need a Wayland session. There is no X11 window support.
- RPF does not draw title bars. A compositor without server-side decorations, such as GNOME, shows windows without one. Use `WindowChrome` to draw your own.

## Documentation

- [Linux](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/linux.md)
- [Set up Linux](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/linux-setup.md)

## License

MIT license. External libraries keep their own licenses.
