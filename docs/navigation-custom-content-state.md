# Journaling and CustomContentState

Behaviour ported from dotnet/wpf v11.0.0 `NavigationService.cs`.

## What works

- The `Navigating` event starts with `ContentStateToSave` null. When the leaving content is journaled, the state is the one a handler set, otherwise `IProvideCustomContentState.GetContentState()` of the leaving content.
- The state is stored in `JournalEntry.CustomContentState`; its `JournalEntryName` names the entry.
- Going back or forward to an entry with a state calls `CustomContentState.Replay(NavigationService, NavigationMode)` after the `Navigated` event and before `LoadCompleted`, both when the content is loaded again and when the entry belongs to the content that is still shown (then `Navigated` and `LoadCompleted` are raised without loading, as for fragment navigation).
- `AddBackEntry` uses the given state or asks the content.

## What does not

- WPF requires the state type to be serializable and throws a `SystemException` otherwise; RPF does not check.
- The state is not cleared from the entry after the replay.

Verified on Linux. Not verified on Windows or macOS.
