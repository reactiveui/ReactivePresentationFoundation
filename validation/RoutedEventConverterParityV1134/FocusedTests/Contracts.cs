public sealed class Contracts
{
    [Test] public void PhysicalCandidateClosure() => ClosureGuard.Verify();
    [Test] public void PublicCapabilities() => RoutedEventConverterReferenceCaller.Capabilities();
    [Test] public void OwnerResolutionAndRegistration() => RoutedEventConverterReferenceCaller.QualifiedAndRegistration();
    [Test] public void AmbientResolutionAndServiceFailures() => RoutedEventConverterReferenceCaller.AmbientAndMissingServices();
    [Test] public void ConversionFailuresAndNullOrder() => RoutedEventConverterReferenceCaller.Failures();
    [Test] public void ActualWriterAndRoutedDelivery() => RoutedEventConverterReferenceCaller.WriterAndRoute();
    [Test] public void ActualWriterAmbientTargetType() => RoutedEventConverterReferenceCaller.WriterAmbient();
}
