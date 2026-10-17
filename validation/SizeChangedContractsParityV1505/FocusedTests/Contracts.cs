public sealed class Contracts
{
    [Test] public void PhysicalClosure() => ClosureGuard.Verify();
    [Test] public void Metadata() => SizeChangedContractsReferenceCaller.Metadata();
    [Test] public void Payloads() => SizeChangedContractsReferenceCaller.Payloads();
    [Test] public void Copies() => SizeChangedContractsReferenceCaller.Copies();
    [Test] public void DelegateIdentity() => SizeChangedContractsReferenceCaller.DelegateIdentity();
    [Test] public void DelegateMulticast() => SizeChangedContractsReferenceCaller.DelegateMulticast();
}
