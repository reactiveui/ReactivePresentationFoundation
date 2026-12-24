# API reference

[Docs](../README.md) > API reference

The API reference lists every public type in RPF. A type is a class, struct, interface, enum or delegate. Each type has one row that says what it is for and names its main members.

Under each table, a collapsed block lists the members of the larger types. Each member row gives its type or signature, what it does, its default value and the exceptions it throws. Click a block to open it.

Some member families follow one pattern on every type, such as `OnClick` for the `Click` event. [Member conventions](member-conventions.md) explains each pattern once, so the tables do not repeat them.

Use the reference to look something up. To learn a feature, start with its teaching page in [the documentation home](../README.md).

> [!TIP]
> **Know the type name?** Press `t` on GitHub and type the name, or search this folder. Each page groups its types by purpose, not by alphabet.

## How to find a type

RPF keeps the namespaces of Windows Presentation Foundation (WPF). A namespace is the first part of a type's full name, such as `System.Windows.Controls` in `System.Windows.Controls.Button`. Find the namespace in the tables below, then open its page.

## The application and its building blocks

| Namespace | What it holds | Page |
| --- | --- | --- |
| `System.Windows` (framework) | `Application`, `Window`, `FrameworkElement`, styles, triggers, templates and resources | [System.Windows (PresentationFramework)](system-windows-framework.md) |
| `System.Windows` (framework) | Every member of `SystemColors`, `SystemFonts` and `SystemParameters` | [System settings types](system-windows-system-settings.md) |
| `System.Windows` (core) | `UIElement`, routed events, the clipboard, drag and drop, and text enums | [System.Windows (PresentationCore)](system-windows-core.md) |
| `System.Windows`, `System.Windows.Threading` and more | Dependency properties, `Freezable`, the dispatcher, and basic geometry types | [WindowsBase](windows-base.md) |
| WindowsBase member lists | Dependency objects, collection views, package files, rights management and `Key` | [Dependency objects](windows-base-dependency-properties.md), [collection views](windows-base-collection-views.md), [package files](windows-base-packaging.md), [rights management](windows-base-rights-management.md), [keys](windows-base-keys.md) |
| `System.Windows.Input` | Keyboard, mouse, touch, stylus, focus and commands | [System.Windows.Input](system-windows-input.md) |
| `System.Xaml`, `System.Windows.Markup` | XAML readers, writers and markup extensions | [System.Xaml](system-xaml.md) and [System.Windows.Markup](system-windows-markup-framework.md) |
| `System.Windows.Data`, `System.ComponentModel` | Bindings, converters and collection views | [System.Windows.Data](system-windows-data.md) |

## Controls

| Namespace | What it holds | Page |
| --- | --- | --- |
| `System.Windows.Controls` | Buttons, text input, panels, menus and their supporting types | [System.Windows.Controls](system-windows-controls.md) |
| `System.Windows.Controls` | Lists, trees, the data grid and virtualization | [Lists, data grid and virtualization](system-windows-controls-data-grid-and-lists.md) |
| `System.Windows.Controls` | Every member of `Frame` and the document viewers | [Document and frame members](system-windows-controls-documents-members.md) |
| `System.Windows.Controls.Primitives` | The parts that controls are built from | [System.Windows.Controls.Primitives](system-windows-controls-primitives.md) |
| `System.Windows.Controls.Ribbon` | The ribbon and its reactive members | [System.Windows.Controls.Ribbon](system-windows-controls-ribbon.md) |
| `Microsoft.Windows.Themes`, `RPF.Themes` | The types each theme adds | [Theme assemblies](themes.md) |

## Graphics

| Namespace | What it holds | Page |
| --- | --- | --- |
| `System.Windows.Media` | Brushes, geometry, transforms, drawings, visuals, fonts and media playback | [System.Windows.Media](system-windows-media.md) |
| `System.Windows.Media.Animation` | Timelines, animations, key frames, easing functions and storyboards | [System.Windows.Media.Animation](system-windows-media-animation.md) |
| `System.Windows.Media.Imaging` | Bitmap sources, decoders and encoders | [System.Windows.Media.Imaging](system-windows-media-imaging.md) |
| `System.Windows.Media.Effects` | Blur, drop shadow and shader effects | [System.Windows.Media.Effects](system-windows-media-effects.md) |
| `System.Windows.Media.Media3D` | Cameras, lights, meshes and 3D transforms | [System.Windows.Media.Media3D](system-windows-media-media3d.md) |
| `System.Windows.Media.TextFormatting` | Low-level text layout | [System.Windows.Media.TextFormatting](system-windows-media-text-formatting.md) |

## Documents, ink and printing

| Namespace | What it holds | Page |
| --- | --- | --- |
| `System.Windows.Documents`, `System.Windows.Annotations` | Flow documents, fixed documents, text pointers and annotations | [System.Windows.Documents and Annotations](system-windows-documents.md) |
| `System.Windows.Ink` | Strokes and stylus drawing | [System.Windows.Ink](system-windows-ink.md) |
| `System.Printing` | Print servers, queues, jobs and tickets | [System.Printing](system-printing.md) |
| `System.Windows.Xps` | XPS documents and their serialization | [System.Windows.Xps](system-windows-xps.md) |

## Accessibility

| Namespace | What it holds | Page |
| --- | --- | --- |
| `System.Windows.Automation` | UI Automation identifiers, patterns, providers and the client | [System.Windows.Automation](system-windows-automation.md) |
| `System.Windows.Automation.Peers` | The automation peer of each control | [System.Windows.Automation.Peers](system-windows-automation-peers.md) |

## What RPF adds

These types are not part of WPF. Most exist only on the `Portable` backend.

| Namespace | What it holds | Page |
| --- | --- | --- |
| `RPF.Reactive` and the generated extension classes | An observable for every dependency property and event | [RPF.Reactive](rpf-reactive.md) |
| `RPF`, `RPF.Presentation`, `RPF.CompiledBindings` | Services an application can replace, and diagnostics | [RPF namespaces in PresentationFramework](rpf-presentation-framework.md) |
| `RPF`, `RPF.Presentation`, `RPF.Presentation.Input` | Hosting, pointer input and automation support | [RPF namespaces in PresentationCore](rpf-presentation-core.md) |
| `RPF.Media`, `RPF.Text` | Media providers and text services | [RPF.Media and RPF.Text](rpf-media.md) |
| `RPF.Core`, `RPF.Platform`, `RPF.Viewport` | Property storage, window backends and the 3D viewport | [RPF.Core, RPF.Platform and RPF.Viewport](rpf-core-and-platform.md) |

## Everything else

| What it holds | Page |
| --- | --- |
| Small namespaces of PresentationCore: documents, interop, markup, navigation, resources, diagnostics and packaging | [Other PresentationCore namespaces](presentation-core-other-namespaces.md) |
| Small namespaces of PresentationFramework: navigation, shell, interop, resources, diagnostics and `Microsoft.Win32` dialogs | [Other PresentationFramework namespaces](presentation-framework-other-namespaces.md) |
| The small packages: accessibility bridges, the browser, media, rendering, Wayland and D-Bus | [Other packages](other-packages.md) |

> [!IMPORTANT]
> **Limit: a row does not promise full WPF behavior.** RPF is a development preview. Each reference page and teaching page states the limits its types have today. [Missing API by assembly](../contribute/missing-api-by-assembly.md) lists the WPF members RPF does not have yet.
