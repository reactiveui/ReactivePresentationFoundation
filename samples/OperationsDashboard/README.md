# Operations Dashboard

This sample is a server monitoring dashboard built with RPF. Use it to see RPF features working and to read the code behind them. The same source builds for the portable backend and for Microsoft's WPF.

| Project | What it holds |
| --- | --- |
| `OperationsDashboard.App` | The application and most windows. |
| `OperationsDashboard.Controls` | The custom user controls. |
| `OperationsDashboard.DataService` | The fake telemetry feed, which updates 20 times a second. |

## Run it

1. From the repository root, build the local packages:

   ```sh
   dotnet run tools/Build.cs -- pack
   ```

2. Run the portable backend (Windows, Linux or macOS):

   ```sh
   dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -f net10.0 -p:RPFBackend=Portable
   ```

   On a Mac, install the macOS workload first with `dotnet workload install macos`. Use the same command and the same framework name. The SDK builds an app bundle for `net10.0-macos`. See [macOS](../../docs/platform/macos.md).

3. Or run Microsoft's WPF (Windows only):

   ```sh
   dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -f net10.0-windows -p:RPFBackend=WindowsWpf
   ```

`pack` deletes the old RPF packages and rewrites the SDK version in the sample projects. Do not run it in a checkout with changes to those files that you want to keep.

NuGet treats a package version as fixed. If you rebuild packages with the same version, set `NUGET_PACKAGES` to an empty folder. Otherwise NuGet can reuse the old copies and types appear to be missing.

## The main window

The main window has search, alert filtering, operator name editing, pause and resume, a thermal limit slider, alert acknowledgment and an event history. It opens three live views: fleet, alerts and resources. **Open live views** reopens closed ones. All share one view model.

The buttons along the top open the other screens. Closing the main window closes them.

## Data and binding screens

| Button | What it shows |
| --- | --- |
| Relative bindings | `Self`, `FindAncestor` and `PreviousData`. |
| Collection views | Filter, sort, group, current item and editing. |
| Binding validation | Validation rules, error interfaces and binding groups. |
| Compiled bindings | Typed `x:Bind`. WPF uses ordinary bindings. |
| MultiBinding | Converters, formatted text and fallback values. |
| Data grid | Generated columns, editing and cancel. |
| Asset hierarchy | A `TreeView` of sites, lines and sensors. |
| Value serialization | Saving values and bindings as XAML. |
| Binding and style gallery | Two-way editing, triggers and dynamic resources. |

## Controls, layout and style screens

| Button | What it shows |
| --- | --- |
| Control catalog | Many controls bound to the live data. |
| Layout lab | Custom measure and arrange. |
| Virtualization lab | Large flat, grouped and tree lists. |
| Template selectors | One view reused across several item controls. |
| Selector composition | Shared selection in lists, combo boxes and tabs. |
| Advanced controls | Custom dependency properties and routed events. |
| Reusable control compatibility | Controls from a separate library. |
| Project task board | Nested collections and reusable task cards. |
| Trigger states | Property and data triggers and their order. |
| Migration resources | Merged resource dictionaries and styles. |
| Logical tree resources | Resource lookup when elements move. |
| Content alignment | Content alignment properties. |
| Style setter card | A style trigger overriding a value. |
| Progress feedback | Indeterminate and fixed progress bars. |
| Text input casing | Upper and lower case text entry. |
| Maintenance planner | Calendar, date picker and reservations. |

## Input, commands and lifecycle screens

| Button | What it shows |
| --- | --- |
| Interaction lab | Repeat buttons, popups, splitters and menus. |
| Drag and drop | Dragging a work order, with keyboard options. |
| Desktop menus | Nested and checkable menus. |
| Routed commands | Command routing and keyboard shortcuts. |
| Keyboard navigation | Tab order and focus scopes. |
| Initialization lifecycle | The order of `Initialized` and `Loaded`. |
| Application lifecycle | Activation and session ending events. |
| Parent-change lifecycle | Load and unload when elements move. |
| SDK switch | A templated button with a bound property. |

## Graphics, documents and media screens

| Button | What it shows |
| --- | --- |
| Rich report editor | Rich text editing, formats, clipboard and spelling. |
| Fixed report | A fixed document viewer with search and copy. |
| Retained drawing | Drawing, hit testing and animation. |
| Reactive frame | Rendering a frame to PNG. |
| Inspection gallery | Images, cropping and color profiles. |
| 3D picking workspace | 3D meshes, cameras and picking. |
| 3D mathematics | 3D points, vectors and matrices. |
| Media and 3D lab | Video playback and larger 3D scenes. |
| Runtime XAML | Parsing and saving XAML while running. |
| Browser laboratory | The `WebBrowser` control. |

## Platform screens

| Button | What it shows |
| --- | --- |
| File chooser | `OpenFileDialog` and `SaveFileDialog` options. |
| Folder chooser | `OpenFolderDialog` options and events. |
| System contrast | High contrast system colors. |
| Linux D-Bus | Connecting to a D-Bus bus. |
| Accessibility bridge | Starting the Linux screen reader bridge. |

The file chooser can overwrite the file you pick when you use its write button.

The browser screen needs a Servo engine on the portable backend. Media playback needs FFmpeg. The D-Bus and accessibility screens need Linux and the portable backend.

## Folders

Each screen group has a folder here. Several have their own guide: [advanced controls](AdvancedControls/README.md), [binding validation](BindingValidation/README.md), [collection views](CollectionViews/README.md), [compiled bindings](CompiledBindings/README.md), [template selectors](HeaderedTemplates/README.md), [keyboard focus](KeyboardFocus/README.md), [MultiBinding](MultiBinding/README.md), [routed commands](RoutedCommand/README.md), [selector composition](SelectorComposition/README.md) and [trigger states](TriggerState/README.md).

## Automation receipt output

The five command, collection view, multi-binding, selector, and advanced-control scenarios accept a receipt file name through their existing environment variable or --receipt option. Receipts are created in the receipts child directory of the current working directory. Absolute paths must point directly into that directory. Existing files, nested relative paths, and symbolic links or junctions are rejected. Each run must use a new file name. Run the application from a temporary working directory when temporary output is needed. The working directory must be owned by the caller and must not be writable by untrusted users.
