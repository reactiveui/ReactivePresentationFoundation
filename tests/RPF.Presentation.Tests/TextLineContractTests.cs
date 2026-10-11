// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the text line contract using a consumer-defined implementation.</summary>
public sealed class TextLineContractTests
{
    /// <summary>The number of public properties declared by WPF's TextLine.</summary>
    private const int PropertyCount = 21;

    /// <summary>The number of abstract operations declared by WPF's TextLine.</summary>
    private const int AbstractMethodCount = 13;

    /// <summary>The number of abstract properties declared by WPF's TextLine.</summary>
    private const int AbstractPropertyCount = 19;

    /// <summary>The number of protected constructors declared by WPF's TextLine.</summary>
    private const int ConstructorCount = 2;

    /// <summary>A negative scale that must be retained verbatim.</summary>
    private const double NegativeScale = -1.5;

    /// <summary>Checks the default scale and default truncation status.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultConstructorUsesTextScaleAndLineIsNotTruncated()
    {
        using TextLine line = new ProbeLine();
        await Assert.That(line.PixelsPerDip).IsEqualTo(new ProbeSource().PixelsPerDip);
        await Assert.That(line.IsTruncated).IsFalse();
    }

    /// <summary>Checks that both scale entry points store the supplied value as-is.</summary>
    /// <param name="scale">The scale supplied by the consumer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(NegativeScale)]
    [Arguments(0.0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task ExplicitScaleIsPreservedByConstructorAndSetter(double scale)
    {
        using TextLine line = new ProbeLine(scale);
        using TextLine defaultLine = new ProbeLine { PixelsPerDip = scale };

        long expected = BitConverter.DoubleToInt64Bits(scale);
        await Assert.That(BitConverter.DoubleToInt64Bits(line.PixelsPerDip)).IsEqualTo(expected);
        await Assert.That(BitConverter.DoubleToInt64Bits(defaultLine.PixelsPerDip)).IsEqualTo(expected);
    }

    /// <summary>Checks that disposal through the interface dispatches to the consumer override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposableInterfaceCallsTheOverride()
    {
        ProbeLine line = new();
        ((IDisposable)line).Dispose();
        await Assert.That(line.IsDisposed).IsTrue();
    }

    /// <summary>Checks the protected constructors and the public abstract and concrete members.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritanceSurfaceMatchesWpf()
    {
        Type lineType = typeof(TextLine);
        const BindingFlags PublicMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
        const BindingFlags NonPublicConstructors = BindingFlags.Instance | BindingFlags.NonPublic;
        await Assert.That(lineType.IsAbstract).IsTrue();
        await Assert.That(lineType.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(lineType.GetConstructors(NonPublicConstructors).Length).IsEqualTo(ConstructorCount);
        await Assert.That(lineType.GetConstructor(NonPublicConstructors, null, Type.EmptyTypes, null)!.IsFamily).IsTrue();
        await Assert.That(lineType.GetConstructor(NonPublicConstructors, null, [typeof(double)], null)!.IsFamily).IsTrue();

        PropertyInfo[] properties = lineType.GetProperties(PublicMembers);
        await Assert.That(properties.Length).IsEqualTo(PropertyCount);
        PropertyInfo dpi = lineType.GetProperty(nameof(TextLine.PixelsPerDip), PublicMembers)!;
        await Assert.That(dpi.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(dpi.SetMethod!.IsPublic).IsTrue();
        await Assert.That(dpi.GetMethod.GetCustomAttribute<CompilerGeneratedAttribute>()).IsNull();
        await Assert.That(dpi.SetMethod.GetCustomAttribute<CompilerGeneratedAttribute>()).IsNull();

        MethodInfo truncationGetter = lineType.GetProperty(nameof(TextLine.IsTruncated), PublicMembers)!.GetMethod!;
        await Assert.That(truncationGetter.IsVirtual && !truncationGetter.IsAbstract && !truncationGetter.IsFinal).IsTrue();
        await Assert.That(Array.FindAll(properties, static property => property.GetMethod!.IsAbstract).Length).IsEqualTo(AbstractPropertyCount);
        MethodInfo[] abstractMethods = Array.FindAll(lineType.GetMethods(PublicMembers), static method => !method.IsSpecialName && method.IsAbstract);
        await Assert.That(abstractMethods.Length).IsEqualTo(AbstractMethodCount);
        ParameterInfo collapseArgument = lineType.GetMethod(nameof(TextLine.Collapse), PublicMembers)!.GetParameters()[0];
        await Assert.That(collapseArgument.GetCustomAttribute<ParamArrayAttribute>()).IsNotNull();
    }

    /// <summary>Checks cloning and repeated disposal when no break record is present.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecordFreeBreakCanBeClonedBeforeAndAfterDisposal()
    {
        Type breakType = typeof(TextLineBreak);
        await Assert.That(breakType.IsSealed).IsTrue();
        await Assert.That(breakType.GetConstructors().Length).IsEqualTo(0);
        MethodInfo[] protectedMethods = breakType.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        MethodInfo? finalizer = Array.Find(protectedMethods, static method => method.IsFamily && method.GetBaseDefinition().DeclaringType == typeof(object));
        await Assert.That(finalizer is { IsVirtual: true, IsFinal: false }).IsTrue();

        ConstructorInfo constructor = breakType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];
        object?[] arguments = constructor.GetParameters().Length == 0 ? [] : [null, IntPtr.Zero];
        using TextLineBreak lineBreak = (TextLineBreak)constructor.Invoke(arguments);
        using TextLineBreak clone = lineBreak.Clone();
        await Assert.That(ReferenceEquals(lineBreak, clone)).IsFalse();
        lineBreak.Dispose();
        lineBreak.Dispose();
        using TextLineBreak cloneAfterDisposal = lineBreak.Clone();
        await Assert.That(ReferenceEquals(lineBreak, cloneAfterDisposal)).IsFalse();
        await Assert.That(ReferenceEquals(clone, cloneAfterDisposal)).IsFalse();
    }

    /// <summary>Supplies the reference default scale without invoking a formatter.</summary>
    private sealed class ProbeSource : TextSource
    {
        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Implements the abstract contract from a separate consumer assembly.</summary>
    private sealed class ProbeLine : TextLine
    {
        /// <summary>Initializes a new instance of the <see cref="ProbeLine"/> class with the platform's scale.</summary>
        internal ProbeLine()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ProbeLine"/> class with a consumer scale.</summary>
        /// <param name="pixelsPerDip">The scale supplied by the consumer.</param>
        internal ProbeLine(double pixelsPerDip)
            : base(pixelsPerDip)
        {
        }

        /// <inheritdoc/>
        public override bool HasOverflowed => false;

        /// <inheritdoc/>
        public override bool HasCollapsed => false;

        /// <inheritdoc/>
        public override int Length => 1;

        /// <inheritdoc/>
        public override int TrailingWhitespaceLength => 0;

        /// <inheritdoc/>
        public override int DependentLength => 0;

        /// <inheritdoc/>
        public override int NewlineLength => 0;

        /// <inheritdoc/>
        public override double Start => 0;

        /// <inheritdoc/>
        public override double Width => 0;

        /// <inheritdoc/>
        public override double WidthIncludingTrailingWhitespace => 0;

        /// <inheritdoc/>
        public override double Height => 0;

        /// <inheritdoc/>
        public override double TextHeight => 0;

        /// <inheritdoc/>
        public override double Extent => 0;

        /// <inheritdoc/>
        public override double Baseline => 0;

        /// <inheritdoc/>
        public override double TextBaseline => 0;

        /// <inheritdoc/>
        public override double MarkerBaseline => 0;

        /// <inheritdoc/>
        public override double MarkerHeight => 0;

        /// <inheritdoc/>
        public override double OverhangLeading => 0;

        /// <inheritdoc/>
        public override double OverhangTrailing => 0;

        /// <inheritdoc/>
        public override double OverhangAfter => 0;

        /// <summary>Gets whether the consumer disposal override ran.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public override void Dispose() => IsDisposed = true;

        /// <inheritdoc/>
        public override void Draw(DrawingContext drawingContext, Point origin, InvertAxes inversion) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override TextLine Collapse(params TextCollapsingProperties[] collapsingPropertiesList) => this;

        /// <inheritdoc/>
        public override IList<TextCollapsedRange> GetTextCollapsedRanges() => HasCollapsed ? [] : null!;

        /// <inheritdoc/>
        public override CharacterHit GetCharacterHitFromDistance(double distance) => default;

        /// <inheritdoc/>
        public override double GetDistanceFromCharacterHit(CharacterHit characterHit) => 0;

        /// <inheritdoc/>
        public override CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit) => characterHit;

        /// <inheritdoc/>
        public override CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit) => characterHit;

        /// <inheritdoc/>
        public override CharacterHit GetBackspaceCaretCharacterHit(CharacterHit characterHit) => characterHit;

        /// <inheritdoc/>
        public override IList<TextBounds> GetTextBounds(int firstTextSourceCharacterIndex, int textLength) =>
            textLength == 0 ? [] : throw new NotSupportedException();

        /// <inheritdoc/>
        public override IList<TextSpan<TextRun>> GetTextRunSpans() => [new TextSpan<TextRun>(Length, new TextEndOfParagraph(Length))];

        /// <inheritdoc/>
        public override IEnumerable<IndexedGlyphRun> GetIndexedGlyphRuns() => [];

        /// <inheritdoc/>
        public override TextLineBreak GetTextLineBreak() => null!;
    }
}
