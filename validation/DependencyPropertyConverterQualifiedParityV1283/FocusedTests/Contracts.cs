public sealed class Contracts
{
    [Test] public void PhysicalCandidateClosure() => ClosureGuard.Verify();
    [Test] public void CapabilitiesAndIdentity() => DependencyPropertyConverterQualifiedReferenceCaller.Capabilities();
    [Test] public void QualifiedRegistrationLookup() => DependencyPropertyConverterQualifiedReferenceCaller.Qualified();
    [Test] public void NullOrderingAndFailures() => DependencyPropertyConverterQualifiedReferenceCaller.Failures();
    [Test] public void UnsupportedBaml()
    {
        var converter = new System.Windows.Markup.DependencyPropertyConverter();
        try { converter.ConvertFrom(new Context(), null, new byte[] { 0, 0 }); }
        catch (NotSupportedException) { return; }
        throw new InvalidOperationException("BAML must remain explicitly unsupported");
    }
    private sealed class Context : System.ComponentModel.ITypeDescriptorContext
    {
        public System.ComponentModel.IContainer? Container => null;
        public object? Instance => null;
        public System.ComponentModel.PropertyDescriptor? PropertyDescriptor => null;
        public object? GetService(Type serviceType) => null;
        public bool OnComponentChanging() => true;
        public void OnComponentChanged() { }
    }
}
