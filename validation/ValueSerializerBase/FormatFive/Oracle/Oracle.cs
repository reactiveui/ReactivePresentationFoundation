using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Markup;

namespace ValueSerializerHelperFormatAdmission;

// Public-only SOURCE proposal. No formatting outcome is prescribed.
public static class Oracle
{
    private static readonly Exception OriginalFailure = new InvalidOperationException("own-formatting-callback");
    private static readonly List<string> Trace = [];

    public static object Run(string caseId, string expectedPath, string expectedSha)
    {
        var assembly = typeof(ValueSerializer).Assembly;
        var path = Path.GetFullPath(assembly.Location);
        var sha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        if (path != Path.GetFullPath(expectedPath) || sha != expectedSha
            || assembly.GetCustomAttributesData().Any(attribute =>
                attribute.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
        {
            throw new InvalidOperationException("Official implementation path/hash/reference guard failed.");
        }

        Trace.Clear();
        var serializer = new ProbeSerializer();
        object observation = caseId switch
        {
            "generic-value" => new
            {
                from = Capture(() => serializer.FromError(new List<int>())),
                to = Capture(() => serializer.ToError(new List<int>(), typeof(string))),
            },
            "generic-nested-destination" => new
            {
                generic = Capture(() => serializer.ToError(null, typeof(Dictionary<string, List<int>>))),
                nested = Capture(() => serializer.ToError(null, typeof(OwnOuter.OwnNested))),
            },
            "type-delegator" => Capture(() => serializer.ToError(new object(), new DiagnosticType(false))),
            "throwing-fullname" => Capture(() => serializer.ToError(new object(), new DiagnosticType(true))),
            "null-destination" => Capture(() => serializer.ToError(new ThrowingValue(), null)),
            _ => throw new ArgumentException("Unknown finite selector.", nameof(caseId)),
        };
        return new { caseId, assembly = new { path, sha256 = sha, identity = assembly.FullName }, observation, trace = Trace.ToArray() };
    }

    private static object Capture(Func<Exception> operation)
    {
        try { return new { returned = true, error = Describe(operation()) }; }
        catch (Exception failure) { return new { returned = false, error = Describe(failure) }; }
    }

    private static object Describe(Exception error) => new
    {
        type = error.GetType().AssemblyQualifiedName,
        error.Message,
        error.HResult,
        parameter = (error as ArgumentException)?.ParamName,
        originalFailure = ReferenceEquals(error, OriginalFailure),
        inner = error.InnerException is { } inner ? Describe(inner) : null,
    };

    // Own subclass legally exposes the protected APIs; no private reflection.
    public sealed class ProbeSerializer : ValueSerializer
    {
        public Exception FromError(object? value) => GetConvertFromException(value);
        public Exception ToError(object? value, Type? destinationType) => GetConvertToException(value, destinationType);
    }

    // These are OWN public BCL virtual overrides, never Microsoft private members.
    public sealed class DiagnosticType(bool throwFullName) : TypeDelegator(typeof(int))
    {
        public override string? FullName
        {
            get
            {
                Trace.Add("destination.FullName");
                if (throwFullName) throw OriginalFailure;
                return "own-full-name";
            }
        }
        public override string Name
        {
            get { Trace.Add("destination.Name"); return "own-name"; }
        }
        public override string ToString()
        {
            Trace.Add("destination.ToString");
            return "own-to-string";
        }
    }

    public sealed class ThrowingValue
    {
        public override string ToString()
        {
            Trace.Add("value.ToString");
            throw OriginalFailure;
        }
    }
    public sealed class OwnOuter
    {
        public sealed class OwnNested;
    }
}
