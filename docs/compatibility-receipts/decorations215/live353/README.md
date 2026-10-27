# Native live grouping during transactions (live353)

This C# native WPF probe covers 48 combinations of placeholder position, add or edit transaction, changed transaction or unrelated item, commit or cancel, and dispatcher timing. It records the projected order, groups, currency and notifications. The 216 output lines are identical on Windows Desktop net10 and net11 and were independently replayed. The UTF-8 LF-normalized SHA-256, including the final newline, is `639F4D965D98933B155E0166FD74D2899C7CFAFC5353D613631274BE95F70F9F`.

In these scenarios a pending new item remains a special item outside named groups until commit, while unrelated items can regroup during the add transaction. An edited item can regroup while editing; commit removes and re-adds it synchronously, and cancel relies on the item's restored-property notification and a subsequent dispatcher pass. Ending a transaction does not flush unrelated pending changes. Currency and event ordering vary with the placeholder position and are retained in the traces.

Copy `Program.cs` and `Probe.csproj` outside repository build props, build for both frameworks with a Windows Desktop SDK, and run each assembly with its matching host. No window is shown. The RPF draft still rejects grouped live restoration during transactions; these native observations are not a claim of RPF parity.
