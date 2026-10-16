public sealed class Tests
{
    [Test]
    public void ContractOnActualProduct()
    {
        if (Contract.Run() != 41) throw new InvalidOperationException("Caller contract failed.");
        var product = typeof(System.Windows.Controls.AlternationConverter).Assembly;
        Console.WriteLine($"LOADED {product.Location} {product.ManifestModule.ModuleVersionId}");
    }
}
