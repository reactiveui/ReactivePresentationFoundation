// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the stylus point change data, the event route's branch stack, the drag event data, and the typed data object reads.</summary>
public sealed class DataAndRoutingTests
{
    /// <summary>The format the checks store a number under.</summary>
    private const string NumberFormat = "num";

    /// <summary>The number the checks store.</summary>
    private const int StoredNumber = 42;

    /// <summary>The format the typed check reads.</summary>
    private const string TypedFormat = "typed";

    /// <summary>The number the typed check returns.</summary>
    private const int TypedNumber = 7;

    /// <summary>The first branch node the route check pushes.</summary>
    private const string FirstNode = "first";

    /// <summary>The source of the first branch node.</summary>
    private const string FirstSource = "firstSource";

    /// <summary>The second branch node the route check pushes.</summary>
    private const string SecondNode = "second";

    /// <summary>The source of the second branch node.</summary>
    private const string SecondSource = "secondSource";

    /// <summary>The stylus point change event data keeps the new and previous points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StylusPointsReplacedEventArgsKeepBothCollections()
    {
        var next = new StylusPointCollection();
        var previous = new StylusPointCollection();
        var args = new StylusPointsReplacedEventArgs(next, previous);

        await Assert.That(args.NewStylusPoints).IsSameReferenceAs(next);
        await Assert.That(args.PreviousStylusPoints).IsSameReferenceAs(previous);
        await Assert.That(() => new StylusPointsReplacedEventArgs(null!, previous)).Throws<ArgumentNullException>();
        await Assert.That(() => new StylusPointsReplacedEventArgs(next, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>The route's branch nodes come off in the reverse order they went on, and an empty route has none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventRouteStacksBranchNodes()
    {
        var route = new EventRoute(Mouse.MouseDownEvent);
        await Assert.That(route.PeekBranchNode()).IsNull();
        await Assert.That(route.PeekBranchSource()).IsNull();
        await Assert.That(route.PopBranchNode()).IsNull();

        route.PushBranchNode(FirstNode, FirstSource);
        route.PushBranchNode(SecondNode, SecondSource);
        await Assert.That(route.PeekBranchNode()).IsEqualTo(SecondNode);
        await Assert.That(route.PeekBranchSource()).IsEqualTo(SecondSource);

        await Assert.That(route.PopBranchNode()).IsEqualTo(SecondNode);
        await Assert.That(route.PopBranchNode()).IsEqualTo(FirstNode);
        await Assert.That(route.PopBranchNode()).IsNull();
    }

    /// <summary>A route rejects a null event, a null target, and a null handler.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventRouteRejectsNullArguments()
    {
        await Assert.That(static () => new EventRoute(null!)).Throws<ArgumentNullException>();

        var route = new EventRoute(Mouse.MouseDownEvent);
        RoutedEventHandler handler = static (_, _) => { };
        await Assert.That(() => route.Add(null!, handler, false)).Throws<ArgumentNullException>();
        var target = new object();
        await Assert.That(() => route.Add(target, null!, false)).Throws<ArgumentNullException>();
    }

    /// <summary>Drag event data keeps the dragged data, the keys held, the allowed effects, and the effect the target sets. The effect starts as the allowed effects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DragEventArgsKeepTheirValues()
    {
        var data = new DataObject();
        var args = CreateDragEventArgs(data, DragDropKeyStates.LeftMouseButton, DragDropEffects.Copy);

        await Assert.That(args.Data).IsSameReferenceAs(data);
        await Assert.That(args.KeyStates).IsEqualTo(DragDropKeyStates.LeftMouseButton);
        await Assert.That(args.AllowedEffects).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(args.Effects).IsEqualTo(DragDropEffects.Copy);

        args.Effects = DragDropEffects.Copy;
        await Assert.That(args.Effects).IsEqualTo(DragDropEffects.Copy);
    }

    /// <summary>A data object reads a stored value as the requested type, and returns false for a missing or different format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataObjectReadsValuesAsTheRequestedType()
    {
        var data = new DataObject();
        data.SetData("text");
        data.SetData(NumberFormat, StoredNumber);

        await Assert.That(DataObjectExtensions.TryGetData<string>(data, out var text)).IsTrue();
        await Assert.That(text).IsEqualTo("text");
        await Assert.That(DataObjectExtensions.TryGetData<int>(data, NumberFormat, out var number)).IsTrue();
        await Assert.That(number).IsEqualTo(StoredNumber);
        await Assert.That(DataObjectExtensions.TryGetData<int>(data, out _)).IsFalse();
        await Assert.That(DataObjectExtensions.TryGetData<int>(data, "missing", out _)).IsFalse();
        await Assert.That(DataObjectExtensions.TryGetData<string>(data, NumberFormat, true, out _)).IsFalse();
        await Assert.That(static () => DataObjectExtensions.TryGetData<string>(null!, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>A typed data object answers the reads itself, using the format and the conversion setting it is given.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedDataObjectAnswersTheReads()
    {
        var data = new TypedData(TypedNumber);

        await Assert.That(DataObjectExtensions.TryGetData<int>(data, TypedFormat, false, out var number)).IsTrue();
        await Assert.That(number).IsEqualTo(TypedNumber);
        await Assert.That(data.LastFormat).IsEqualTo(TypedFormat);
        await Assert.That(data.LastAutoConvert).IsFalse();
    }

    /// <summary>Creates drag event data through its internal constructor, since drag operations are not raised on this platform.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="keyStates">The keys held during the drag.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <returns>The drag event data.</returns>
    private static DragEventArgs CreateDragEventArgs(IDataObject data, DragDropKeyStates keyStates, DragDropEffects allowedEffects)
    {
        var constructor = typeof(DragEventArgs).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            [typeof(IDataObject), typeof(DragDropKeyStates), typeof(DragDropEffects)]);
        return (DragEventArgs)constructor!.Invoke([data, keyStates, allowedEffects]);
    }

    /// <summary>A typed data object that records the format and conversion setting of its last read.</summary>
    private sealed class TypedData : ITypedDataObject
    {
        /// <summary>The value the reads return.</summary>
        private readonly int _value;

        /// <summary>Initializes a new instance of the <see cref="TypedData"/> class.</summary>
        /// <param name="value">The value the reads return.</param>
        public TypedData(int value) => _value = value;

        /// <summary>Gets the format of the last typed read.</summary>
        public string LastFormat { get; private set; } = string.Empty;

        /// <summary>Gets the conversion setting of the last typed read.</summary>
        public bool LastAutoConvert { get; private set; }

        /// <inheritdoc/>
        public bool TryGetData<T>(out T data)
        {
            data = (T)(object)_value;
            return true;
        }

        /// <inheritdoc/>
        public bool TryGetData<T>(string format, out T data) => TryGetData(format, true, out data);

        /// <inheritdoc/>
        public bool TryGetData<T>(string format, bool autoConvert, out T data)
        {
            LastFormat = format;
            LastAutoConvert = autoConvert;
            return TryGetData(out data);
        }

        /// <inheritdoc/>
        public bool TryGetData<T>(string format, Func<System.Reflection.Metadata.TypeName, Type> resolver, bool autoConvert, out T data) =>
            TryGetData(format, autoConvert, out data);

        /// <inheritdoc/>
        public object? GetData(Type format) => null;

        /// <inheritdoc/>
        public object? GetData(string format) => null;

        /// <inheritdoc/>
        public object? GetData(string format, bool autoConvert) => null;

        /// <inheritdoc/>
        public bool GetDataPresent(Type format) => false;

        /// <inheritdoc/>
        public bool GetDataPresent(string format) => false;

        /// <inheritdoc/>
        public bool GetDataPresent(string format, bool autoConvert) => false;

        /// <inheritdoc/>
        public string[] GetFormats() => [];

        /// <inheritdoc/>
        public string[] GetFormats(bool autoConvert) => [];

        /// <inheritdoc/>
        public void SetData(Type format, object data) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void SetData(object data) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void SetData(string format, object data) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void SetData(string format, object data, bool autoConvert) => throw new NotSupportedException();
    }
}
