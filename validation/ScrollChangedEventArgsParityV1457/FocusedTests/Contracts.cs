public sealed class Contracts
{
    [Test] public void ConstructionAndMetadata() => ScrollChangedReferenceCaller.Construction();
    [Test] public void ProtectedDispatchAndFailures() => ScrollChangedReferenceCaller.Dispatch();
    [Test] public void PublicRouteDispatchAndCleanup() => ScrollChangedReferenceCaller.Route();
}
