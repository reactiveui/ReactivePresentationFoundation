using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Xml;
public sealed class NativeManifestTests
{
    [Test]
    [Arguments("a.xml", false)]
    [Arguments("/a/../b.xml", false)]
    [Arguments("/a/./b.xml", false)]
    [Arguments("/a.xml", true)]
    [Arguments("/A%20b.xml", true)]
    public async Task PartUriValidation(string uri, bool valid)
    {
        using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package);
        using var reader = XmlReader.Create(new StringReader($"<Object xmlns='http://www.w3.org/2000/09/xmldsig#'><Manifest><Reference URI='{uri}?ContentType=application/xml'><DigestMethod Algorithm='urn:test'/><DigestValue>AQ==</DigestValue></Reference></Manifest></Object>"));
        reader.ReadToFollowing("Manifest");
        var type = typeof(PackageDigitalSignatureManager).Assembly.GetType("MS.Internal.IO.Packaging.XmlSignatureManifest", true)!;
        var method = type.GetMethod("ParseManifest", BindingFlags.Static | BindingFlags.NonPublic)!;
        bool succeeded;
        try
        {
            method.Invoke(null, [manager, reader, null, null, null]);
            succeeded = true;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is XmlException)
        {
            succeeded = false;
        }
        await Assert.That(succeeded).IsEqualTo(valid);
    }
}
