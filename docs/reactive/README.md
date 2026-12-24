# Reactive programming in RPF

[Docs](../README.md) > Reactive

Reactive Presentation Foundation (RPF) keeps the Windows Presentation Foundation (WPF) API and adds to it. The main addition is that every WPF property and event can be read as a stream of values.

## What "reactive" means here

Reactive code responds to each new value when it arrives. You say once what should happen, and you do not ask for the value again. An observable is a stream of values that arrive over time.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

// name is a TextBox and greeting is a TextBlock.
IDisposable subscription = name.ObserveText()
    .Subscribe(text => greeting.Text = $"Hello, {text}");

// Later, when you no longer want updates:
subscription.Dispose();
```

`ObserveText()` is one of the members RPF adds. WPF does not have it.

## Why it helps in a user interface

A user interface reacts to many things: typing, clicks, window changes and finished downloads. With C# events, each one needs its own handler. You also have to remember to remove each handler with `-=`.

Observables give you three things.

| You get | What it means |
| --- | --- |
| One stream instead of scattered handlers | The source, the filtering and the result sit in one expression. |
| Easy combining | You can join two streams, such as "both boxes have text", without extra fields. |
| Easy clean-up | Every subscription is an `IDisposable`, so you can dispose a whole group at once. |

You can still use C# events and XAML data binding. Observables are an extra choice, not a replacement.

Use an observable when a value or event needs more steps before you use it. Use a [binding](../data/data-binding.md) or a [command](../fundamentals/commands.md) when that is enough.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Show(["Only show a value?"]):::neutral
    Action(["Run an application action?"]):::neutral
    Steps(["Filter, delay or combine values?"]):::neutral
    Binding(["Binding"]):::view
    Command(["Command"]):::vm
    Observable(["Observable"]):::vm
    Handler(["Event handler"]):::vm
    Show -->|"yes"| Binding
    Show -->|"no"| Action
    Action -->|"yes"| Command
    Action -->|"no"| Steps
    Steps -->|"yes"| Observable
    Steps -->|"no"| Handler
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## How the pieces fit

| Step | Pages |
| --- | --- |
| Get an observable | Observe properties, observe events, reactive property store |
| Shape its values | Combine streams, scheduling |
| Use and stop it | Subscriptions and lifetime, view models |

## Pages in this section

Read them in this order if observables are new to you.

| Page | What it covers |
| --- | --- |
| [Observables in five minutes](observables-in-five-minutes.md) | `IObservable<T>`, `Subscribe` and `IDisposable`. |
| [Observe properties](observe-properties.md) | `ObserveX()` for properties, including attached properties. |
| [Observe events](observe-events.md) | `ObserveE()` for events, including attached and static events. |
| [Subscriptions and lifetime](subscriptions-and-lifetime.md) | Where to subscribe, when to dispose and which thread to use. |
| [Combine streams](combine-streams.md) | Recipes: enable a button, search as you type, follow a slider. |
| [Scheduling](scheduling.md) | Run work on the user interface thread. |
| [Observables and view models](view-models.md) | Keep your logic out of the window. |
| [Packages](packages.md) | Which packages hold the observables. |
| [Reactive property store](reactive-property-store.md) | Advanced: observable values that are not part of a control. |
| [Portable-only API](portable-only-api.md) | Advanced: additions that exist only on the `Portable` backend. |

## Use them on either backend

The observable properties and events work on both [backends](../getting-started/backends-and-platforms.md). See [Portable-only API](portable-only-api.md) for the few things that do not.

## See also

- [Observables in five minutes](observables-in-five-minutes.md)
- [Getting started](../getting-started/README.md)
- [Routed events](../fundamentals/routed-events.md)
- [Data binding](../data/data-binding.md)
- [Glossary](../glossary.md)
