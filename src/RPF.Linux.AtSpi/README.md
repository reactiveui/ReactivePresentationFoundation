# RPF.Linux.AtSpi

Exposes the RPF UI Automation peer tree to Linux assistive technology through AT-SPI2 over D-Bus. The adapter uses RPF.Accessibility and RPF.Linux.DBus and targets Linux X11 and Wayland desktop sessions.

RPF is a development preview. Use matching RPF packages and an appropriately configured Linux accessibility bus. Integration tests require Linux and `dbus-daemon`; managed peer-mirror tests can also run on other operating systems.

The watcher retries transient bridge startup failures while accessibility remains enabled. The Operations Dashboard showcase demonstrates both direct bridge startup and watching the desktop accessibility setting.
