# Reusable progress feedback view

`ProgressFeedbackView` is a `UserControl` containing real continuous and determinate progress tracks. Host an instance in an application's `Window.Content` or layout panel. The two buttons switch the first control between generic feedback and a fixed demonstration value; they do not represent an asynchronous task or measured completion.

After the candidate is integrated and the repository SDK is packaged, build with C#/.NET:

```sh
dotnet build samples/ProgressFeedbackCard/ProgressFeedbackCard.csproj -c Release -p:RPFBackend=Portable
```

The library sample needs an application host to show the control. With RPF's default track, an actually loaded, visible indeterminate control advances one feedback step for each delivered owner-dispatcher timer tick. Hiding or unloading the control, changing to determinate mode, supplying a custom template or shutting down the dispatcher stops default feedback. A custom template remains responsible for its own feedback presentation.

A Hidden or Collapsed visual ancestor pauses default feedback at the next delivered eligible owner tick, before the segment advances or invalidates. Showing or reparenting the subtree resumes a paused timer through its next genuine eligible render. This is a bounded observation policy, not a synchronous inherited visibility event or an elapsed-time/FPS guarantee. No polling timer remains registered after an observed ancestor pause.

This source-only sample has not been compiled or shown by its author. Root-owned SDK/sample and runtime validation remains pending. No Windows/macOS, hardware, automation, visual-style, timing, performance or full WPF parity is claimed. Continuous feedback uses an independently authored moving segment rather than WPF's theme animation.
