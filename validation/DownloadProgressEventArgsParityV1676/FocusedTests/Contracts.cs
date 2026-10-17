public sealed class DownloadProgressContracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void StandaloneInternalConstructorSurface() => StandaloneConstruction.Surface();
    [Test] public void StandalonePayloadIdentityAndStability() => StandaloneConstruction.Values();
}
