# Progress feedback card

`ProgressFeedbackView` is a `UserControl` with two `ProgressBar` controls. One is determinate (it shows a value) and one can switch to indeterminate (it shows that work is running). The buttons switch modes and do not represent real work.

The [Operations Dashboard](../OperationsDashboard/README.md) links these files. Choose **Progress feedback** there. The folder also builds as a library with no window of its own.

```sh
dotnet build samples/ProgressFeedbackCard/ProgressFeedbackCard.csproj -c Release -p:RPFBackend=Portable
```

See [progress bar](../../docs/controls/progress-bar.md).
