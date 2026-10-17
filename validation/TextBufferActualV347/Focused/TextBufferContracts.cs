using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media.TextFormatting;

// These are source-guided public API invariants, not genuine runtime goldens.
// Genuine native initialization may be blocked; these are not frozen golden observations.
[NotInParallel]
public sealed class TextBufferContracts
{
    [Test]
    public void AllSourceGuidedPublicCasesAgainstActualPresentationCore()
    {
        string manifest = Environment.GetEnvironmentVariable("TEXTBUFFER_V347_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("TEXTBUFFER_V347_OUTPUT") ?? throw new InvalidOperationException("External receipt required.");
        string hash = Guard.Hash(manifest);
        using var document = JsonDocument.Parse(File.ReadAllText(manifest));
        var root = document.RootElement;
        string candidate = typeof(TextBufferContracts).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "TextBufferCandidateDirectory").Value!;
        var cases = new List<object>();
        bool passed = false; string? failure = null;
        void Audit()
        {
            Require(Guard.Hash(manifest) == hash, "Immutable parent manifest changed.");
            foreach (var source in root.GetProperty("sourceFiles").EnumerateObject())
                Require(Guard.Hash(source.Name) == source.Value.GetString(), "Immutable source changed: " + source.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                Require(Guard.Hash(binding.GetProperty("source").GetString()!) == binding.GetProperty("sha256").GetString(), "Immutable independent actor changed.");
                if (binding.GetProperty("mvid").ValueKind != JsonValueKind.String) continue;
                CheckLoaded(binding.GetProperty("runtime").GetString()!, binding.GetProperty("mvid").GetString()!);
            }
            foreach (var assembly in root.GetProperty("runnerManaged").EnumerateObject()) CheckLoaded(assembly.Name, assembly.Value.GetString()!);
            foreach (string name in Guard.Actors)
                Require(AppDomain.CurrentDomain.GetAssemblies().Count(a => a.GetName().Name == name && Path.GetFullPath(a.Location) == Path.Combine(root.GetProperty("runner").GetString()!, name + ".dll")) == 1, "Actual colocated loaded actor required: " + name);
        }
        static void CheckLoaded(string runtime, string mvid)
        {
            var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime)).ToArray();
            Require(loaded.Length == 0 || loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == mvid, "Manifest-bound loaded path/MVID mismatch: " + runtime);
        }
        Action[] actions = [ActualActorIdentity, DefaultReferencesAndRanges, ManagedReferenceConstructorsAndValidation,
            ManagedRangeConstructorsAndValidation, WrapperIdentityEqualityAndHashes, SafeBorrowedPointerConstructors,
            CulturePairPreservesExactInputs, TextSpansPreserveSignedLengthsAndValues];
        try
        {
            Require(candidate == root.GetProperty("actor").GetString(), "Compiled independent candidate directory must equal the parent actor tree.");
            Require(root.GetProperty("runnerManaged").TryGetProperty(typeof(TextBufferContracts).Assembly.Location, out _), "Actual test assembly must be bound in the parent runner manifest.");
            foreach (string name in Guard.Actors) _ = System.Reflection.Assembly.Load(new AssemblyName(name));
            Audit();
            for (int i = 0; i < actions.Length; i++)
            {
                try { actions[i](); Audit(); cases.Add(new { name = Guard.Cases[i], passed = true, error = (string?)null }); }
                catch (Exception error) { cases.Add(new { name = Guard.Cases[i], passed = false, error = error.ToString() }); throw; }
            }
            passed = true;
        }
        catch (Exception error) { failure = error.ToString(); throw; }
        finally
        {
            try { Audit(); }
            catch (Exception error) { passed = false; failure = error.ToString(); throw; }
            finally
            {
                string stat = File.ReadAllText($"/proc/{Environment.ProcessId}/stat");
                long startTicks = long.Parse(stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries)[19], CultureInfo.InvariantCulture);
                Guard.Save(output, new { passed, processId = Environment.ProcessId, processStartTicks = startTicks, manifestSha256 = hash, evidence = "source-guided invariants; genuine behavior unavailable", cases, failure,
                    loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }) });
            }
        }
    }

    private static void ActualActorIdentity()
    {
        Type[] types = [typeof(CharacterBufferReference), typeof(CharacterBufferRange), typeof(CultureSpecificCharacterBufferRange), typeof(TextSpan<>)];
        foreach (var type in types)
        {
            Require(type.IsPublic && type.Assembly.GetName().Name == "PresentationCore", "Canonical public PresentationCore owner: " + type);
            Require(Path.GetFullPath(type.Assembly.Location) == Path.Combine(AppContext.BaseDirectory, "PresentationCore.dll"), "Actual colocated PresentationCore must be loaded.");
        }
        Require(typeof(CharacterBufferReference).IsValueType && typeof(CharacterBufferRange).IsValueType, "Both buffer descriptors are value types.");
        Require(typeof(IEquatable<CharacterBufferReference>).IsAssignableFrom(typeof(CharacterBufferReference)) && typeof(IEquatable<CharacterBufferRange>).IsAssignableFrom(typeof(CharacterBufferRange)), "Canonical typed equality interfaces.");
        Require(!typeof(TextSpan<>).IsSealed && !typeof(CultureSpecificCharacterBufferRange).IsSealed, "Pairing classes remain inheritable.");
    }

    private static void DefaultReferencesAndRanges()
    {
        CharacterBufferReference reference = default;
        var constructed = new CharacterBufferReference();
        Require(reference == constructed && !(reference != constructed) && reference.Equals(constructed), "Default references compare equal.");
        Require(reference.Equals((object)constructed) && ((object)reference).Equals(constructed) && ((ValueType)reference).Equals(constructed), "Boxed/default equality dispatches publicly.");
        Require(!reference.Equals((object?)null) && !reference.Equals("wrong") && !reference.Equals((object)CharacterBufferRange.Empty), "Default reference object equality rejects other types and null.");
        Require(reference.GetHashCode() == 0 && ((object)reference).GetHashCode() == 0, "Default reference hash is zero.");
        CharacterBufferRange range = default;
        var empty = CharacterBufferRange.Empty;
        Require(range == empty && !(range != empty) && range.Equals(empty) && range.Length == 0, "Empty is default range.");
        Require(range.CharacterBufferReference == reference && range.GetHashCode() == 0, "Default range has default reference and zero hash.");
        Require(range.Equals((object)empty) && ((object)range).Equals(empty) && ((ValueType)range).Equals(empty), "Boxed range equality dispatches publicly.");
        Require(!range.Equals((object?)null) && !range.Equals("wrong") && !range.Equals((object)reference), "Default range object equality rejects other types and null.");
    }

    private static void ManagedReferenceConstructorsAndValidation()
    {
        foreach (var data in new[] { Array.Empty<char>(), new[] { 'a' }, new[] { 'a', '\0', '\uD83D', '\uDE00' } })
        {
            string text = new(data);
            foreach (int offset in Enumerable.Range(0, Math.Max(1, data.Length)))
            {
                var arrayReference = new CharacterBufferReference(data, offset);
                var stringReference = new CharacterBufferReference(text, offset);
                AssertReferenceCopy(arrayReference);
                AssertReferenceCopy(stringReference);
                Require(arrayReference != default && stringReference != default && arrayReference != stringReference, "Managed stores always create distinct live wrappers, including empty stores.");
            }
            foreach (int offset in new[] { int.MinValue, -1, Math.Max(1, data.Length), int.MaxValue })
            {
                Failure<ArgumentOutOfRangeException>(() => _ = new CharacterBufferReference(data, offset), "offsetToFirstChar");
                Failure<ArgumentOutOfRangeException>(() => _ = new CharacterBufferReference(text, offset), "offsetToFirstChar");
            }
        }
        foreach (int offset in new[] { -1, 0, int.MaxValue })
        {
            Failure<ArgumentNullException>(() => _ = new CharacterBufferReference((char[])null!, offset), "characterArray");
            Failure<ArgumentNullException>(() => _ = new CharacterBufferReference((string)null!, offset), "characterString");
        }
    }

    private static void ManagedRangeConstructorsAndValidation()
    {
        foreach (var data in new[] { Array.Empty<char>(), new[] { 'a' }, new[] { 'a', '\0', '\uD83D', '\uDE00' } })
        {
            string text = new(data);
            foreach (int offset in Enumerable.Range(0, Math.Max(1, data.Length)))
            {
                foreach (int length in Enumerable.Range(0, data.Length - offset + 1))
                {
                    var arrayRange = new CharacterBufferRange(data, offset, length);
                    var stringRange = new CharacterBufferRange(text, offset, length);
                    AssertRangeCopy(arrayRange, length);
                    AssertRangeCopy(stringRange, length);
                    Require(arrayRange != CharacterBufferRange.Empty && stringRange != CharacterBufferRange.Empty && arrayRange != stringRange, "Empty length does not discard a live wrapper.");
                }
                foreach (int length in new[] { int.MinValue, -1, data.Length - offset + 1, int.MaxValue })
                {
                    Failure<ArgumentOutOfRangeException>(() => _ = new CharacterBufferRange(data, offset, length), "characterLength");
                    Failure<ArgumentOutOfRangeException>(() => _ = new CharacterBufferRange(text, offset, length), "characterLength");
                }
            }
            foreach (int offset in new[] { int.MinValue, -1, Math.Max(1, data.Length), int.MaxValue })
            {
                foreach (int length in new[] { -1, 0, int.MaxValue })
                {
                    Failure<ArgumentOutOfRangeException>(() => _ = new CharacterBufferRange(data, offset, length), "offsetToFirstChar");
                    Failure<ArgumentOutOfRangeException>(() => _ = new CharacterBufferRange(text, offset, length), "offsetToFirstChar");
                }
            }
        }
        foreach (int offset in new[] { -1, 0, int.MaxValue })
        {
            foreach (int length in new[] { -1, 0, int.MaxValue })
            {
                Failure<ArgumentNullException>(() => _ = new CharacterBufferRange((char[])null!, offset, length), "characterArray");
                Failure<ArgumentNullException>(() => _ = new CharacterBufferRange((string)null!, offset, length), "characterString");
            }
        }
    }

    private static void WrapperIdentityEqualityAndHashes()
    {
        var backing = new[] { 'a', 'b', 'c' };
        string text = new(backing);
        var a = new CharacterBufferReference(backing, 0);
        var b = new CharacterBufferReference(backing, 0);
        var c = new CharacterBufferReference(backing, 1);
        var s = new CharacterBufferReference(text, 0);
        var s2 = new CharacterBufferReference(text, 0);
        foreach (var pair in new[] { (a, b), (a, c), (a, s), (s, s2), (a, default(CharacterBufferReference)) })
            AssertReferencesUnequal(pair.Item1, pair.Item2);
        var range = new CharacterBufferRange(backing, 0, 2);
        foreach (var other in new[] { new CharacterBufferRange(backing, 0, 2), new CharacterBufferRange(backing, 0, 1), new CharacterBufferRange(backing, 1, 2), new CharacterBufferRange(text, 0, 2), CharacterBufferRange.Empty })
            AssertRangesUnequal(range, other);
        backing[0] = 'z';
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        AssertReferenceCopy(a);
        AssertRangeCopy(range, 2);
        Require(range.GetHashCode() == (range.CharacterBufferReference.GetHashCode() ^ 2), "Range hash XORs its reference hash and length; opaque identity hashes are never assumed distinct or numerically fixed.");
    }

    private static unsafe void SafeBorrowedPointerConstructors()
    {
        foreach (int length in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            PointerFailure(null, length, false, typeof(ArgumentNullException), "characterString");
            PointerFailure(null, length, true, typeof(ArgumentNullException), "characterString");
        }
        char* stack = stackalloc char[4] { 'a', '\0', '\uD83D', '\uDE00' };
        foreach (int length in new[] { int.MinValue, -1, 0 })
        {
            PointerFailure(stack, length, false, typeof(ArgumentOutOfRangeException), "length");
            PointerFailure(stack, length, true, typeof(ArgumentOutOfRangeException), "length");
        }
        foreach (int length in new[] { 1, 4 }) AssertPointerLifetime(stack, length);
        var array = new[] { 'a', '\0', 'b' };
        fixed (char* pinned = array)
        {
            AssertPointerLifetime(pinned, array.Length);
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            AssertPointerLifetime(pinned, array.Length);
            array[0] = 'z';
            AssertPointerLifetime(pinned, array.Length);
        }
        string text = new(new[] { 'a', '\0', 'b' });
        fixed (char* pinned = text)
        {
            AssertPointerLifetime(pinned, text.Length);
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            AssertPointerLifetime(pinned, text.Length);
        }
        GC.KeepAlive(array); GC.KeepAlive(text);
    }

    private static unsafe void AssertPointerLifetime(char* pointer, int length)
    {
        // Every descriptor stays inside this live allocation/pinning scope; no memory is read through it.
        var reference = new CharacterBufferReference(pointer, length);
        var second = new CharacterBufferReference(pointer, length);
        var range = new CharacterBufferRange(pointer, length);
        var secondRange = new CharacterBufferRange(pointer, length);
        AssertReferenceCopy(reference);
        AssertReferencesUnequal(reference, second);
        AssertRangeCopy(range, length);
        AssertRangesUnequal(range, secondRange);
        Require(reference != default && range != CharacterBufferRange.Empty, "Valid pointer creates a live wrapper.");
        GC.Collect(); GC.WaitForPendingFinalizers();
        AssertReferenceCopy(reference);
        AssertRangeCopy(range, length);
    }

    private static unsafe void PointerFailure(char* pointer, int length, bool range, Type exceptionType, string parameter)
    {
        try
        {
            if (range) _ = new CharacterBufferRange(pointer, length);
            else _ = new CharacterBufferReference(pointer, length);
        }
        catch (Exception error)
        {
            Require(error.GetType() == exceptionType && error is ArgumentException argument && argument.ParamName == parameter, "Pointer validation preserves supported failure type, order and parameter.");
            return;
        }
        throw new InvalidOperationException("Expected supported pointer constructor validation failure.");
    }

    private static void CulturePairPreservesExactInputs()
    {
        var range = new CharacterBufferRange("abc", 1, 2);
        var custom = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), custom })
        {
            foreach (var input in new[] { default(CharacterBufferRange), CharacterBufferRange.Empty, range })
            {
                var pair = new CultureSpecificCharacterBufferRange(culture!, input);
                Require(ReferenceEquals(pair.CultureInfo, culture) && pair.CharacterBufferRange == input, "Culture pairing preserves exact culture reference including null, and exact range wrapper.");
            }
        }
        var mutable = new CultureSpecificCharacterBufferRange(custom, range);
        custom.NumberFormat.NegativeSign = "~";
        Require(ReferenceEquals(mutable.CultureInfo, custom) && mutable.CultureInfo.NumberFormat.NegativeSign == "~", "Mutable supplied culture is retained without cloning or normalization.");
    }

    private static void TextSpansPreserveSignedLengthsAndValues()
    {
        var token = new object();
        string text = new(new[] { 'x', '\0', 'y' });
        foreach (int length in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            foreach (int value in new[] { 0, int.MinValue, int.MaxValue })
            {
                var span = new TextSpan<int>(length, value);
                Require(span.Length == length && span.Value == value, "Integer TextSpan preserves all signed lengths and values.");
            }
            foreach (string? value in new[] { null, "", text })
            {
                var span = new TextSpan<string>(length, value!);
                Require(span.Length == length && ReferenceEquals(span.Value, value), "String TextSpan preserves exact reference, including null.");
            }
            foreach (object? value in new object?[] { null, token, text, 42 })
            {
                var span = new TextSpan<object>(length, value!);
                Require(span.Length == length && ReferenceEquals(span.Value, value), "Object TextSpan preserves exact reference, including null and existing boxes.");
            }
        }
    }

    private static void AssertReferenceCopy(CharacterBufferReference value)
    {
        var copy = value;
        IEquatable<CharacterBufferReference> typed = value;
        Require(value == copy && !(value != copy) && value.Equals(copy) && typed.Equals(copy), "Reference copies preserve typed equality.");
        Require(value.Equals((object)copy) && ((object)value).Equals(copy) && ((ValueType)value).Equals(copy), "Reference public object/base equality.");
        Require(!value.Equals((object?)null) && !value.Equals(new object()), "Reference object equality rejects null/wrong type.");
        Require(value.GetHashCode() == copy.GetHashCode() && value.GetHashCode() == ((object)value).GetHashCode(), "Reference copies and boxes retain identity hash.");
    }

    private static void AssertRangeCopy(CharacterBufferRange value, int expectedLength)
    {
        var copy = value;
        IEquatable<CharacterBufferRange> typed = value;
        Require(value.Length == expectedLength && value == copy && !(value != copy) && value.Equals(copy) && typed.Equals(copy), "Range copies preserve exact length and typed equality.");
        Require(value.Equals((object)copy) && ((object)value).Equals(copy) && ((ValueType)value).Equals(copy), "Range public object/base equality.");
        Require(!value.Equals((object?)null) && !value.Equals(new object()), "Range object equality rejects null/wrong type.");
        Require(value.GetHashCode() == copy.GetHashCode() && value.GetHashCode() == ((object)value).GetHashCode(), "Range copies and boxes retain hash.");
        Require(value.GetHashCode() == (value.CharacterBufferReference.GetHashCode() ^ expectedLength), "Public range hash uses reference hash XOR exact length.");
        AssertReferenceCopy(value.CharacterBufferReference);
    }

    private static void AssertReferencesUnequal(CharacterBufferReference first, CharacterBufferReference second)
    {
        Require(first != second && second != first && !(first == second) && !(second == first), "Reference operators compare distinct wrappers.");
        Require(!first.Equals(second) && !second.Equals(first) && !first.Equals((object)second) && !((object)first).Equals(second) && !((IEquatable<CharacterBufferReference>)first).Equals(second), "Reference typed/object/base equality compares wrapper identity.");
    }

    private static void AssertRangesUnequal(CharacterBufferRange first, CharacterBufferRange second)
    {
        Require(first != second && second != first && !(first == second) && !(second == first), "Range operators compare distinct wrappers.");
        Require(!first.Equals(second) && !second.Equals(first) && !first.Equals((object)second) && !((object)first).Equals(second) && !((IEquatable<CharacterBufferRange>)first).Equals(second), "Range typed/object/base equality compares wrapper identity.");
    }

    private static void Failure<T>(Action action, string parameter) where T : ArgumentException
    {
        try { action(); }
        catch (Exception error)
        {
            Require(error.GetType() == typeof(T) && error is ArgumentException argument && argument.ParamName == parameter, "Expected exact source-guided constructor failure " + typeof(T).Name + ":" + parameter + "; got " + error);
            return;
        }
        throw new InvalidOperationException("Expected constructor failure " + typeof(T).Name + ":" + parameter);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
