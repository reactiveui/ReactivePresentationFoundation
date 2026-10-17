public sealed class Contracts
{
    [Test] public void InternalConstructionAndMetadata() => DataTransferReferenceCaller.Construction();
    [Test] public void ProtectedDispatchAndFailures() => DataTransferReferenceCaller.Dispatch();
    [Test] public void PublicRouteDispatchAndCleanup() => DataTransferReferenceCaller.Route();
}
