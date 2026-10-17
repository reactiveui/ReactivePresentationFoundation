public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => ExitReferenceCaller.Shape();
    [Test] public void InitialCodes() => ExitReferenceCaller.InitialCodes();
    [Test] public void Mutation() => ExitReferenceCaller.Mutation();
    [Test] public void DelegateInvocation() => ExitReferenceCaller.DelegateInvocation();
    [Test] public void DelegateErrors() => ExitReferenceCaller.DelegateErrors();
}
