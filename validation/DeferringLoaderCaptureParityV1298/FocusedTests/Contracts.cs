[NotInParallel]
public sealed class Contracts
{
    [Test] public void MemberLoaderReplay() => CaptureCalls.Replay(false);
    [Test] public void TypeLoaderReplay() => CaptureCalls.Replay(true);
    [Test] public void ScalarNodes() => CaptureCalls.Values();
    [Test] public void UnknownSchemaCapture() => CaptureCalls.UnknownNodes();
    [Test] public void AssignmentHook() => CaptureCalls.HookAndNull();
    [Test] public void WrappedLoaderFailure() => CaptureCalls.LoaderFailure();
    [Test] public void ClearDuringCapture() => CaptureCalls.ClearCapture();
    [Test] public void CloseCompletedCapture() => CaptureCalls.CloseCompleted();
    [Test] public void NestedCaptureReplay() => CaptureCalls.Nested();
    [Test] public void ReaderOwnership() => CaptureCalls.RetainedReader();
    [Test] public void EmptyCaptureRejected() => CaptureCalls.Malformed(0);
    [Test] public void MissingDeferredRootRejected() => CaptureCalls.Malformed(1);
    [Test] public void UnbalancedCaptureRejected() => CaptureCalls.Malformed(2);
    [Test] public void CloseIncompleteCaptureRejected() => CaptureCalls.Malformed(3);
    [Test] public void SecondRootRejected() => CaptureCalls.Malformed(4);
    [Test] public void RawScalarDoesNotCompleteCapture() => CaptureCalls.Malformed(5);
    [Test] public void MissingLoaderInstance() => CaptureCalls.LoaderConstruction(true);
    [Test] public void InvalidLoaderInstance() => CaptureCalls.LoaderConstruction(false);
    [Test] public void ReaderRewindAndRetry() => CaptureCalls.RetryFailure();
    [Test] public void FactoryRequestSettingsSnapshots() => CaptureCalls.FactoryRequestSnapshots();
}
