public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Shape() => FragmentNavigationReferenceCaller.Shape();
    [Test] public void Payloads() => FragmentNavigationReferenceCaller.Payloads();
    [Test] public void Flags() => FragmentNavigationReferenceCaller.Flags();
    [Test] public void DelegateInvocation() => FragmentNavigationReferenceCaller.DelegateInvocation();
    [Test] public void DelegateErrors() => FragmentNavigationReferenceCaller.DelegateErrors();
}
