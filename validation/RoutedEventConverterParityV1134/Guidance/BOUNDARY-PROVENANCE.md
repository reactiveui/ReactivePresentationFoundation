# Official routed-event lookup boundary

Retrieved 2026-10-17, unchanged bytes from official dotnet/wpf tag v10.0.0:

- GlobalEventManager.cs.txt: https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/GlobalEventManager.cs
- DependencyObjectType.cs.txt: https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/DependencyObjectType.cs
- EventManager.cs.txt: https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/EventManager.cs
- MIT license (LICENSE.TXT): https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT

SHA256SUMS seals source and license bytes, with paths relative to repository root.
The license hash matches the independently downloaded v10.0.0 license retained by
FreezableCollectionParityV1135/Guidance.

Canonical lookup includes DependencyObject and stops there for its derived types:
EventManager.cs.txt lines 246-252 delegates lookup with includeSupers=true;
GlobalEventManager.cs.txt lines 248-273 takes the DependencyObjectType branch and
walks dType.BaseType. DependencyObjectType.cs.txt lines 89-94 initializes a base
only when the type is not DependencyObject, leaving the DependencyObject base null.
The separate ordinary CLR-owner branch (GlobalEventManager.cs.txt lines 276-298)
walks ownerType.BaseType and must not extend the DependencyObject lookup to object.

These .cs.txt files are read-only source guidance, not compiled or executed runtime evidence.
Existing converter provenance remains in PROVENANCE.txt.
