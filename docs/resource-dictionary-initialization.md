# ResourceDictionary initialization

`ResourceDictionary` supports WPF's `ISupportInitialize` and dictionary-specific `INameScope` entry points. Begin a phase, populate the dictionary, then end the phase to publish one final resource-change notification:

```csharp
using System.Windows;

var resources = new ResourceDictionary();
resources.BeginInit();
resources["Accent"] = "#497AC7";
resources["Spacing"] = 12d;
resources.EndInit();
```

Accepted local and merged edits are immediately readable. Initialization coalesces this owner's global notifications; it does not provide transaction isolation or rollback. Another dictionary can still publish while this phase is open. External merged-collection callbacks remain immediate, retain their action/item/index payloads and run under the existing ObservableCollection reentrancy policy. The event arguments use an internal subtype carrying the accepted mutation's publication decision.

Repeated `BeginInit` and `EndInit` without an active phase throw InvalidOperationException. EndInit closes the phase before invoking callbacks and publishes even for an empty phase; a callback may begin a newer phase without old completion clearing it. Handler failures propagate and accepted edits remain. These edge policies have local RPF tests; native Windows equivalence has not been established.

ResourceDictionary does not register element names: FindName returns null and RegisterName/UnregisterName throw NotSupportedException, including through INameScope. Use NameScope for element registrations. The class remains open for derivation, with canonical Ambient, Localizability(Ignore) and UsableDuringInitialization(true) metadata.

The initialization state shares the dictionary's existing synchronization object with the merged collection. Retaining that collection or SyncRoot does not retain the dictionary owner. Standalone dictionaries gain no dispatcher affinity; UI consumers keep their existing owner-thread rules. On the measured Linux x64 .NET 10 runtime, the same frozen actor reports 256 bytes after 1,000 warmups per dictionary constructor and 128 bytes per merged replacement before and after this change; warm `BeginInit`/`EndInit` without resource-change subscribers and routine read/write paths allocate 0 bytes. These are bounded local allocation measurements, not a cross-platform timing claim.

URI/IUriContext parity, nested Source replacement authority and XAML emitter failure settlement/resources bracketing are separate work. Source edits preserve their existing nontransactional factory/merged/late-identity ordering. A failed population still requires explicit settlement; this feature does not claim a fully repaired loader.

[Validation evidence](validation/resource-dictionary-initialization/README.md) records the exact local source/product epochs and test results. Native Windows and macOS verification remains pending.
