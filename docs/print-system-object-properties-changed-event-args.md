# Print-system properties-changed payload

`System.Printing.PrintSystemObjectPropertiesChangedEventArgs` is the plural WPF property-notification payload in the canonical `System.Printing` owner. Construct it with a `StringCollection`; `PropertiesNames` returns that same collection reference. The constructor accepts `null` under WPF's nullable-oblivious contract, and later mutations to a supplied collection remain visible.

The type implements `IDisposable` to match WPF metadata. Disposal follows the canonical virtual path but does not clear, copy, freeze, or dispose the collection. The contract does not subscribe to a print system, produce notifications, query a printer, or invoke native printing services.

The parity record is in `validation/PrintSystemObjectPropertiesChangedEventArgsParityV4000`. It binds the implementation to the WPF 10.0.13 reference assembly, win-x64 runtime assembly, and source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
