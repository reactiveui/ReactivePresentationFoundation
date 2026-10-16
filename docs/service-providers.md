# Markup service providers

RPF supplies the public `System.Windows.Markup.ServiceProviders` class in `RPF.WindowsBase`; the `WindowsBase` compatibility facade forwards the canonical type to that implementation. It has a public parameterless constructor, implements `IServiceProvider`, and permits derivation. Its canonical `[Browsable(false)]` and `[EditorBrowsable(EditorBrowsableState.Never)]` attributes hide it from browsing and editor suggestions without making it inaccessible.

```csharp
using System.Windows.Markup;

var services = new ServiceProviders();
var value = new object();
services.AddService(typeof(string), value);
object found = ((IServiceProvider)services).GetService(typeof(string));
// ReferenceEquals(found, value) is true.
```

Registration stores the supplied object under a type key without requiring the object to implement that type. Missing keys return null; a new provider has no implicit services. Registering the identical object again under an ordinary runtime type is a no-op. Registering a different object throws `ArgumentException` with parameter `serviceType`, even when the objects compare equal, and preserves the original registration.

`AddService` checks `serviceType` before `service`: null inputs throw `ArgumentNullException` with the corresponding parameter name. A null service is rejected even when the key already exists. `GetService(null)` throws `ArgumentNullException` with parameter `key`, both before and after registration.

Custom `Type` instances retain the canonical directional equality and hash-callback behavior. In the observed `TypeDelegator(typeof(string))` case, a wrapper lookup initially misses an existing runtime-type registration. Adding the wrapper with a different object then makes both lookups return that new object. Registering the wrapper first allows a runtime-type lookup to find it. The implementation preserves these observable Hashtable-style asymmetries. Custom type hashing can reenter the provider; the tested add, identical duplicate and lookup make one, two and two hash calls respectively.

[Validation and reproduction](../validation/ServiceProviders/README.md) document the frozen 2026-10-16 evidence: constructor-aware metadata comparison against WindowsDesktop 10.0.13, 30 public observations against the genuine WindowsBase 10.0.12 runtime, and an independent root rerun with 8/8 focused tests. Whole-file coverage for this implementation passed at 9/9 executable lines and 6/6 branches. These checks cover service registration, lookup and facade consumption; they do not establish full runtime XAML integration.
