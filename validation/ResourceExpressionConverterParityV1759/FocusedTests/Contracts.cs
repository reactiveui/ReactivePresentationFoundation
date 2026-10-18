[assembly: NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CapabilitiesAndVirtualDispatch()
    {
        ResourceExpressionConverterReferenceCaller.VerifyCapabilities();
    }

    [Test]
    public void OriginalExpressionKeyIdentityAndExtensionRoundTrip()
    {
        ResourceExpressionConverterReferenceCaller.VerifyConversions();
    }

    [Test]
    public void ValidationOrderAndUnsupportedConversions()
    {
        ResourceExpressionConverterReferenceCaller.VerifyValidation();
    }

    [Test]
    public void LocalizedCanonicalDiagnostics()
    {
        ResourceExpressionConverterReferenceCaller.VerifyCultures();
    }

    [Test]
    public void ActualExpressionTypeDescriptorDiscovery()
    {
        ResourceExpressionConverterReferenceCaller.VerifyDiscovery();
    }
}

public sealed class PhysicalClosureContracts
{
    [Test]
    public void SealedPhysicalClosure() => ClosureGuard.Verify();
}
