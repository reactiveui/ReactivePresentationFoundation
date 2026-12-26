# RPF XAML Designer for Rider

This plugin adds a split code and design view for RPF XAML files to JetBrains Rider.

## Requirements

- Rider 2025.2 or later.
- The .NET 10 runtime. A later runtime alone is not enough.

The plugin includes the preview host. You do not install RPF packages for the designer itself.

## Install

1. Get the signed Rider ZIP from the `signed-plugins` release artifact.
2. In Rider, open **Settings**, then **Plugins**, then **Install Plugin from Disk**.
3. Select the ZIP and restart Rider if asked.
4. Open a XAML file and select the designer view.

The designer turns on for projects that use `ReactiveUI.RPF.Sdk` or `RPF.*` packages. A setting turns it on for all XAML. If Rider cannot find `dotnet`, set its path in the **RPF XAML Designer** settings.

## Use the designer

- Click an element to select it. The code caret follows, and the other way around.
- Drag to move, use the handles to resize, use arrow keys to nudge and press Delete to remove.
- Drag a control from the toolbox onto the surface, or double-click it.
- Change values in the property editor. Bold values are set in your XAML.
- Use the outline to move around the element tree and to wrap an element in a container.

Every change is a normal document edit, so undo and source control work. Invalid XAML keeps the last good image and shows the error line.

## Limits

- The preview shows what RPF supports. It is not Microsoft's WPF designer.
- Controls from external assemblies are not loaded. Custom controls in your project are.
- Triggers, animations and templates show their first state.
- There is no resource or property element editor.
- In remote development the host may not see the project sources, so only the page is rendered.
- `MediaElement`, `WebBrowser` and `Viewport3D` are not offered in the toolbox.

## Build the plugin

You need JDK 21 or later, and the .NET SDK.

```sh
cd Plugins/RPF.Rider
./gradlew buildPlugin
./gradlew test -PtestPlatform=idea
./gradlew runIde -PopenProject=<path to a project>
```

The ZIP is written to `build/distributions/`. Add `-PriderLocalPath=<folder>` to use an installed Rider. For tests, use IntelliJ IDEA of the same build. Leave `riderLocalPath` empty or point it to IDEA. The Gradle test task launches a headless IDE with a test-only plugin, opens temporary copies of the samples, and runs TUnit on .NET 10 against the recorded results. The test plugin stays out of the distribution ZIP.
