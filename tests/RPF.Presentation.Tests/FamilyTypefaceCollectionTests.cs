// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;
using SC = System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the canonical mutable collection through its actual collection interfaces.</summary>
[NotInParallel]
public sealed class FamilyTypefaceCollectionTests
{
    /// <summary>The actual internal constructor, without supplying a public owner or alternate implementation.</summary>
    private const BindingFlags InternalConstructor = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>The canonical neutral duplicate diagnostic.</summary>
    private const string DuplicateMessage =
        "A FontFamily cannot have more than one FamilyTypeface with the same Style, Weight, and Stretch.";

    /// <summary>The canonical neutral enumerator diagnostic.</summary>
    private const string EnumeratorMessage = "No current object to return.";

    /// <summary>The canonical index parameter name.</summary>
    private const string IndexParameter = "index";

    /// <summary>The canonical array parameter name.</summary>
    private const string ArrayParameter = "array";

    /// <summary>An incompatible nongeneric input.</summary>
    private const string WrongInput = "wrong";

    /// <summary>The six interfaces and genuine internal construction retain a mutable, instance-owned collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "CA1859", Justification = "The generic interface property is the contract under test.")]
    public async Task InternalConstructionAndCollectionContracts()
    {
        const int InterfaceCount = 6;
        var type = typeof(FamilyTypefaceCollection);
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetConstructor(InternalConstructor, null, Type.EmptyTypes, null)!.IsAssembly).IsTrue();
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(InterfaceCount);
        var collection = Create();
        ICollection<FamilyTypeface> generic = collection;
        SC.IList list = collection;
        SC.ICollection nongeneric = collection;
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(generic.IsReadOnly).IsFalse();
        await Assert.That(list.IsReadOnly).IsFalse();
        await Assert.That(list.IsFixedSize).IsFalse();
        await Assert.That(nongeneric.IsSynchronized).IsFalse();
        await Assert.That(ReferenceEquals(nongeneric.SyncRoot, collection)).IsTrue();
        await Assert.That(ReferenceEquals(nongeneric.SyncRoot, ((SC.ICollection)Create()).SyncRoot)).IsFalse();
        await Assert.That(collection.Contains(null!)).IsFalse();
        await Assert.That(collection.IndexOf(null!)).IsEqualTo(-1);
        await Assert.That(collection.Remove(null!)).IsFalse();
        await Assert.That(collection.Contains(new())).IsFalse();
        collection.Clear();
        await Assert.That(collection.Count).IsEqualTo(0);
    }

    /// <summary>Front, middle and tail insertions preserve identity through full and spare storage growth.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertionPreservesLookupOrderThroughGrowth()
    {
        const int MiddleIndex = 2;
        var a = Face(FontWeights.Thin);
        var b = Face(FontWeights.Light);
        var c = Face(FontWeights.Normal);
        var d = Face(FontWeights.Medium);
        var e = Face(FontWeights.Bold);
        var f = Face(FontWeights.ExtraBold);
        var g = Face(FontWeights.Black);
        var collection = Create();
        collection.Insert(0, a);
        collection.Add(c);
        collection.Insert(1, b);
        await AssertItems(collection, a, b, c);
        collection.Insert(0, d);
        await AssertItems(collection, d, a, b, c);
        collection.Insert(collection.Count, e);
        collection.Insert(MiddleIndex, f);
        collection.Insert(collection.Count, g);
        await AssertItems(collection, d, a, f, b, c, e, g);

        var fullFront = Create(a, b);
        fullFront.Insert(0, c);
        await AssertItems(fullFront, c, a, b);
        var spareMiddle = Create(a, c, d);
        spareMiddle.Insert(1, b);
        await AssertItems(spareMiddle, a, b, c, d);

        SC.IList list = Create();
        await Assert.That(list.Add(a)).IsEqualTo(0);
        list.Insert(0, b);
        await Assert.That(list.Add(c)).IsEqualTo(MiddleIndex);
        await Assert.That(ReferenceEquals(list[1], a)).IsTrue();
        await AssertItems((FamilyTypefaceCollection)list, b, a, c);
    }

    /// <summary>Insertion compares only current differentiators, including derived objects and ignored metrics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateInsertionRejectsEqualDistinctFacesAtomically()
    {
        const double IgnoredUnderlinePosition = 0.25;
        const double IgnoredCapsHeight = 0.5;
        const int DistinctFaceCount = 4;
        var original = new FamilyTypeface();
        var equal = new DerivedTypeface
        {
            DeviceFontName = "another device",
            UnderlinePosition = IgnoredUnderlinePosition,
            CapsHeight = IgnoredCapsHeight,
        };
        equal.DeviceFontCharacterMetrics.Add(0x41, new("1,2"));
        var collection = Create(original);
        await Assert.That(Capture(() => collection.Add(equal)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => collection.Insert(0, equal)) is ArgumentException { ParamName: null }).IsTrue();
        SC.IList list = collection;
        await Assert.That(Capture(() => list.Add(equal)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => list.Insert(1, original)) is ArgumentException { ParamName: null }).IsTrue();
        await AssertItems(collection, original);
        await Assert.That(collection.Contains(equal)).IsTrue();
        await Assert.That(list.Contains(equal)).IsTrue();
        await Assert.That(list.IndexOf(equal)).IsEqualTo(0);

        collection.Add(new() { Style = FontStyles.Italic });
        collection.Add(new() { Weight = FontWeights.Bold });
        collection.Add(new() { Stretch = FontStretches.Condensed });
        await Assert.That(collection.Count).IsEqualTo(DistinctFaceCount);
    }

    /// <summary>Both indexer setters allow duplicates and searches always find the first currently equal face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssignmentAndMutableDifferentiatorsAllowDuplicates()
    {
        var first = Face(FontWeights.Normal);
        var second = Face(FontWeights.Bold);
        var third = Face(FontWeights.Light);
        var equal = new DerivedTypeface();
        var collection = Create(first, second, third);
        collection[1] = equal;
        ((SC.IList)collection)[2] = first;
        await AssertItems(collection, first, equal, first);
        await Assert.That(collection.IndexOf(equal)).IsEqualTo(0);
        await Assert.That(collection.Remove(equal)).IsTrue();
        await AssertItems(collection, equal, first);
        ((SC.IList)collection).Remove(first);
        await AssertItems(collection, first);

        var mutable = Create(first, second);
        second.Weight = FontWeights.Normal;
        await Assert.That(mutable.IndexOf(second)).IsEqualTo(0);
        first.Style = FontStyles.Italic;
        await Assert.That(mutable.IndexOf(new())).IsEqualTo(1);
        await Assert.That(mutable.Remove(new())).IsTrue();
        await AssertItems(mutable, first);
    }

    /// <summary>All removal routes shift lookup order, tolerate absent values and support clear followed by reuse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovalClearAndReusePreserveReferences()
    {
        const string WrongType = "wrong type";
        var a = Face(FontWeights.Thin);
        var b = Face(FontWeights.Normal);
        var c = Face(FontWeights.Bold);
        var d = Face(FontWeights.Black);
        var collection = Create(a, b, c, d);
        collection.RemoveAt(1);
        await AssertItems(collection, a, c, d);
        await Assert.That(collection.Remove(new() { Weight = FontWeights.Bold })).IsTrue();
        collection.RemoveAt(collection.Count - 1);
        await AssertItems(collection, a);
        await Assert.That(collection.Remove(b)).IsFalse();
        await Assert.That(collection.Remove(null!)).IsFalse();
        await Assert.That(collection.Contains(null!)).IsFalse();
        await Assert.That(collection.IndexOf(null!)).IsEqualTo(-1);
        SC.IList list = collection;
        list.Remove(WrongType);
        list.Remove(null);
        await Assert.That(list.Contains(WrongType)).IsFalse();
        await Assert.That(list.Contains(null)).IsFalse();
        await Assert.That(list.IndexOf(WrongType)).IsEqualTo(-1);
        await Assert.That(list.IndexOf(null)).IsEqualTo(-1);
        list.Remove(a);
        await Assert.That(collection.Count).IsEqualTo(0);
        collection.Add(b);
        collection.Clear();
        collection.Clear();
        collection.Add(c);
        await AssertItems(collection, c);
    }

    /// <summary>Null checks and nongeneric conversion run before index checks, and failed mutations retain state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutationValidationOrderAndBoundsAreCanonical()
    {
        const int PastInsertionEnd = 2;
        var original = new FamilyTypeface();
        var other = Face(FontWeights.Bold);
        var collection = Create(original);
        SC.IList list = collection;
        foreach (var index in new[] { int.MinValue, -1, 1, int.MaxValue })
        {
            await Assert.That(CaptureRead(() => collection[index]) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
            await Assert.That(CaptureRead(() => list[index]) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
            await Assert.That(Capture(() => collection.RemoveAt(index)) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
            await Assert.That(Capture(() => collection[index] = other) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
            await Assert.That(Capture(() => list[index] = other) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
            await Assert.That(Capture(() => collection[index] = null!) is ArgumentNullException { ParamName: "item" }).IsTrue();
            await Assert.That(Capture(() => list[index] = null) is ArgumentNullException { ParamName: "obj" }).IsTrue();
            await Assert.That(Capture(() => list[index] = WrongInput) is ArgumentException { ParamName: null }).IsTrue();
        }

        foreach (var index in new[] { int.MinValue, -1, PastInsertionEnd, int.MaxValue })
        {
            await Assert.That(Capture(() => collection.Insert(index, original)) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
            await Assert.That(Capture(() => list.Insert(index, original)) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
            await Assert.That(Capture(() => collection.Insert(index, null!)) is ArgumentNullException { ParamName: "item" }).IsTrue();
            await Assert.That(Capture(() => list.Insert(index, null)) is ArgumentNullException { ParamName: "obj" }).IsTrue();
            await Assert.That(Capture(() => list.Insert(index, WrongInput)) is ArgumentException { ParamName: null }).IsTrue();
        }

        await Assert.That(Capture(() => collection.Add(null!)) is ArgumentNullException { ParamName: "item" }).IsTrue();
        await Assert.That(Capture(() => list.Add(null)) is ArgumentNullException { ParamName: "obj" }).IsTrue();
        await Assert.That(Capture(() => list.Add(1)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => collection[0] = null!) is ArgumentNullException { ParamName: "item" }).IsTrue();
        await AssertItems(collection, original);
        collection.Clear();
        await Assert.That(CaptureRead(() => collection[0]) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
        await Assert.That(Capture(() => collection.RemoveAt(0)) is ArgumentOutOfRangeException { ParamName: IndexParameter }).IsTrue();
    }

    /// <summary>Typed and nongeneric copies preserve order, references and untouched destination slots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyToAcceptsAssignableArrayElements()
    {
        var a = new FamilyTypeface();
        var b = Face(FontWeights.Bold);
        var sentinel = Face(FontWeights.Black);
        var collection = Create(a, b);
        var typed = new[] { sentinel, sentinel, sentinel, sentinel };
        collection.CopyTo(typed, 1);
        await Assert.That(ReferenceEquals(typed[0], sentinel)).IsTrue();
        await Assert.That(ReferenceEquals(typed[1], a)).IsTrue();
        await Assert.That(ReferenceEquals(typed[2], b)).IsTrue();
        await Assert.That(ReferenceEquals(typed[3], sentinel)).IsTrue();
        var objects = new object[2];
        ((SC.ICollection)collection).CopyTo(objects, 0);
        await Assert.That(ReferenceEquals(objects[0], a)).IsTrue();
        await Assert.That(ReferenceEquals(objects[1], b)).IsTrue();
        var exact = new FamilyTypeface[2];
        ((SC.ICollection)collection).CopyTo(exact, 0);
        await Assert.That(ReferenceEquals(exact[1], b)).IsTrue();
    }

    /// <summary>Copy validation retains rank, element type, end-index and space ordering even for empty lists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1020", Justification = "The canonical rank validation requires a multidimensional destination array.")]
    public async Task CopyToValidationOrderAndEmptyArrayQuirks()
    {
        var empty = Create();
        var populated = Create(new(), Face(FontWeights.Bold));
        foreach (var collection in new[] { empty, populated })
        {
            SC.ICollection copy = collection;
            await Assert.That(Capture(() => collection.CopyTo(null!, -1)) is ArgumentNullException { ParamName: ArrayParameter }).IsTrue();
            await Assert.That(Capture(() => copy.CopyTo(null!, -1)) is ArgumentNullException { ParamName: ArrayParameter }).IsTrue();
            await Assert.That(Capture(() => copy.CopyTo(new string[1, 1], int.MaxValue)) is ArgumentException { ParamName: null }).IsTrue();
            foreach (var incompatible in new Array[] { Array.Empty<string>(), new int[1], new DerivedTypeface[1] })
            {
                await Assert.That(Capture(() => copy.CopyTo(incompatible, int.MaxValue)) is ArgumentException { ParamName: null }).IsTrue();
            }

            await Assert.That(Capture(() => collection.CopyTo([], 0)) is ArgumentException { ParamName: null }).IsTrue();
            await Assert.That(Capture(() => collection.CopyTo(new FamilyTypeface[1], 1)) is ArgumentException { ParamName: null }).IsTrue();
            await Assert.That(Capture(() => copy.CopyTo(new object[1], int.MaxValue)) is ArgumentException { ParamName: null }).IsTrue();
            await Assert.That(Capture(() => copy.CopyTo(new object[1], int.MinValue)) is ArgumentException { ParamName: null }).IsTrue();
        }

        var destination = new FamilyTypeface[1];
        empty.CopyTo(destination, 0);
        empty.CopyTo(destination, -1);
        empty.CopyTo([], -1);
        ((SC.ICollection)empty).CopyTo(new object[1], -1);
        await Assert.That(destination[0] is null).IsTrue();
        await Assert.That(Capture(() => populated.CopyTo(destination, 0)) is ArgumentException { ParamName: null }).IsTrue();
        await Assert.That(Capture(() => populated.CopyTo(new FamilyTypeface[3], -1)) is ArgumentOutOfRangeException).IsTrue();
        await Assert.That(Capture(() => ((SC.ICollection)populated).CopyTo(new object[3], -1)) is ArgumentOutOfRangeException).IsTrue();
    }

    /// <summary>Rank-one arrays with nonzero lower bounds are delegated to the runtime's actual Array.Copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyToDelegatesNonzeroLowerBounds()
    {
        const int ArrayLength = 3;
        const int NegativeLowerBound = -2;
        const int UncheckedEmptyIndex = -100;
        var face = new FamilyTypeface();
        var collection = Create(face);
        var positive = Array.CreateInstance(typeof(FamilyTypeface), [ArrayLength], [1]);
        ((SC.ICollection)collection).CopyTo(positive, 1);
        await Assert.That(ReferenceEquals(positive.GetValue(1), face)).IsTrue();
        var negative = Array.CreateInstance(typeof(object), [ArrayLength], [NegativeLowerBound]);
        ((SC.ICollection)collection).CopyTo(negative, NegativeLowerBound);
        await Assert.That(ReferenceEquals(negative.GetValue(NegativeLowerBound), face)).IsTrue();
        await Assert.That(Capture(() => ((SC.ICollection)collection).CopyTo(positive, 0)) is ArgumentOutOfRangeException).IsTrue();
        ((SC.ICollection)Create()).CopyTo(positive, UncheckedEmptyIndex);
    }

    /// <summary>Current, Reset and Dispose preserve the canonical generic and nongeneric differences.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratorCurrentResetAndDisposeQuirks()
    {
        var first = new FamilyTypeface();
        var second = Face(FontWeights.Bold);
        var collection = Create(first, second);
        using var generic = collection.GetEnumerator();
        var nongeneric = ((SC.IEnumerable)collection).GetEnumerator();
        await Assert.That(ReferenceEquals(generic, nongeneric)).IsFalse();
        await Assert.That(generic.Current is null).IsTrue();
        await Assert.That(CaptureRead(() => nongeneric.Current) is InvalidOperationException).IsTrue();
        await Assert.That(generic.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(generic.Current, first)).IsTrue();
        await Assert.That(nongeneric.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(nongeneric.Current, first)).IsTrue();
        await Assert.That(generic.MoveNext()).IsTrue();
        ((SC.IEnumerator)generic).Reset();
        await Assert.That(ReferenceEquals(generic.Current, second)).IsTrue();
        await Assert.That(ReferenceEquals(((SC.IEnumerator)generic).Current, second)).IsTrue();
        generic.Dispose();
        await Assert.That(ReferenceEquals(generic.Current, second)).IsTrue();
        await Assert.That(generic.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(generic.Current, first)).IsTrue();
        await Assert.That(generic.MoveNext()).IsTrue();
        await Assert.That(generic.MoveNext()).IsFalse();
        await Assert.That(generic.MoveNext()).IsFalse();
        await Assert.That(generic.Current is null).IsTrue();
        await Assert.That(CaptureRead(() => ((SC.IEnumerator)generic).Current) is InvalidOperationException).IsTrue();
        ((SC.IEnumerator)generic).Reset();
        await Assert.That(generic.Current is null).IsTrue();
        await Assert.That(generic.MoveNext()).IsTrue();
        nongeneric.Reset();
        await Assert.That(ReferenceEquals(nongeneric.Current, first)).IsTrue();
        ((IDisposable)nongeneric).Dispose();
    }

    /// <summary>Live enumeration reads replacements and index shifts while retaining the already selected object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationObservesMutationWithoutVersionChecks()
    {
        var a = Face(FontWeights.Thin);
        var b = Face(FontWeights.Normal);
        var c = Face(FontWeights.Bold);
        var d = Face(FontWeights.Black);
        var collection = Create(a, b, c);
        using var iterator = collection.GetEnumerator();
        await Assert.That(iterator.MoveNext()).IsTrue();
        collection[0] = d;
        await Assert.That(ReferenceEquals(iterator.Current, a)).IsTrue();
        collection[1] = a;
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(iterator.Current, a)).IsTrue();
        collection.Insert(0, b);
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(iterator.Current, a)).IsTrue();
        collection.RemoveAt(0);
        await Assert.That(iterator.MoveNext()).IsFalse();
        ((SC.IEnumerator)iterator).Reset();
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(iterator.Current, d)).IsTrue();
        collection.Clear();
        await Assert.That(ReferenceEquals(iterator.Current, d)).IsTrue();
        await Assert.That(iterator.MoveNext()).IsFalse();
        await Assert.That(iterator.Current is null).IsTrue();
    }

    /// <summary>An exhausted enumerator can resume after growth, skipping the first appended index.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExhaustedEnumeratorCanResumeAfterGrowth()
    {
        var a = Face(FontWeights.Thin);
        var b = Face(FontWeights.Normal);
        var c = Face(FontWeights.Bold);
        var collection = Create();
        using var iterator = collection.GetEnumerator();
        ((SC.IEnumerator)iterator).Reset();
        await Assert.That(iterator.MoveNext()).IsFalse();
        await Assert.That(iterator.MoveNext()).IsFalse();
        collection.Add(a);
        await Assert.That(iterator.MoveNext()).IsFalse();
        collection.Add(b);
        collection.Add(c);
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(iterator.Current, c)).IsTrue();
        await Assert.That(iterator.MoveNext()).IsFalse();
        collection.Clear();
        ((SC.IEnumerator)iterator).Reset();
        collection.Add(a);
        await Assert.That(iterator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(iterator.Current, a)).IsTrue();
    }

    /// <summary>Every retained satellite supplies all six genuine diagnostics under distinct formatting and UI cultures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalizedDiagnosticsUseEveryRetainedCulture()
    {
        var previousUi = CultureInfo.CurrentUICulture;
        var previousFormat = CultureInfo.CurrentCulture;
        var resources = new ResourceManager(
            "System.Windows.Media.FamilyTypefaceCollectionResources",
            typeof(FamilyTypefaceCollection).Assembly);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            foreach (var culture in new[]
            {
                string.Empty, "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant",
            })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                var selected = resources.GetResourceSet(CultureInfo.CurrentUICulture, true, false)!;
                await Assert.That(selected is not null).IsTrue();
                await AssertLocalizedDiagnostics(selected!);
            }

            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            await Assert.That(Capture(static () => Create(Face(FontWeights.Normal)).Add(new()))!.Message).IsEqualTo(DuplicateMessage);
            var emptyIterator = ((SC.IEnumerable)Create()).GetEnumerator();
            await Assert.That(CaptureRead(() => emptyIterator.Current)!.Message).IsEqualTo(EnumeratorMessage);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-CA");
            await Assert.That(Capture(static () => ((SC.IList)Create()).Add(WrongInput))!.Message)
                .IsEqualTo("Impossible de convertir le type 'System.String' en 'System.Windows.Media.FamilyTypeface'.");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUi;
            CultureInfo.CurrentCulture = previousFormat;
        }
    }

    /// <summary>Checks each canonical diagnostic against the current culture's retained resource set.</summary>
    /// <param name="selected">The exact satellite, without parent fallback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [SuppressMessage("Performance", "PSH1020", Justification = "The canonical array-rank diagnostic requires a multidimensional destination array.")]
    private static async Task AssertLocalizedDiagnostics(ResourceSet selected)
    {
        var collection = Create(new(), Face(FontWeights.Bold));
        SC.IList list = collection;
        SC.ICollection copy = collection;
        await AssertMessage(Capture(() => collection.Add(new())), selected, "CompositeFont_DuplicateTypeface");
        await AssertMessage(Capture(() => list.Add(WrongInput)), selected, "CannotConvertType", typeof(string), typeof(FamilyTypeface));
        await AssertMessage(
            Capture(() => copy.CopyTo(new string[1, 1], int.MaxValue)),
            selected,
            "Collection_CopyTo_ArrayCannotBeMultidimensional");
        await AssertMessage(
            Capture(() => copy.CopyTo(Array.Empty<string>(), int.MaxValue)),
            selected,
            "CannotConvertType",
            typeof(FamilyTypeface[]),
            typeof(string));
        await AssertMessage(
            Capture(() => copy.CopyTo(new object[1], 1)),
            selected,
            "Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength",
            IndexParameter,
            ArrayParameter);
        await AssertMessage(
            Capture(() => copy.CopyTo(new object[1], 0)),
            selected,
            "Collection_CopyTo_NumberOfElementsExceedsArrayLength",
            0,
            ArrayParameter);
        var iterator = ((SC.IEnumerable)collection).GetEnumerator();
        await AssertMessage(CaptureRead(() => iterator.Current), selected, "Enumerator_VerifyContext");
    }

    /// <summary>Invokes the actual internal constructor and populates the actual collection through its public Add.</summary>
    /// <param name="items">The initial distinct typefaces.</param>
    /// <returns>The actual collection under test.</returns>
    private static FamilyTypefaceCollection Create(params FamilyTypeface[] items)
    {
        var constructor = typeof(FamilyTypefaceCollection).GetConstructor(
            InternalConstructor,
            null,
            Type.EmptyTypes,
            null)!;
        var collection = (FamilyTypefaceCollection)constructor.Invoke(null);
        foreach (var item in items)
        {
            collection.Add(item);
        }

        return collection;
    }

    /// <summary>Creates a real typeface with a distinct weight.</summary>
    /// <param name="weight">The differentiating weight.</param>
    /// <returns>The real mutable typeface.</returns>
    private static FamilyTypeface Face(FontWeight weight) => new() { Weight = weight };

    /// <summary>Asserts exact lookup identities rather than the typeface's value equality.</summary>
    /// <param name="collection">The collection being observed.</param>
    /// <param name="expected">The expected objects in lookup order.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertItems(FamilyTypefaceCollection collection, params FamilyTypeface[] expected)
    {
        await Assert.That(collection.Count).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(ReferenceEquals(collection[index], expected[index])).IsTrue();
        }
    }

    /// <summary>Checks an operation's diagnostic against the directly selected genuine resource.</summary>
    /// <param name="error">The captured operation exception.</param>
    /// <param name="selected">The exact satellite, without parent fallback.</param>
    /// <param name="resourceName">The canonical resource key.</param>
    /// <param name="arguments">The genuine formatting arguments.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertMessage(Exception? error, ResourceSet selected, string resourceName, params object[] arguments)
    {
        await Assert.That(error is ArgumentException { ParamName: null } or InvalidOperationException).IsTrue();
        await Assert.That(error!.Message).IsEqualTo(string.Format(
            CultureInfo.CurrentCulture,
            selected.GetString(resourceName)!,
            arguments));
    }

    /// <summary>Captures a failed mutation without a reflection wrapper.</summary>
    /// <param name="operation">The actual collection operation.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Captures reads without requiring callers to discard property expressions.</summary>
    /// <param name="operation">The actual collection read.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? CaptureRead(Func<object?> operation)
    {
        try
        {
            _ = operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Checks that legal public derivation does not change differentiator equality.</summary>
    private sealed class DerivedTypeface : FamilyTypeface;
}
