# WPF 11 folder input checks

Run one supervised case at a time on an interactive Windows desktop with the .NET 11 Desktop runtime.

Choose `folder`, `relative`, `quoted` or `trailing` to select an existing folder. Use `file`, `missing`, `invalid` or `wildcard` to check rejection. Append `-true` or `-false` to set `ValidateNames`.

```powershell
$env:RPF_WPF_EDIT_CASE = 'relative-true'
dotnet run --project validation/WpfEditedExistingFileOracle -c Release -- --treenode-filter '/*/*/EditedExistingFileTests/EditedExistingFileOrFolder' --minimum-expected-tests 1 --zero-tests-policy strict
```

While the dialog is open, read the last field of `C:\Temp\rpf-wpf-edited-existing-20261210\stage.txt`. Type it exactly, including any quotes, and choose **Select Folder**. For a navigation check, press Enter first and observe whether the dialog opens the child before choosing **Select Folder**.

For a rejected entry, record the Shell response before dismissing any warning and cancelling the chooser. Cancellation alone cannot establish rejection. The test checks the final result and the number of `FolderOk` calls. For accepted input it also checks the paths seen by the callback and returned to the caller.
