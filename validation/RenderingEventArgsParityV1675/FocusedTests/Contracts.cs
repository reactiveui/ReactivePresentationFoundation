public sealed class RenderingContracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => RenderingEventArgsReferenceCaller.Shape();
    [Test] public void StandaloneInternalConstruction() => RenderingEventArgsReferenceCaller.StandaloneInternalConstruction();
    [Test] public void StablePayload() => RenderingEventArgsReferenceCaller.StablePayload();
}
