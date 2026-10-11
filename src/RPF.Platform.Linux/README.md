# RPF.Platform.Linux

Managed Linux window, input and clipboard services for the RPF presentation host using Wayland. This library connects RPF.Platform, RPF.Wayland and the shared input packet layer.

RPF is a development preview. Use matching RPF package versions. Runtime window tests require a Wayland compositor and its native client dependencies; compiling the portable target framework does not establish desktop-session support.

## Desktop colors

`LinuxWpfBootstrap.Initialize()` installs the GTK 3 desktop palette on the application UI thread when GTK and a graphical display are available. This RPF integration shares GTK initialization and thread ownership with native file dialogs. It uses a bounded dispatcher timer to deliver GTK theme changes; native work never runs on a timer-pool thread. Nested modal dialogs retain their existing GTK event pump. Dispatcher shutdown stops the palette timer and releases the hidden theme widget.

Named theme colors supply window, control, text, selection, menu, tooltip and caption roles. Themes may omit symbols; those roles retain the standard RPF fallback. The palette describes the installed GTK 3 theme, including when running on KDE; it does not claim to reproduce every KDE color role or the GTK 4/libadwaita accent palette. GTK is optional: applications without GTK or a display retain their existing fallback colors. An explicitly installed `PresentationRuntime.SystemColorSource` takes precedence.
