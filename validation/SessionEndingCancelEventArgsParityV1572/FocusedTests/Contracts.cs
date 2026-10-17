public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => SessionEndingReferenceCaller.Shape();
    [Test] public void Reasons() => SessionEndingReferenceCaller.Reasons();
    [Test] public void Cancellation() => SessionEndingReferenceCaller.Cancellation();
    [Test] public void DelegateInvocation() => SessionEndingReferenceCaller.DelegateInvocation();
    [Test] public void DelegateErrors() => SessionEndingReferenceCaller.DelegateErrors();
}
