# ComponentDispatcher idle and modal

- `ComponentDispatcher.ThreadIdle` is raised by the dispatcher on its own thread when its queue has no runnable operation left, right after
  `Dispatcher.Hooks.DispatcherInactive`. It is raised once per idle period, as `DispatcherInactive` is, and again after more work ran.
- `Window.ShowDialog` calls `ComponentDispatcher.PushModal` before it pushes its dispatcher frame and `PopModal` when the frame ends, also on failure.
  `EnterThreadModal` and `LeaveThreadModal` therefore fire for the first and the last dialog of the thread, and `IsThreadModal` is true while a dialog
  is shown. `Microsoft.Win32.CommonDialog` does the same.
- `ThreadFilterMessage` and `ThreadPreprocessMessage` are raised for each native message that the dispatcher removes from the thread queue while a
  frame runs on Windows. The Linux and macOS hosts have no `MSG` to hand out, so the two events are not raised there.

Verified on Linux. Not verified on Windows or macOS.
