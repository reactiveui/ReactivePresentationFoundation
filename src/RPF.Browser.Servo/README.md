# RPF.Browser.Servo

This package lets the `WebBrowser` control show web pages in portable RPF apps. It uses Servo, an open source web engine.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable executable projects. Set `RPFEnableWebBrowser` to `false` to leave it out.

The package does not include Servo. You deploy the engine yourself, built with RPF's extra functions. A plain Servo build does not work.

## Use a specific engine file

The engine file is `libservo_capi.so` (Linux), `servo_capi.dll` (Windows) or `libservo_capi.dylib` (macOS). RPF looks for it in this order:

1. The full path in the `RPF_SERVO_ENGINE_PATH` environment variable.
2. `runtimes/<rid>/native/` under your app folder.
3. Your app folder.

You can also give the path in code, for example in `OnStartup`:

```csharp
using RPF.Browser.Servo;
using RPF.Presentation;

PresentationRuntime.BrowserBackendFactory = new ServoBrowserBackendFactory("/opt/servo/libservo_capi.so");
```

## Limits

- Web support is that of Servo, which does not cover every website.
- It does not provide the Internet Explorer COM objects that WPF's `WebBrowser` exposes on Windows.

## Documentation

- [WebBrowser](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/controls/web-browser.md)

## License

MIT license. External libraries keep their own licenses.
Servo and its dependencies keep their own licenses. Ship their notices with your app.
