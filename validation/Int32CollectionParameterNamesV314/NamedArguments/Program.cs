using System.Security.Cryptography;
using System.Windows.Media;

if (args.Length != 1)
{
    throw new ArgumentException("Use <absolute-actual-after-PresentationCore.dll>.");
}

var loadedAssembly = typeof(Int32Collection).Assembly.Location;
Require(Path.IsPathFullyQualified(args[0]), "absolute expected actor path");
var expectedHash = SHA256.HashData(File.ReadAllBytes(args[0]));
var loadedHash = SHA256.HashData(File.ReadAllBytes(loadedAssembly));
Require(expectedHash.SequenceEqual(loadedHash), "loaded actual actor hash");
Require(typeof(Int32Collection).GetField("_items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) is not null, "actual producer marker");
var values = new Int32Collection();
values.Add(value: 11);
values.Insert(index: 0, value: 7);
Require(values.Count == 2 && values[0] == 7 && values[1] == 11, "Add/Insert");
Require(values.Contains(value: 11) && !values.Contains(value: 13), "Contains");
Require(values.IndexOf(value: 7) == 0 && values.IndexOf(value: 13) == -1, "IndexOf");
var copy = new[] { -1, -1, -1, -1 };
values.CopyTo(array: copy, index: 1);
Require(copy.SequenceEqual(new[] { -1, 7, 11, -1 }), "CopyTo");
Require(values.Remove(value: 7) && !values.Remove(value: 13), "Remove");
Require(values.Count == 1 && values[0] == 11, "Remove result");
var enumerator = values.GetEnumerator();
Require(enumerator.MoveNext() && enumerator.Current == 11 && !enumerator.MoveNext(), "Enumerator");
Console.WriteLine("PASS: six public canonical named-argument forms compiled against the actual product; basic actual assertions passed.");
Console.WriteLine("Actual PresentationCore SHA256: " + Convert.ToHexString(loadedHash).ToLowerInvariant());

static void Require(bool condition, string operation)
{
    if (!condition)
    {
        throw new InvalidOperationException("Actual Int32Collection assertion failed: " + operation);
    }
}
