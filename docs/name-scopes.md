# XAML name scopes

RPF implements the WPF `System.Windows.NameScope`, `System.Windows.Markup.INameScope`, and `INameScopeDictionary` APIs. `NameScope` remains inheritable. The `WindowsBase` facade forwards its type to the RPF WindowsBase engine; the interfaces retain their `System.Xaml` assembly identity.

Attach a scope when constructing a tree in C#. Register names in that scope, then use the ordinary WPF framework services:

```csharp
var panel = new StackPanel();
var source = new Border { Width = 120 };
var target = new Border();
panel.Children.Add(source);
panel.Children.Add(target);
NameScope.SetNameScope(panel, new NameScope());
panel.RegisterName("Source", source);
target.SetBinding(Canvas.LeftProperty,
    new Binding(nameof(Border.Width)) { ElementName = "Source" });
```

`RegisterName`, `FindName`, and `UnregisterName` on a framework element use the nearest explicitly attached scope through RPF's existing parent context. A nested explicit scope is a boundary: a miss does not search an outer scope or an unregistered named descendant. A `Name` property assignment does not automatically register an alias in an explicit scope.

Direct changes to an attached RPF `NameScope` refresh existing `ElementName` bindings. Replacing the scope or reparenting the target retargets those bindings and releases the previous source. A custom `INameScope` implementation works through framework registration services. The interface has no change notification contract, so direct mutations made inside a custom implementation cannot automatically notify RPF bindings.

The dictionary uses ordinal names, rejects null objects and invalid name registrations, and returns null for missing `FindName` results. Registering the same name for the same object is idempotent; registering it for another object throws. The indexer setter uses the same uniqueness rule. `Remove(KeyValuePair<string, object>)` compares both key and value. The supported identifier grammar is a letter or underscore followed by letters, digits, or underscores, including Unicode characters recognized by the .NET character APIs.

Public nullable annotations match WPF's oblivious contract, including collection type arguments, so ordinary nullable-enabled applications using warnings as errors compile unchanged. Missing lookups can still return null; applications should check results when registration is uncertain.

A standalone `NameScope` is not a `DispatcherObject` and does not impose dispatcher affinity. It is an ordinary unsynchronized mutable collection: callers must serialize concurrent access. Attached dependency property and framework services retain their owner-thread checks. Binding notifications caused by a scope mutation on another thread are queued to the owning dispatcher; application code should normally change UI registrations on that dispatcher. A retained scope remains mutable after its UI dispatcher's shutdown; that owner receives no further callbacks.

The ordinary framework element path adds no namescope subscription field or allocation. An explicit attachment creates a weak observer. A long-lived scope cannot retain an abandoned framework owner or its observer delegate. Small dead weak-listener nodes are pruned on the next attachment, removal, or mapping change. Explicit scope replacement detaches the old observer immediately.

This is a foundational compatibility slice. Existing RPF generated pages and control templates retain their previous fallback name lookup when no explicit scope is attached. Attached property storage accepts any `DependencyObject`; automatic observation currently installs on `FrameworkElement` owners. `ElementName` observation follows the existing visual/template route. Explicit [FrameworkContentElement name-service methods](framework-content-element-name-services.md) are delivered separately over their content/visual parent route. Automatic nonvisual observation, hidden logical content, complete XAML loader behavior and style/template scope creation remain open. Linux managed execution is tested locally; native WPF differential behavior and Windows/macOS execution remain unverified. Public reference declarations and XML documentation define this cleanroom implementation.

The C# callers and allocation observer in [benchmarks/NameScopes](../benchmarks/NameScopes) compile the same fixture against WPF public reference assemblies and run its unchanged binary against isolated RPF product closures. Ordinary WPF code needs no migration to the new API. RPF's automatic binding refresh for direct `NameScope` collection changes is optional convenience behavior; WPF source compatibility does not depend on using it.

The Operations Dashboard catalog adds an isolated explicit-scope panel with two source objects, an `ElementName` consumer, and a button that swaps the registered alias. Its scope does not hide the catalog's generated names. The [validation record](validation/name-scopes/README.md) separates declaration, genuine-caller, threading/lifetime, allocation, and regression evidence.

Root integration passes 152 WindowsBase, 1,484 Presentation and 390 SDK tests. The real dashboard lab changes 711 pixels when its registered source changes and restores the original pixels when changed back; its independent peer stays unchanged. The same dashboard source compiles against genuine WPF and RPF. Warmed lookup and registration loops allocate 0 bytes. These results validate the stated scope on Linux; native Windows/macOS and automatic loader/template scope creation remain outstanding.
