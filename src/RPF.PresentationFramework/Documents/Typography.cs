// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Provides access to a rich set of OpenType typography properties.</summary>
/// <remarks>
/// Each property is an attached property that an element inherits. The instance properties read and write the values
/// of the element that the object was obtained from. An object created without an element keeps its own values.
/// </remarks>
public sealed class Typography
{
    /// <summary>Identifies the AnnotationAlternates attached property.</summary>
    public static readonly DependencyProperty AnnotationAlternatesProperty = DependencyProperty.RegisterAttached(
        nameof(AnnotationAlternates),
        typeof(int),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            0,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the Capitals attached property.</summary>
    public static readonly DependencyProperty CapitalsProperty = DependencyProperty.RegisterAttached(
        nameof(Capitals),
        typeof(FontCapitals),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            FontCapitals.Normal,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the CapitalSpacing attached property.</summary>
    public static readonly DependencyProperty CapitalSpacingProperty = DependencyProperty.RegisterAttached(
        nameof(CapitalSpacing),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the CaseSensitiveForms attached property.</summary>
    public static readonly DependencyProperty CaseSensitiveFormsProperty = DependencyProperty.RegisterAttached(
        nameof(CaseSensitiveForms),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the ContextualAlternates attached property.</summary>
    public static readonly DependencyProperty ContextualAlternatesProperty = DependencyProperty.RegisterAttached(
        nameof(ContextualAlternates),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            true,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the ContextualLigatures attached property.</summary>
    public static readonly DependencyProperty ContextualLigaturesProperty = DependencyProperty.RegisterAttached(
        nameof(ContextualLigatures),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            true,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the ContextualSwashes attached property.</summary>
    public static readonly DependencyProperty ContextualSwashesProperty = DependencyProperty.RegisterAttached(
        nameof(ContextualSwashes),
        typeof(int),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            0,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the DiscretionaryLigatures attached property.</summary>
    public static readonly DependencyProperty DiscretionaryLigaturesProperty = DependencyProperty.RegisterAttached(
        nameof(DiscretionaryLigatures),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the EastAsianExpertForms attached property.</summary>
    public static readonly DependencyProperty EastAsianExpertFormsProperty = DependencyProperty.RegisterAttached(
        nameof(EastAsianExpertForms),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the EastAsianLanguage attached property.</summary>
    public static readonly DependencyProperty EastAsianLanguageProperty = DependencyProperty.RegisterAttached(
        nameof(EastAsianLanguage),
        typeof(FontEastAsianLanguage),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            FontEastAsianLanguage.Normal,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the EastAsianWidths attached property.</summary>
    public static readonly DependencyProperty EastAsianWidthsProperty = DependencyProperty.RegisterAttached(
        nameof(EastAsianWidths),
        typeof(FontEastAsianWidths),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            FontEastAsianWidths.Normal,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the Fraction attached property.</summary>
    public static readonly DependencyProperty FractionProperty = DependencyProperty.RegisterAttached(
        nameof(Fraction),
        typeof(FontFraction),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            FontFraction.Normal,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the HistoricalForms attached property.</summary>
    public static readonly DependencyProperty HistoricalFormsProperty = DependencyProperty.RegisterAttached(
        nameof(HistoricalForms),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the HistoricalLigatures attached property.</summary>
    public static readonly DependencyProperty HistoricalLigaturesProperty = DependencyProperty.RegisterAttached(
        nameof(HistoricalLigatures),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the Kerning attached property.</summary>
    public static readonly DependencyProperty KerningProperty = DependencyProperty.RegisterAttached(
        nameof(Kerning),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            true,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the MathematicalGreek attached property.</summary>
    public static readonly DependencyProperty MathematicalGreekProperty = DependencyProperty.RegisterAttached(
        nameof(MathematicalGreek),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the NumeralAlignment attached property.</summary>
    public static readonly DependencyProperty NumeralAlignmentProperty = DependencyProperty.RegisterAttached(
        nameof(NumeralAlignment),
        typeof(FontNumeralAlignment),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            FontNumeralAlignment.Normal,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the NumeralStyle attached property.</summary>
    public static readonly DependencyProperty NumeralStyleProperty = DependencyProperty.RegisterAttached(
        nameof(NumeralStyle),
        typeof(FontNumeralStyle),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            FontNumeralStyle.Normal,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the SlashedZero attached property.</summary>
    public static readonly DependencyProperty SlashedZeroProperty = DependencyProperty.RegisterAttached(
        nameof(SlashedZero),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StandardLigatures attached property.</summary>
    public static readonly DependencyProperty StandardLigaturesProperty = DependencyProperty.RegisterAttached(
        nameof(StandardLigatures),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            true,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StandardSwashes attached property.</summary>
    public static readonly DependencyProperty StandardSwashesProperty = DependencyProperty.RegisterAttached(
        nameof(StandardSwashes),
        typeof(int),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            0,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticAlternates attached property.</summary>
    public static readonly DependencyProperty StylisticAlternatesProperty = DependencyProperty.RegisterAttached(
        nameof(StylisticAlternates),
        typeof(int),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            0,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet1 attached property.</summary>
    public static readonly DependencyProperty StylisticSet1Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet1),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet10 attached property.</summary>
    public static readonly DependencyProperty StylisticSet10Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet10),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet11 attached property.</summary>
    public static readonly DependencyProperty StylisticSet11Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet11),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet12 attached property.</summary>
    public static readonly DependencyProperty StylisticSet12Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet12),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet13 attached property.</summary>
    public static readonly DependencyProperty StylisticSet13Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet13),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet14 attached property.</summary>
    public static readonly DependencyProperty StylisticSet14Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet14),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet15 attached property.</summary>
    public static readonly DependencyProperty StylisticSet15Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet15),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet16 attached property.</summary>
    public static readonly DependencyProperty StylisticSet16Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet16),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet17 attached property.</summary>
    public static readonly DependencyProperty StylisticSet17Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet17),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet18 attached property.</summary>
    public static readonly DependencyProperty StylisticSet18Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet18),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet19 attached property.</summary>
    public static readonly DependencyProperty StylisticSet19Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet19),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet2 attached property.</summary>
    public static readonly DependencyProperty StylisticSet2Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet2),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet20 attached property.</summary>
    public static readonly DependencyProperty StylisticSet20Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet20),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet3 attached property.</summary>
    public static readonly DependencyProperty StylisticSet3Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet3),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet4 attached property.</summary>
    public static readonly DependencyProperty StylisticSet4Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet4),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet5 attached property.</summary>
    public static readonly DependencyProperty StylisticSet5Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet5),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet6 attached property.</summary>
    public static readonly DependencyProperty StylisticSet6Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet6),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet7 attached property.</summary>
    public static readonly DependencyProperty StylisticSet7Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet7),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet8 attached property.</summary>
    public static readonly DependencyProperty StylisticSet8Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet8),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the StylisticSet9 attached property.</summary>
    public static readonly DependencyProperty StylisticSet9Property = DependencyProperty.RegisterAttached(
        nameof(StylisticSet9),
        typeof(bool),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the Variants attached property.</summary>
    public static readonly DependencyProperty VariantsProperty = DependencyProperty.RegisterAttached(
        nameof(Variants),
        typeof(FontVariants),
        typeof(Typography),
        new FrameworkPropertyMetadata(
            FontVariants.Normal,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Stores the element that the values belong to, or a private store when there is none.</summary>
    private readonly DependencyObject _target;

    /// <summary>Initializes a new instance of the <see cref="Typography"/> class with its own values.</summary>
    internal Typography()
        : this(new DependencyObject())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Typography"/> class for an element.</summary>
    /// <param name="target">The element whose typography values this object reads and writes.</param>
    internal Typography(DependencyObject target) => _target = target;

    /// <summary>Gets or sets the AnnotationAlternates typography value of this typography object.</summary>
    public int AnnotationAlternates
    {
        get => GetAnnotationAlternates(_target);
        set => SetAnnotationAlternates(_target, value);
    }

    /// <summary>Gets or sets the Capitals typography value of this typography object.</summary>
    public FontCapitals Capitals
    {
        get => GetCapitals(_target);
        set => SetCapitals(_target, value);
    }

    /// <summary>Gets or sets the CapitalSpacing typography value of this typography object.</summary>
    public bool CapitalSpacing
    {
        get => GetCapitalSpacing(_target);
        set => SetCapitalSpacing(_target, value);
    }

    /// <summary>Gets or sets the CaseSensitiveForms typography value of this typography object.</summary>
    public bool CaseSensitiveForms
    {
        get => GetCaseSensitiveForms(_target);
        set => SetCaseSensitiveForms(_target, value);
    }

    /// <summary>Gets or sets the ContextualAlternates typography value of this typography object.</summary>
    public bool ContextualAlternates
    {
        get => GetContextualAlternates(_target);
        set => SetContextualAlternates(_target, value);
    }

    /// <summary>Gets or sets the ContextualLigatures typography value of this typography object.</summary>
    public bool ContextualLigatures
    {
        get => GetContextualLigatures(_target);
        set => SetContextualLigatures(_target, value);
    }

    /// <summary>Gets or sets the ContextualSwashes typography value of this typography object.</summary>
    public int ContextualSwashes
    {
        get => GetContextualSwashes(_target);
        set => SetContextualSwashes(_target, value);
    }

    /// <summary>Gets or sets the DiscretionaryLigatures typography value of this typography object.</summary>
    public bool DiscretionaryLigatures
    {
        get => GetDiscretionaryLigatures(_target);
        set => SetDiscretionaryLigatures(_target, value);
    }

    /// <summary>Gets or sets the EastAsianExpertForms typography value of this typography object.</summary>
    public bool EastAsianExpertForms
    {
        get => GetEastAsianExpertForms(_target);
        set => SetEastAsianExpertForms(_target, value);
    }

    /// <summary>Gets or sets the EastAsianLanguage typography value of this typography object.</summary>
    public FontEastAsianLanguage EastAsianLanguage
    {
        get => GetEastAsianLanguage(_target);
        set => SetEastAsianLanguage(_target, value);
    }

    /// <summary>Gets or sets the EastAsianWidths typography value of this typography object.</summary>
    public FontEastAsianWidths EastAsianWidths
    {
        get => GetEastAsianWidths(_target);
        set => SetEastAsianWidths(_target, value);
    }

    /// <summary>Gets or sets the Fraction typography value of this typography object.</summary>
    public FontFraction Fraction
    {
        get => GetFraction(_target);
        set => SetFraction(_target, value);
    }

    /// <summary>Gets or sets the HistoricalForms typography value of this typography object.</summary>
    public bool HistoricalForms
    {
        get => GetHistoricalForms(_target);
        set => SetHistoricalForms(_target, value);
    }

    /// <summary>Gets or sets the HistoricalLigatures typography value of this typography object.</summary>
    public bool HistoricalLigatures
    {
        get => GetHistoricalLigatures(_target);
        set => SetHistoricalLigatures(_target, value);
    }

    /// <summary>Gets or sets the Kerning typography value of this typography object.</summary>
    public bool Kerning
    {
        get => GetKerning(_target);
        set => SetKerning(_target, value);
    }

    /// <summary>Gets or sets the MathematicalGreek typography value of this typography object.</summary>
    public bool MathematicalGreek
    {
        get => GetMathematicalGreek(_target);
        set => SetMathematicalGreek(_target, value);
    }

    /// <summary>Gets or sets the NumeralAlignment typography value of this typography object.</summary>
    public FontNumeralAlignment NumeralAlignment
    {
        get => GetNumeralAlignment(_target);
        set => SetNumeralAlignment(_target, value);
    }

    /// <summary>Gets or sets the NumeralStyle typography value of this typography object.</summary>
    public FontNumeralStyle NumeralStyle
    {
        get => GetNumeralStyle(_target);
        set => SetNumeralStyle(_target, value);
    }

    /// <summary>Gets or sets the SlashedZero typography value of this typography object.</summary>
    public bool SlashedZero
    {
        get => GetSlashedZero(_target);
        set => SetSlashedZero(_target, value);
    }

    /// <summary>Gets or sets the StandardLigatures typography value of this typography object.</summary>
    public bool StandardLigatures
    {
        get => GetStandardLigatures(_target);
        set => SetStandardLigatures(_target, value);
    }

    /// <summary>Gets or sets the StandardSwashes typography value of this typography object.</summary>
    public int StandardSwashes
    {
        get => GetStandardSwashes(_target);
        set => SetStandardSwashes(_target, value);
    }

    /// <summary>Gets or sets the StylisticAlternates typography value of this typography object.</summary>
    public int StylisticAlternates
    {
        get => GetStylisticAlternates(_target);
        set => SetStylisticAlternates(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet1 typography value of this typography object.</summary>
    public bool StylisticSet1
    {
        get => GetStylisticSet1(_target);
        set => SetStylisticSet1(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet10 typography value of this typography object.</summary>
    public bool StylisticSet10
    {
        get => GetStylisticSet10(_target);
        set => SetStylisticSet10(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet11 typography value of this typography object.</summary>
    public bool StylisticSet11
    {
        get => GetStylisticSet11(_target);
        set => SetStylisticSet11(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet12 typography value of this typography object.</summary>
    public bool StylisticSet12
    {
        get => GetStylisticSet12(_target);
        set => SetStylisticSet12(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet13 typography value of this typography object.</summary>
    public bool StylisticSet13
    {
        get => GetStylisticSet13(_target);
        set => SetStylisticSet13(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet14 typography value of this typography object.</summary>
    public bool StylisticSet14
    {
        get => GetStylisticSet14(_target);
        set => SetStylisticSet14(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet15 typography value of this typography object.</summary>
    public bool StylisticSet15
    {
        get => GetStylisticSet15(_target);
        set => SetStylisticSet15(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet16 typography value of this typography object.</summary>
    public bool StylisticSet16
    {
        get => GetStylisticSet16(_target);
        set => SetStylisticSet16(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet17 typography value of this typography object.</summary>
    public bool StylisticSet17
    {
        get => GetStylisticSet17(_target);
        set => SetStylisticSet17(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet18 typography value of this typography object.</summary>
    public bool StylisticSet18
    {
        get => GetStylisticSet18(_target);
        set => SetStylisticSet18(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet19 typography value of this typography object.</summary>
    public bool StylisticSet19
    {
        get => GetStylisticSet19(_target);
        set => SetStylisticSet19(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet2 typography value of this typography object.</summary>
    public bool StylisticSet2
    {
        get => GetStylisticSet2(_target);
        set => SetStylisticSet2(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet20 typography value of this typography object.</summary>
    public bool StylisticSet20
    {
        get => GetStylisticSet20(_target);
        set => SetStylisticSet20(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet3 typography value of this typography object.</summary>
    public bool StylisticSet3
    {
        get => GetStylisticSet3(_target);
        set => SetStylisticSet3(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet4 typography value of this typography object.</summary>
    public bool StylisticSet4
    {
        get => GetStylisticSet4(_target);
        set => SetStylisticSet4(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet5 typography value of this typography object.</summary>
    public bool StylisticSet5
    {
        get => GetStylisticSet5(_target);
        set => SetStylisticSet5(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet6 typography value of this typography object.</summary>
    public bool StylisticSet6
    {
        get => GetStylisticSet6(_target);
        set => SetStylisticSet6(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet7 typography value of this typography object.</summary>
    public bool StylisticSet7
    {
        get => GetStylisticSet7(_target);
        set => SetStylisticSet7(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet8 typography value of this typography object.</summary>
    public bool StylisticSet8
    {
        get => GetStylisticSet8(_target);
        set => SetStylisticSet8(_target, value);
    }

    /// <summary>Gets or sets the StylisticSet9 typography value of this typography object.</summary>
    public bool StylisticSet9
    {
        get => GetStylisticSet9(_target);
        set => SetStylisticSet9(_target, value);
    }

    /// <summary>Gets or sets the Variants typography value of this typography object.</summary>
    public FontVariants Variants
    {
        get => GetVariants(_target);
        set => SetVariants(_target, value);
    }

    /// <summary>Gets the AnnotationAlternates typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The AnnotationAlternates value.</returns>
    public static int GetAnnotationAlternates(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(AnnotationAlternatesProperty);
    }

    /// <summary>Sets the AnnotationAlternates typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetAnnotationAlternates(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(AnnotationAlternatesProperty, value);
    }

    /// <summary>Gets the Capitals typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The Capitals value.</returns>
    public static FontCapitals GetCapitals(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontCapitals)element.GetValue(CapitalsProperty);
    }

    /// <summary>Sets the Capitals typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetCapitals(DependencyObject element, FontCapitals value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CapitalsProperty, value);
    }

    /// <summary>Gets the CapitalSpacing typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The CapitalSpacing value.</returns>
    public static bool GetCapitalSpacing(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(CapitalSpacingProperty);
    }

    /// <summary>Sets the CapitalSpacing typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetCapitalSpacing(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CapitalSpacingProperty, value);
    }

    /// <summary>Gets the CaseSensitiveForms typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The CaseSensitiveForms value.</returns>
    public static bool GetCaseSensitiveForms(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(CaseSensitiveFormsProperty);
    }

    /// <summary>Sets the CaseSensitiveForms typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetCaseSensitiveForms(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CaseSensitiveFormsProperty, value);
    }

    /// <summary>Gets the ContextualAlternates typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ContextualAlternates value.</returns>
    public static bool GetContextualAlternates(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(ContextualAlternatesProperty);
    }

    /// <summary>Sets the ContextualAlternates typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetContextualAlternates(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ContextualAlternatesProperty, value);
    }

    /// <summary>Gets the ContextualLigatures typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ContextualLigatures value.</returns>
    public static bool GetContextualLigatures(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(ContextualLigaturesProperty);
    }

    /// <summary>Sets the ContextualLigatures typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetContextualLigatures(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ContextualLigaturesProperty, value);
    }

    /// <summary>Gets the ContextualSwashes typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ContextualSwashes value.</returns>
    public static int GetContextualSwashes(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(ContextualSwashesProperty);
    }

    /// <summary>Sets the ContextualSwashes typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetContextualSwashes(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ContextualSwashesProperty, value);
    }

    /// <summary>Gets the DiscretionaryLigatures typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The DiscretionaryLigatures value.</returns>
    public static bool GetDiscretionaryLigatures(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(DiscretionaryLigaturesProperty);
    }

    /// <summary>Sets the DiscretionaryLigatures typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetDiscretionaryLigatures(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(DiscretionaryLigaturesProperty, value);
    }

    /// <summary>Gets the EastAsianExpertForms typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The EastAsianExpertForms value.</returns>
    public static bool GetEastAsianExpertForms(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(EastAsianExpertFormsProperty);
    }

    /// <summary>Sets the EastAsianExpertForms typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetEastAsianExpertForms(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(EastAsianExpertFormsProperty, value);
    }

    /// <summary>Gets the EastAsianLanguage typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The EastAsianLanguage value.</returns>
    public static FontEastAsianLanguage GetEastAsianLanguage(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontEastAsianLanguage)element.GetValue(EastAsianLanguageProperty);
    }

    /// <summary>Sets the EastAsianLanguage typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetEastAsianLanguage(DependencyObject element, FontEastAsianLanguage value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(EastAsianLanguageProperty, value);
    }

    /// <summary>Gets the EastAsianWidths typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The EastAsianWidths value.</returns>
    public static FontEastAsianWidths GetEastAsianWidths(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontEastAsianWidths)element.GetValue(EastAsianWidthsProperty);
    }

    /// <summary>Sets the EastAsianWidths typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetEastAsianWidths(DependencyObject element, FontEastAsianWidths value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(EastAsianWidthsProperty, value);
    }

    /// <summary>Gets the Fraction typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The Fraction value.</returns>
    public static FontFraction GetFraction(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontFraction)element.GetValue(FractionProperty);
    }

    /// <summary>Sets the Fraction typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetFraction(DependencyObject element, FontFraction value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FractionProperty, value);
    }

    /// <summary>Gets the HistoricalForms typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The HistoricalForms value.</returns>
    public static bool GetHistoricalForms(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(HistoricalFormsProperty);
    }

    /// <summary>Sets the HistoricalForms typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetHistoricalForms(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HistoricalFormsProperty, value);
    }

    /// <summary>Gets the HistoricalLigatures typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The HistoricalLigatures value.</returns>
    public static bool GetHistoricalLigatures(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(HistoricalLigaturesProperty);
    }

    /// <summary>Sets the HistoricalLigatures typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetHistoricalLigatures(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HistoricalLigaturesProperty, value);
    }

    /// <summary>Gets the Kerning typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The Kerning value.</returns>
    public static bool GetKerning(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(KerningProperty);
    }

    /// <summary>Sets the Kerning typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetKerning(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(KerningProperty, value);
    }

    /// <summary>Gets the MathematicalGreek typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The MathematicalGreek value.</returns>
    public static bool GetMathematicalGreek(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(MathematicalGreekProperty);
    }

    /// <summary>Sets the MathematicalGreek typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetMathematicalGreek(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(MathematicalGreekProperty, value);
    }

    /// <summary>Gets the NumeralAlignment typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The NumeralAlignment value.</returns>
    public static FontNumeralAlignment GetNumeralAlignment(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontNumeralAlignment)element.GetValue(NumeralAlignmentProperty);
    }

    /// <summary>Sets the NumeralAlignment typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetNumeralAlignment(DependencyObject element, FontNumeralAlignment value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(NumeralAlignmentProperty, value);
    }

    /// <summary>Gets the NumeralStyle typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The NumeralStyle value.</returns>
    public static FontNumeralStyle GetNumeralStyle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontNumeralStyle)element.GetValue(NumeralStyleProperty);
    }

    /// <summary>Sets the NumeralStyle typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetNumeralStyle(DependencyObject element, FontNumeralStyle value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(NumeralStyleProperty, value);
    }

    /// <summary>Gets the SlashedZero typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The SlashedZero value.</returns>
    public static bool GetSlashedZero(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(SlashedZeroProperty);
    }

    /// <summary>Sets the SlashedZero typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetSlashedZero(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(SlashedZeroProperty, value);
    }

    /// <summary>Gets the StandardLigatures typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StandardLigatures value.</returns>
    public static bool GetStandardLigatures(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StandardLigaturesProperty);
    }

    /// <summary>Sets the StandardLigatures typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStandardLigatures(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StandardLigaturesProperty, value);
    }

    /// <summary>Gets the StandardSwashes typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StandardSwashes value.</returns>
    public static int GetStandardSwashes(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(StandardSwashesProperty);
    }

    /// <summary>Sets the StandardSwashes typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStandardSwashes(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StandardSwashesProperty, value);
    }

    /// <summary>Gets the StylisticAlternates typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticAlternates value.</returns>
    public static int GetStylisticAlternates(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(StylisticAlternatesProperty);
    }

    /// <summary>Sets the StylisticAlternates typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticAlternates(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticAlternatesProperty, value);
    }

    /// <summary>Gets the StylisticSet1 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet1 value.</returns>
    public static bool GetStylisticSet1(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet1Property);
    }

    /// <summary>Sets the StylisticSet1 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet1(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet1Property, value);
    }

    /// <summary>Gets the StylisticSet10 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet10 value.</returns>
    public static bool GetStylisticSet10(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet10Property);
    }

    /// <summary>Sets the StylisticSet10 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet10(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet10Property, value);
    }

    /// <summary>Gets the StylisticSet11 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet11 value.</returns>
    public static bool GetStylisticSet11(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet11Property);
    }

    /// <summary>Sets the StylisticSet11 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet11(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet11Property, value);
    }

    /// <summary>Gets the StylisticSet12 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet12 value.</returns>
    public static bool GetStylisticSet12(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet12Property);
    }

    /// <summary>Sets the StylisticSet12 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet12(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet12Property, value);
    }

    /// <summary>Gets the StylisticSet13 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet13 value.</returns>
    public static bool GetStylisticSet13(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet13Property);
    }

    /// <summary>Sets the StylisticSet13 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet13(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet13Property, value);
    }

    /// <summary>Gets the StylisticSet14 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet14 value.</returns>
    public static bool GetStylisticSet14(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet14Property);
    }

    /// <summary>Sets the StylisticSet14 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet14(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet14Property, value);
    }

    /// <summary>Gets the StylisticSet15 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet15 value.</returns>
    public static bool GetStylisticSet15(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet15Property);
    }

    /// <summary>Sets the StylisticSet15 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet15(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet15Property, value);
    }

    /// <summary>Gets the StylisticSet16 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet16 value.</returns>
    public static bool GetStylisticSet16(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet16Property);
    }

    /// <summary>Sets the StylisticSet16 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet16(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet16Property, value);
    }

    /// <summary>Gets the StylisticSet17 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet17 value.</returns>
    public static bool GetStylisticSet17(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet17Property);
    }

    /// <summary>Sets the StylisticSet17 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet17(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet17Property, value);
    }

    /// <summary>Gets the StylisticSet18 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet18 value.</returns>
    public static bool GetStylisticSet18(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet18Property);
    }

    /// <summary>Sets the StylisticSet18 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet18(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet18Property, value);
    }

    /// <summary>Gets the StylisticSet19 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet19 value.</returns>
    public static bool GetStylisticSet19(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet19Property);
    }

    /// <summary>Sets the StylisticSet19 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet19(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet19Property, value);
    }

    /// <summary>Gets the StylisticSet2 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet2 value.</returns>
    public static bool GetStylisticSet2(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet2Property);
    }

    /// <summary>Sets the StylisticSet2 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet2(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet2Property, value);
    }

    /// <summary>Gets the StylisticSet20 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet20 value.</returns>
    public static bool GetStylisticSet20(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet20Property);
    }

    /// <summary>Sets the StylisticSet20 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet20(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet20Property, value);
    }

    /// <summary>Gets the StylisticSet3 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet3 value.</returns>
    public static bool GetStylisticSet3(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet3Property);
    }

    /// <summary>Sets the StylisticSet3 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet3(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet3Property, value);
    }

    /// <summary>Gets the StylisticSet4 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet4 value.</returns>
    public static bool GetStylisticSet4(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet4Property);
    }

    /// <summary>Sets the StylisticSet4 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet4(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet4Property, value);
    }

    /// <summary>Gets the StylisticSet5 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet5 value.</returns>
    public static bool GetStylisticSet5(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet5Property);
    }

    /// <summary>Sets the StylisticSet5 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet5(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet5Property, value);
    }

    /// <summary>Gets the StylisticSet6 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet6 value.</returns>
    public static bool GetStylisticSet6(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet6Property);
    }

    /// <summary>Sets the StylisticSet6 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet6(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet6Property, value);
    }

    /// <summary>Gets the StylisticSet7 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet7 value.</returns>
    public static bool GetStylisticSet7(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet7Property);
    }

    /// <summary>Sets the StylisticSet7 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet7(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet7Property, value);
    }

    /// <summary>Gets the StylisticSet8 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet8 value.</returns>
    public static bool GetStylisticSet8(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet8Property);
    }

    /// <summary>Sets the StylisticSet8 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet8(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet8Property, value);
    }

    /// <summary>Gets the StylisticSet9 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The StylisticSet9 value.</returns>
    public static bool GetStylisticSet9(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(StylisticSet9Property);
    }

    /// <summary>Sets the StylisticSet9 typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetStylisticSet9(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(StylisticSet9Property, value);
    }

    /// <summary>Gets the Variants typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The Variants value.</returns>
    public static FontVariants GetVariants(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontVariants)element.GetValue(VariantsProperty);
    }

    /// <summary>Sets the Variants typography value of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetVariants(DependencyObject element, FontVariants value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(VariantsProperty, value);
    }
}

#nullable restore annotations
