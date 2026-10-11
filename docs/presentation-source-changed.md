# `PresentationSource.SourceChanged`

`PresentationSource.AddSourceChangedHandler` and `RemoveSourceChangedHandler` work as in WPF. The event is raised when the
presentation source an element is under changes: the element enters a shown window, leaves it, or is moved with the subtree it is in.

- Each element of the subtree that changed, which has a handler, is told once. The event is direct, so only the handlers of that
  element run, and `Source` is that element.
- `SourceChangedEventArgs.Element` is the root of the subtree that changed (the element that was attached or detached, or the root
  visual of a source), `OldParent` is the element's previous parent, `OldSource` and `NewSource` are the sources before and after.
- Showing a window raises it for the elements under the window (`OldSource` is null); closing the window raises it again with a null
  `NewSource`. Setting `PresentationSource.RootVisual` does the same for the old and the new root.
- Nothing is walked until the first handler of the event is registered anywhere in the process.

Verified on Linux. Not verified on Windows or macOS.
