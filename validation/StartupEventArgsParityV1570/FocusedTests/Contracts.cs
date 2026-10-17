public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => StartupReferenceCaller.Shape();
    [Test] public void Arguments() => StartupReferenceCaller.Arguments();
    [Test] public void DefaultAction() => StartupReferenceCaller.DefaultAction();
    [Test] public void DelegateInvocation() => StartupReferenceCaller.DelegateInvocation();
    [Test] public void DelegateErrors() => StartupReferenceCaller.DelegateErrors();
}
