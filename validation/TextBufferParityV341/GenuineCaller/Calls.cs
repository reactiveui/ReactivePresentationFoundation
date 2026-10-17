using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media.TextFormatting;

public static class TextBufferReferenceCalls
{
    public static unsafe string Availability()
    {
        var rows = new Rows();
        rows.Add("reference/default", () => Observe(default(CharacterBufferReference)));
        rows.Add("reference/string", () => Observe(new CharacterBufferReference("abc", 1)));
        rows.Add("reference/array", () => Observe(new CharacterBufferReference(new[] { 'a', 'b' }, 0)));
        rows.Add("range/string", () => Observe(new CharacterBufferRange("abc", 1, 2)));
        rows.Add("range/empty", () => Observe(CharacterBufferRange.Empty));
        rows.Add("culture", () => Observe(new CultureSpecificCharacterBufferRange(CultureInfo.InvariantCulture, CharacterBufferRange.Empty), CultureInfo.InvariantCulture, CharacterBufferRange.Empty));
        rows.Add("span", () => Observe(new TextSpan<int>(1, 17), 17));
        char[] memory = ['a', 'b'];
        fixed (char* pointer = memory) AvailabilityPointer(rows, pointer);
        return rows.Json();
    }

    private static unsafe void AvailabilityPointer(Rows rows, char* pointer) => rows.Add("range/pointer", () => Observe(new CharacterBufferRange(pointer, 2)));

    public static unsafe string Run()
    {
        var rows = new Rows();
        var savedCulture = CultureInfo.CurrentCulture;
        var savedUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            foreach (string cultureName in new[] { "", "fr-FR", "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
                ManagedConstructors(rows, "culture/" + (cultureName.Length == 0 ? "invariant" : cultureName));
            }
            ReferenceSamples(rows);
            RangeSamples(rows);
            CultureSamples(rows);
            SpanSamples(rows);
            char[] memory = ['A', '\0', '\uD800', '\uDC00', '\u03A9', 'Z', '7', '8'];
            char[] otherMemory = (char[])memory.Clone();
            fixed (char* pointer = memory)
            fixed (char* otherPointer = otherMemory)
                PointerSamples(rows, pointer, otherPointer);
        }
        finally
        {
            CultureInfo.CurrentCulture = savedCulture;
            CultureInfo.CurrentUICulture = savedUiCulture;
        }
        return rows.Json();
    }

    private static void ManagedConstructors(Rows rows, string prefix)
    {
        (string id, string? value)[] inputs = [("null", null), ("empty", ""), ("one", "A"), ("five", "A\0\uD800\uDC00\u03A9")];
        int[] offsets = [int.MinValue, -1, 0, 1, 2, 4, 5, 6, int.MaxValue];
        int[] lengths = [int.MinValue, -1, 0, 1, 2, 4, 5, 6, int.MaxValue];
        foreach (var input in inputs)
        {
            string? text = input.value;
            char[]? array = text?.ToCharArray();
            foreach (int offset in offsets)
            {
                rows.Add($"{prefix}/reference/string/{input.id}/{offset}", () => Observe(new CharacterBufferReference(text!, offset)));
                rows.Add($"{prefix}/reference/array/{input.id}/{offset}", () => Observe(new CharacterBufferReference(array!, offset)));
                foreach (int length in lengths)
                {
                    rows.Add($"{prefix}/range/string/{input.id}/{offset}/{length}", () => Observe(new CharacterBufferRange(text!, offset, length)));
                    rows.Add($"{prefix}/range/array/{input.id}/{offset}/{length}", () => Observe(new CharacterBufferRange(array!, offset, length)));
                }
            }
        }
    }

    private static void ReferenceSamples(Rows rows)
    {
        char[] array = ['a', 'b', 'c'];
        string text = new(array);
        var original = new CharacterBufferReference(array, 0);
        var samples = new List<(string id, CharacterBufferReference value)>
        {
            ("default", default), ("array/original", original), ("array/copy", original),
            ("array/reconstructed", new(array, 0)), ("array/clone", new((char[])array.Clone(), 0)),
            ("array/offset1", new(array, 1)), ("array/empty", new(Array.Empty<char>(), 0)),
            ("string/original", new(text, 0)), ("string/reconstructed", new(text, 0)),
            ("string/equal-content", new(new string(array), 0)), ("string/offset1", new(text, 1)),
            ("string/empty", new(string.Empty, 0))
        };
        ReferencePairs(rows, "reference/samples", samples);
        rows.Add("reference/array-mutation", () =>
        {
            int hash = original.GetHashCode();
            array[0] = 'Z';
            return new { sameAsCopy = original.Equals(samples[1].value), hashStable = hash == original.GetHashCode(), observation = Observe(original) };
        });
    }

    private static void RangeSamples(Rows rows)
    {
        char[] array = ['a', 'b', 'c'];
        string text = new(array);
        var original = new CharacterBufferRange(array, 0, 3);
        var samples = new List<(string id, CharacterBufferRange value)>
        {
            ("default", default), ("empty", CharacterBufferRange.Empty), ("array/original", original),
            ("array/copy", original), ("array/reconstructed", new(array, 0, 3)),
            ("array/clone", new((char[])array.Clone(), 0, 3)), ("array/zero-length", new(array, 0, 0)),
            ("array/offset1", new(array, 1, 2)), ("array/empty", new(Array.Empty<char>(), 0, 0)),
            ("string/original", new(text, 0, 3)), ("string/reconstructed", new(text, 0, 3)),
            ("string/equal-content", new(new string(array), 0, 3)), ("string/zero-length", new(text, 0, 0)),
            ("string/offset1", new(text, 1, 2)), ("string/empty", new(string.Empty, 0, 0))
        };
        RangePairs(rows, "range/samples", samples);
        rows.Add("range/array-mutation", () =>
        {
            int hash = original.GetHashCode();
            array[1] = 'Z';
            return new { sameAsCopy = original.Equals(samples[2].value), hashStable = hash == original.GetHashCode(), observation = Observe(original) };
        });
        rows.Add("range/separate-reference-construction", () => new { equal = original.CharacterBufferReference.Equals(new CharacterBufferReference(array, 0)) });
    }

    private static unsafe void PointerSamples(Rows rows, char* pointer, char* otherPointer)
    {
        // Pointers are valid only inside Run's fixed scopes. No input length exceeds live allocation bounds.
        foreach (int length in new[] { int.MinValue, -1, 0, 1, 2, 7, 8 })
        {
            rows.Add($"pointer/reference/non-null/{length}", () => Observe(new CharacterBufferReference(pointer, length)));
            rows.Add($"pointer/range/non-null/{length}", () => Observe(new CharacterBufferRange(pointer, length)));
        }
        foreach (int length in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            rows.Add($"pointer/reference/null/{length}", () => Observe(new CharacterBufferReference((char*)0, length)));
            rows.Add($"pointer/range/null/{length}", () => Observe(new CharacterBufferRange((char*)0, length)));
        }
        var reference = new CharacterBufferReference(pointer, 8);
        ReferencePairs(rows, "pointer/reference/samples", new()
        {
            ("default", default), ("original", reference), ("copy", reference),
            ("reconstructed", new(pointer, 8)), ("shorter", new(pointer, 2)),
            ("next-character", new(pointer + 1, 7)), ("other-allocation", new(otherPointer, 8))
        });
        var range = new CharacterBufferRange(pointer, 8);
        RangePairs(rows, "pointer/range/samples", new()
        {
            ("default", default), ("empty", CharacterBufferRange.Empty), ("original", range), ("copy", range),
            ("reconstructed", new(pointer, 8)), ("shorter", new(pointer, 2)),
            ("next-character", new(pointer + 1, 7)), ("other-allocation", new(otherPointer, 8))
        });
    }

    private static void ReferencePairs(Rows rows, string prefix, List<(string id, CharacterBufferReference value)> samples)
    {
        foreach (var a in samples)
        {
            rows.Add($"{prefix}/observe/{a.id}", () => Observe(a.value));
            foreach (var b in samples)
                rows.Add($"{prefix}/pair/{a.id}/{b.id}", () => new
                {
                    typed = a.value.Equals(b.value), boxed = a.value.Equals((object)b.value),
                    contract = ((IEquatable<CharacterBufferReference>)a.value).Equals(b.value),
                    equal = a.value == b.value, unequal = a.value != b.value,
                    equalImpliesEqualHash = !a.value.Equals(b.value) || a.value.GetHashCode() == b.value.GetHashCode()
                });
        }
    }

    private static void RangePairs(Rows rows, string prefix, List<(string id, CharacterBufferRange value)> samples)
    {
        foreach (var a in samples)
        {
            rows.Add($"{prefix}/observe/{a.id}", () => Observe(a.value));
            foreach (var b in samples)
                rows.Add($"{prefix}/pair/{a.id}/{b.id}", () => new
                {
                    typed = a.value.Equals(b.value), boxed = a.value.Equals((object)b.value),
                    contract = ((IEquatable<CharacterBufferRange>)a.value).Equals(b.value),
                    equal = a.value == b.value, unequal = a.value != b.value,
                    equalImpliesEqualHash = !a.value.Equals(b.value) || a.value.GetHashCode() == b.value.GetHashCode(),
                    referenceEqual = a.value.CharacterBufferReference.Equals(b.value.CharacterBufferReference)
                });
        }
    }

    private static void CultureSamples(Rows rows)
    {
        var range = new CharacterBufferRange("abc", 1, 2);
        (string id, CharacterBufferRange value)[] ranges = [("default", default), ("empty", CharacterBufferRange.Empty), ("text", range), ("zero-length", new("abc", 1, 0))];
        CultureInfo?[] cultures = [null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("en"), CultureInfo.GetCultureInfo("en-US"), new CultureInfo("fr-FR"), new CultureInfo("tr-TR")];
        for (int i = 0; i < cultures.Length; i++)
        {
            var culture = cultures[i];
            foreach (var sample in ranges)
                rows.Add($"culture-specific/{i}/{sample.id}", () => Observe(new CultureSpecificCharacterBufferRange(culture!, sample.value), culture, sample.value));
        }
        rows.Add("culture-specific/mutable-culture", () =>
        {
            var culture = new CultureInfo("en-US");
            var value = new CultureSpecificCharacterBufferRange(culture, range);
            culture.NumberFormat.NumberDecimalSeparator = "|";
            return new { sameCulture = ReferenceEquals(value.CultureInfo, culture), decimalSeparator = value.CultureInfo.NumberFormat.NumberDecimalSeparator, rangeEqual = value.CharacterBufferRange.Equals(range) };
        });
        rows.Add("culture-specific/class-identity", () =>
        {
            var a = new CultureSpecificCharacterBufferRange(null!, range);
            var b = new CultureSpecificCharacterBufferRange(null!, range);
            return new { self = a.Equals(a), distinct = a.Equals(b), equalsNull = a.Equals(null), referenceEqual = ReferenceEquals(a, b) };
        });
    }

    private static void SpanSamples(Rows rows)
    {
        int[] lengths = [int.MinValue, -1, 0, 1, 2, int.MaxValue];
        foreach (int length in lengths)
        {
            foreach (int value in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
                rows.Add($"span/int/{length}/{value}", () => Observe(new TextSpan<int>(length, value), value));
            string?[] strings = [null, "", "A\0\uD800\uDC00\u03A9"];
            for (int i = 0; i < strings.Length; i++)
            {
                string? value = strings[i];
                rows.Add($"span/string/{length}/{i}", () => Observe(new TextSpan<string?>(length, value), value));
            }
            object?[] objects = [null, new object(), new List<int> { 1, 2 }, "text", 17];
            for (int i = 0; i < objects.Length; i++)
            {
                object? value = objects[i];
                rows.Add($"span/object/{length}/{i}", () => Observe(new TextSpan<object?>(length, value), value));
            }
        }
        rows.Add("span/object/mutation", () =>
        {
            var list = new List<int> { 1 };
            var value = new TextSpan<object>(-1, list);
            list.Add(2);
            return new { value.Length, same = ReferenceEquals(value.Value, list), contents = ((List<int>)value.Value).ToArray() };
        });
        rows.Add("span/class-identity", () =>
        {
            var a = new TextSpan<int>(1, 3);
            var b = new TextSpan<int>(1, 3);
            return new { self = a.Equals(a), distinct = a.Equals(b), equalsNull = a.Equals(null), referenceEqual = ReferenceEquals(a, b) };
        });
    }

    private static object Observe(CharacterBufferReference value) => new
    {
        equalsSelf = value.Equals(value), boxedSelf = value.Equals((object)value),
        contractSelf = ((IEquatable<CharacterBufferReference>)value).Equals(value),
        equalsDefault = value.Equals(default(CharacterBufferReference)), equalsNull = value.Equals((object?)null),
        equalsString = value.Equals((object)""), equalsRange = value.Equals((object)default(CharacterBufferRange)),
        hashStable = value.GetHashCode() == value.GetHashCode(), hashEqualsCopy = value.GetHashCode() == ((CharacterBufferReference)(object)value).GetHashCode(),
        defaultHash = default(CharacterBufferReference).GetHashCode()
    };

    private static object Observe(CharacterBufferRange value) => new
    {
        value.Length, reference = Observe(value.CharacterBufferReference),
        equalsSelf = value.Equals(value), boxedSelf = value.Equals((object)value),
        contractSelf = ((IEquatable<CharacterBufferRange>)value).Equals(value),
        equalsDefault = value.Equals(default(CharacterBufferRange)), equalsEmpty = value.Equals(CharacterBufferRange.Empty),
        equalsNull = value.Equals((object?)null), equalsString = value.Equals((object)""), equalsReference = value.Equals((object)default(CharacterBufferReference)),
        referenceGetterStable = value.CharacterBufferReference.Equals(value.CharacterBufferReference),
        hashStable = value.GetHashCode() == value.GetHashCode(), hashEqualsCopy = value.GetHashCode() == ((CharacterBufferRange)(object)value).GetHashCode(),
        hashXorReference = value.GetHashCode() ^ value.CharacterBufferReference.GetHashCode(), defaultHash = default(CharacterBufferRange).GetHashCode()
    };

    private static object Observe(CultureSpecificCharacterBufferRange value, CultureInfo? culture, CharacterBufferRange range) => new
    {
        cultureName = value.CultureInfo?.Name, cultureIsNull = value.CultureInfo is null,
        sameCulture = ReferenceEquals(value.CultureInfo, culture), rangeEqual = value.CharacterBufferRange.Equals(range),
        range = Observe(value.CharacterBufferRange), cultureGetterStable = ReferenceEquals(value.CultureInfo, value.CultureInfo)
    };

    private static object Observe<T>(TextSpan<T> span, T input) => new
    {
        span.Length, valueType = span.Value?.GetType().FullName, valueIsNull = span.Value is null,
        value = span.Value is null || span.Value is string || span.Value is int ? (object?)span.Value : null,
        sameReference = typeof(T).IsValueType ? (bool?)null : ReferenceEquals(span.Value, input),
        equalInput = EqualityComparer<T>.Default.Equals(span.Value, input),
        getterStable = EqualityComparer<T>.Default.Equals(span.Value, span.Value)
    };

    private static object Diagnostic(Exception exception) => new
    {
        type = exception.GetType().FullName, message = exception.Message, hresult = exception.HResult,
        parameter = (exception as ArgumentException)?.ParamName, stack = exception.StackTrace,
        inner = exception.InnerException is null ? null : Diagnostic(exception.InnerException),
        loaderExceptions = exception is ReflectionTypeLoadException load ? load.LoaderExceptions.Select(e => e is null ? null : Diagnostic(e)).ToArray() : null,
        aggregateExceptions = exception is AggregateException aggregate ? aggregate.InnerExceptions.Select(Diagnostic).ToArray() : null
    };

    private sealed class Rows
    {
        private readonly List<object> rows = new();
        private readonly HashSet<string> ids = new(StringComparer.Ordinal);
        public void Add(string id, Func<object?> action)
        {
            if (!ids.Add(id)) throw new InvalidOperationException("Duplicate observation ID: " + id);
            try { rows.Add(new { id, value = action(), error = (object?)null }); }
            catch (Exception exception) { rows.Add(new { id, value = (object?)null, error = Diagnostic(exception) }); }
        }
        public string Json() => JsonSerializer.Serialize(rows);
    }
}
