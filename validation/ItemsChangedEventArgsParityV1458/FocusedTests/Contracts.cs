public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Metadata() => ItemsChangedEventArgsReferenceCaller.Metadata();
    [Test] public void Payloads() => ItemsChangedEventArgsReferenceCaller.Payloads();
    [Test] public void Copies() => ItemsChangedEventArgsReferenceCaller.Copies();
    [Test] public void DelegateIdentity() => ItemsChangedEventArgsReferenceCaller.DelegateIdentity();
    [Test] public void DelegateMulticast() => ItemsChangedEventArgsReferenceCaller.DelegateMulticast();
}
