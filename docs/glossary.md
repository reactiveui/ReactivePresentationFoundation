# Glossary

Each term has one short definition and a link to the page that explains it in full. The terms are in alphabetical order. For the terms every app uses, read [core concepts](core-concepts.md) first.

| Term | Meaning | Read more |
| --- | --- | --- |
| Attached property | A dependency property that one class defines and any element can carry. `Grid.Row` is defined by `Grid` and set on a `Button`. | [Attached properties](fundamentals/attached-properties.md) |
| Backend | The engine that runs and draws your app. `WindowsWpf` is Microsoft's WPF. `Portable` is RPF's own runtime. | [Backends and platforms](getting-started/backends-and-platforms.md) |
| Binding | A link between a property of a control and a property of your data. When one changes, the other updates. | [Data binding](data/data-binding.md) |
| Brush | An object that says how to fill an area, such as with one color or a gradient. | [Brushes](graphics/brushes.md) |
| Code-behind | The C# file that belongs to a XAML file. It holds the event handlers for that window or control. | [XAML](fundamentals/xaml.md) |
| Collection view | A layer over a collection that sorts, filters and groups it without changing the collection. | [Collection views](data/collection-views.md) |
| Command | An object that represents an action, such as "copy". A button or a key can run it, and it can say whether it is available. | [Commands](fundamentals/commands.md) |
| Compositor | The program that puts windows on the screen under Wayland. | [Linux](platform/linux.md) |
| Content control | A control that shows one piece of content, such as a `Button`. | [ContentControl](controls/content-control.md) |
| Control | An element the user can see and use, such as a button or a text box. | [Controls](controls/README.md) |
| Control template | The tree of elements that draws a control. Replacing it changes how the control looks, not what it does. | [Templates](fundamentals/templates.md) |
| Converter | An object that changes a value as it passes through a binding, such as a number into a color. | [Value converters](data/value-converters.md) |
| Data context | The object that an element's bindings read from by default. An element inherits it from its parent. | [Data binding](data/data-binding.md) |
| Data template | A piece of XAML that says how to show one data object. | [Data templates](data/data-templates.md) |
| Dependency property | A property that the UI system stores and tracks for you. It supports binding, styles, animation and change notification. | [Dependency properties](fundamentals/dependency-properties.md) |
| Dispatcher | The object that runs work on the UI thread, one item at a time. | [Threading](fundamentals/threading.md) |
| Element | One object in your user interface, such as a `Grid` or a `TextBlock`. You create it with a XAML tag or in C#. | [XAML](fundamentals/xaml.md) |
| Fixed document | A document made of pages whose layout never changes. | [Fixed documents and XPS](documents/fixed-documents-and-xps.md) |
| Flow document | A document whose text reflows to fit the space it has. | [Flow documents](documents/flow-documents.md) |
| Freezable | An object, such as a brush, that you can freeze. A frozen object cannot change and can be read from any thread. | [Threading](fundamentals/threading.md) |
| Items control | A control that shows a list of items, such as a `ListBox`. | [ItemsControl](controls/items-control.md) |
| Layout | The process that gives every element a size and a position. | [Layout](fundamentals/layout.md) |
| Logical tree | The tree of elements as you wrote it in XAML. | [Trees](fundamentals/trees.md) |
| Markup extension | A XAML value in braces, such as `{Binding Name}`, that is worked out when the XAML loads. | [XAML](fundamentals/xaml.md) |
| Native AOT | A way to publish an application as machine code that needs no .NET runtime installed. AOT stands for "ahead of time". | [Native AOT and trimming](platform/native-aot-and-trimming.md) |
| Observable | A stream of values that arrive over time. You subscribe to receive each value. | [Observables in five minutes](reactive/observables-in-five-minutes.md) |
| Panel | An element that arranges its child elements, such as a `Grid` or a `StackPanel`. | [Layout](fundamentals/layout.md) |
| Resource | A named object, such as a brush or a style, kept in a dictionary so that many elements can share it. | [Resources](fundamentals/resources.md) |
| Routed event | An event that travels through the tree of elements, so a parent can handle an event from its child. | [Routed events](fundamentals/routed-events.md) |
| Runtime identifier (RID) | A short name for an operating system and processor, such as `linux-x64`. You choose one when you publish. | [Build and publish](getting-started/build-and-publish.md) |
| Sequencer | An object that schedules work to run on a chosen thread, now or later. | [Scheduling](reactive/scheduling.md) |
| Style | A named set of property values that you apply to many controls at once. | [Styles and triggers](fundamentals/styles-and-triggers.md) |
| Subscription | The link you get when you subscribe to an observable. Disposing it stops the values. | [Subscriptions and lifetime](reactive/subscriptions-and-lifetime.md) |
| Target framework | The version of .NET that a project builds for, such as `net11.0`. | [Target frameworks](getting-started/target-frameworks.md) |
| Trigger | A rule in a style or template that changes property values when a condition is true. | [Styles and triggers](fundamentals/styles-and-triggers.md) |
| Trimming | Removing code that an application never uses when you publish it. | [Native AOT and trimming](platform/native-aot-and-trimming.md) |
| UI Automation | The API that lets screen readers and test tools read and use a user interface. | [Accessibility](platform/accessibility.md) |
| UI thread | The one thread that owns the windows and controls. Only this thread can change them. | [Threading](fundamentals/threading.md) |
| View model | A class that holds the data and actions for one screen, with no knowledge of the controls that show it. | [Data binding](data/data-binding.md) |
| Visual tree | The full tree of elements that is drawn, including the elements inside each control's template. | [Trees](fundamentals/trees.md) |
| Wayland | The system that Linux desktops use to show windows and deliver input. | [Linux](platform/linux.md) |
| WPF | Windows Presentation Foundation, Microsoft's desktop framework for Windows. RPF uses the same API. | [Home](README.md) |
| XAML | A markup language that describes a user interface as a tree of elements. | [XAML](fundamentals/xaml.md) |
