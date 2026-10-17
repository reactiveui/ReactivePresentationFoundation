public sealed class Contracts
{
    [Test] public void InternalConstructionAndMetadata() => RequestBringIntoViewReferenceCaller.Construction();
    [Test] public void ProtectedDispatchAndFailures() => RequestBringIntoViewReferenceCaller.Dispatch();
    [Test] public void PublicRouteDispatchAndCleanup() => RequestBringIntoViewReferenceCaller.Route();
}
