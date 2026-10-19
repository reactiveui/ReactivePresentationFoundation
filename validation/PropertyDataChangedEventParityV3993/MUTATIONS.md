# Coherent mutation results

The following temporary net8 product mutations were applied one at a time to `PropertyDataChangedEventArgs.cs` and rejected by the linked repository-focused gate. The source was restored to SHA-256 `41cb9560cc3dca2d28a10bb576638a3efd1429a4954123fd236f9a13a4577c4d` afterward.

| Mutation | Expected protected contract | Result |
| --- | --- | --- |
| Change the both-null guard from `&&` to `||` | Either object value may independently be null | Rejected: 3 focused cases failed |
| Store `previousValue` in `_newValue` | Exact new-value reference identity | Rejected: 3 focused cases failed |
| Return `_newValue` from `PreviousValue` | Exact previous-value reference identity | Rejected: 3 focused cases failed |
| Change the delegate payload from `PropertyDataChangedEventArgs` to `EventArgs` | Exact typed delegate signature | Rejected: repository test compile failed with `CS0266` |

Result: **4/4 rejected**. The temporary mutation driver and failing build/test outputs are not delivered.
