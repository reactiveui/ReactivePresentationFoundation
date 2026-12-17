# Writer context source locations

System.Xaml in dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`
keeps LineNumber_StartObject and LinePosition_StartObject on ObjectWriterContext.
RPF now uses the same context-wide state instead of per-object-frame fields.
Every non-deferred StartObject updates the saved location before validating the
new object. GetObject and Clear do not reset it. AfterBeginInit reads this state
without comparing its supplied value to the current object instance.

This ordering has an observable consequence: if a parent waits for a nested
constructor argument, the child replaces the saved start location before the
parent is constructed. Both callbacks therefore report the child's start
location. Restoring the parent's location would differ from WPF. A derived writer
that calls the protected hook with another value also sees the saved context
location, including after Clear.

The implementation removes two integers from each object frame and stores them
once on the writer. No public API is added. The regression uses an actual
parameterized parent constructor plus a child object, and separately invokes the
protected hook from an external subclass. Receipts are in
a dated validation record, since removed from the tree and kept in Git history.
