[NotInParallel]
public sealed class Contracts
{
    [Test] public void InitialLoadAndExplicitRefresh() => Probe.Lifecycle();
    [Test] public void NestedInitializationAndDeferrals() => Probe.Deferrals();
    [Test] public void PublicationAndErrorTransitions() => Probe.Publication();
    [Test] public void CapturedDispatcherWorkerPublication() => Probe.WorkerPublication();
    [Test] public void GenuineVirtualExtensionPoints() => Probe.ExtensionPoints();
    [Test] public void CompletionFailureLeavesPublishedState() => Probe.CompletionFailure();
    [Test] public void NotificationFailureStopsRemainingNotifications() => Probe.NotificationFailure();
}
