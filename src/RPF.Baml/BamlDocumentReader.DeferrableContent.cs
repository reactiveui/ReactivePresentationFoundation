// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xaml;
using System.Xaml.Schema;
using XamlWriter = System.Xaml.XamlWriter;

namespace RPF.Baml;

/// <summary>Connects supported compiled fragments to retained XAML writer factories.</summary>
/// <remarks>
/// This finite cohort handles resource objects with scalar and explicit complex properties.
/// Other complex keys, implicit content, static resource records and ambient ancestry remain on the existing
/// compiler path. Node buffering retains input-independent bytes while the dictionary retains
/// the original bounded stream until its counted shared inflations complete.
/// Line coordinates are shared across lazy fragment reads. Coordinates from unsupported
/// complex-key and static-resource bodies are not yet tracked.
/// </remarks>
internal sealed partial class BamlDocumentReader
{
    /// <summary>The native flag selecting retrieval of the existing property object.</summary>
    private const byte RetrievedObjectFlag = 2;

    /// <summary>The complete set of native element flags.</summary>
    private const byte ValidElementFlags = 3;

    /// <summary>The native sentinel for an absent delayed connection.</summary>
    private const int NoDelayedConnectionId = -1;

    /// <summary>The WPF known-string identifier for the x:Uid directive.</summary>
    private const short UidDirectiveId = -2;

    /// <summary>The WPF XmlLanguageConverter protocol identifier.</summary>
    private const short XmlLanguageConverterId = -757;

    /// <summary>The WPF VectorConverter protocol identifier.</summary>
    private const short VectorConverterId = -723;

    /// <summary>The WPF VectorCollectionConverter protocol identifier.</summary>
    private const short VectorCollectionConverterId = -722;

    /// <summary>The WPF Vector3DConverter protocol identifier.</summary>
    private const short Vector3DConverterId = -715;

    /// <summary>The WPF Vector3DCollectionConverter protocol identifier.</summary>
    private const short Vector3DCollectionConverterId = -714;

    /// <summary>The WPF UriTypeConverter protocol identifier.</summary>
    private const short UriTypeConverterId = -705;

    /// <summary>The WPF UShortIListConverter protocol identifier.</summary>
    private const short UShortIListConverterId = -701;

    /// <summary>The WPF UInt64Converter protocol identifier.</summary>
    private const short UInt64ConverterId = -700;

    /// <summary>The WPF UInt32Converter protocol identifier.</summary>
    private const short UInt32ConverterId = -698;

    /// <summary>The WPF UInt16Converter protocol identifier.</summary>
    private const short UInt16ConverterId = -696;

    /// <summary>The WPF TypeTypeConverter protocol identifier.</summary>
    private const short TypeTypeConverterId = -692;

    /// <summary>The WPF TransformConverter protocol identifier.</summary>
    private const short TransformConverterId = -681;

    /// <summary>The WPF TimeSpanConverter protocol identifier.</summary>
    private const short TimeSpanConverterId = -664;

    /// <summary>The WPF ThicknessConverter protocol identifier.</summary>
    private const short ThicknessConverterId = -655;

    /// <summary>The WPF TextDecorationCollectionConverter protocol identifier.</summary>
    private const short TextDecorationCollectionConverterId = -645;

    /// <summary>The WPF TemplateKeyConverter protocol identifier.</summary>
    private const short TemplateKeyConverterId = -637;

    /// <summary>The WPF TemplateBindingExtensionConverter protocol identifier.</summary>
    private const short TemplateBindingExtensionConverterId = -635;

    /// <summary>The WPF TemplateBindingExpressionConverter protocol identifier.</summary>
    private const short TemplateBindingExpressionConverterId = -633;

    /// <summary>The WPF StrokeCollectionConverter protocol identifier.</summary>
    private const short StrokeCollectionConverterId = -619;

    /// <summary>The WPF SizeConverter protocol identifier.</summary>
    private const short SizeConverterId = -572;

    /// <summary>The WPF Size3DConverter protocol identifier.</summary>
    private const short Size3DConverterId = -568;

    /// <summary>The WPF SingleConverter protocol identifier.</summary>
    private const short SingleConverterId = -563;

    /// <summary>The WPF SByteConverter protocol identifier.</summary>
    private const short SByteConverterId = -545;

    /// <summary>The WPF RoutedEventConverter protocol identifier.</summary>
    private const short RoutedEventConverterId = -538;

    /// <summary>The WPF RepeatBehaviorConverter protocol identifier.</summary>
    private const short RepeatBehaviorConverterId = -521;

    /// <summary>The WPF RectConverter protocol identifier.</summary>
    private const short RectConverterId = -511;

    /// <summary>The WPF Rect3DConverter protocol identifier.</summary>
    private const short Rect3DConverterId = -507;

    /// <summary>The WPF QuaternionConverter protocol identifier.</summary>
    private const short QuaternionConverterId = -498;

    /// <summary>The WPF PropertyPathConverter protocol identifier.</summary>
    private const short PropertyPathConverterId = -492;

    /// <summary>The WPF PointIListConverter protocol identifier.</summary>
    private const short PointIListConverterId = -475;

    /// <summary>The WPF PointConverter protocol identifier.</summary>
    private const short PointConverterId = -474;

    /// <summary>The WPF PointCollectionConverter protocol identifier.</summary>
    private const short PointCollectionConverterId = -473;

    /// <summary>The WPF Point4DConverter protocol identifier.</summary>
    private const short Point4DConverterId = -467;

    /// <summary>The WPF Point3DConverter protocol identifier.</summary>
    private const short Point3DConverterId = -463;

    /// <summary>The WPF Point3DCollectionConverter protocol identifier.</summary>
    private const short Point3DCollectionConverterId = -462;

    /// <summary>The WPF PixelFormatConverter protocol identifier.</summary>
    private const short PixelFormatConverterId = -453;

    /// <summary>The WPF PathFigureCollectionConverter protocol identifier.</summary>
    private const short PathFigureCollectionConverterId = -445;

    /// <summary>The WPF NullableBoolConverter protocol identifier.</summary>
    private const short NullableBoolConverterId = -423;

    /// <summary>The WPF MouseGestureConverter protocol identifier.</summary>
    private const short MouseGestureConverterId = -415;

    /// <summary>The WPF MouseActionConverter protocol identifier.</summary>
    private const short MouseActionConverterId = -411;

    /// <summary>The WPF ModifierKeysConverter protocol identifier.</summary>
    private const short ModifierKeysConverterId = -410;

    /// <summary>The WPF MatrixConverter protocol identifier.</summary>
    private const short MatrixConverterId = -392;

    /// <summary>The WPF Matrix3DConverter protocol identifier.</summary>
    private const short Matrix3DConverterId = -387;

    /// <summary>The WPF LengthConverter protocol identifier.</summary>
    private const short LengthConverterId = -348;

    /// <summary>The WPF KeyTimeConverter protocol identifier.</summary>
    private const short KeyTimeConverterId = -344;

    /// <summary>The WPF KeySplineConverter protocol identifier.</summary>
    private const short KeySplineConverterId = -342;

    /// <summary>The WPF KeyGestureConverter protocol identifier.</summary>
    private const short KeyGestureConverterId = -340;

    /// <summary>The WPF KeyConverter protocol identifier.</summary>
    private const short KeyConverterId = -338;

    /// <summary>The WPF Int64Converter protocol identifier.</summary>
    private const short Int64ConverterId = -324;

    /// <summary>The WPF Int32RectConverter protocol identifier.</summary>
    private const short Int32RectConverterId = -319;

    /// <summary>The WPF Int32Converter protocol identifier.</summary>
    private const short Int32ConverterId = -315;

    /// <summary>The WPF Int32CollectionConverter protocol identifier.</summary>
    private const short Int32CollectionConverterId = -314;

    /// <summary>The WPF Int16Converter protocol identifier.</summary>
    private const short Int16ConverterId = -306;

    /// <summary>The WPF InputScopeNameConverter protocol identifier.</summary>
    private const short InputScopeNameConverterId = -301;

    /// <summary>The WPF InputScopeConverter protocol identifier.</summary>
    private const short InputScopeConverterId = -299;

    /// <summary>The WPF ImageSourceConverter protocol identifier.</summary>
    private const short ImageSourceConverterId = -286;

    /// <summary>The WPF GuidConverter protocol identifier.</summary>
    private const short GuidConverterId = -267;

    /// <summary>The WPF GridLengthConverter protocol identifier.</summary>
    private const short GridLengthConverterId = -256;

    /// <summary>The WPF GeometryConverter protocol identifier.</summary>
    private const short GeometryConverterId = -240;

    /// <summary>The WPF FontWeightConverter protocol identifier.</summary>
    private const short FontWeightConverterId = -222;

    /// <summary>The WPF FontStyleConverter protocol identifier.</summary>
    private const short FontStyleConverterId = -220;

    /// <summary>The WPF FontStretchConverter protocol identifier.</summary>
    private const short FontStretchConverterId = -218;

    /// <summary>The WPF FontSizeConverter protocol identifier.</summary>
    private const short FontSizeConverterId = -216;

    /// <summary>The WPF FontFamilyConverter protocol identifier.</summary>
    private const short FontFamilyConverterId = -215;

    /// <summary>The WPF FigureLengthConverter protocol identifier.</summary>
    private const short FigureLengthConverterId = -204;

    /// <summary>The WPF ExpressionConverter protocol identifier.</summary>
    private const short ExpressionConverterId = -201;

    /// <summary>The WPF EnumConverter protocol identifier.</summary>
    private const short EnumConverterId = -195;

    /// <summary>The WPF DynamicResourceExtensionConverter protocol identifier.</summary>
    private const short DynamicResourceExtensionConverterId = -190;

    /// <summary>The WPF DurationConverter protocol identifier.</summary>
    private const short DurationConverterId = -188;

    /// <summary>The WPF DoubleIListConverter protocol identifier.</summary>
    private const short DoubleIListConverterId = -176;

    /// <summary>The WPF DoubleConverter protocol identifier.</summary>
    private const short DoubleConverterId = -175;

    /// <summary>The WPF DoubleCollectionConverter protocol identifier.</summary>
    private const short DoubleCollectionConverterId = -174;

    /// <summary>The WPF DialogResultConverter protocol identifier.</summary>
    private const short DialogResultConverterId = -138;

    /// <summary>The WPF DependencyPropertyConverter protocol identifier.</summary>
    private const short DependencyPropertyConverterId = -137;

    /// <summary>The WPF DecimalConverter protocol identifier.</summary>
    private const short DecimalConverterId = -130;

    /// <summary>The WPF DateTimeConverter2 protocol identifier.</summary>
    private const short DateTimeConverter2Id = -125;

    /// <summary>The WPF DateTimeConverter protocol identifier.</summary>
    private const short DateTimeConverterId = -124;

    /// <summary>The WPF CursorConverter protocol identifier.</summary>
    private const short CursorConverterId = -117;

    /// <summary>The WPF CultureInfoIetfLanguageTagConverter protocol identifier.</summary>
    private const short CultureInfoIetfLanguageTagConverterId = -115;

    /// <summary>The WPF CultureInfoConverter protocol identifier.</summary>
    private const short CultureInfoConverterId = -114;

    /// <summary>The WPF CornerRadiusConverter protocol identifier.</summary>
    private const short CornerRadiusConverterId = -111;

    /// <summary>The WPF ComponentResourceKeyConverter protocol identifier.</summary>
    private const short ComponentResourceKeyConverterId = -96;

    /// <summary>The WPF CommandConverter protocol identifier.</summary>
    private const short CommandConverterId = -94;

    /// <summary>The WPF ColorConverter protocol identifier.</summary>
    private const short ColorConverterId = -87;

    /// <summary>The WPF CharIListConverter protocol identifier.</summary>
    private const short CharIListConverterId = -71;

    /// <summary>The WPF CharConverter protocol identifier.</summary>
    private const short CharConverterId = -70;

    /// <summary>The WPF ByteConverter protocol identifier.</summary>
    private const short ByteConverterId = -61;

    /// <summary>The WPF BrushConverter protocol identifier.</summary>
    private const short BrushConverterId = -53;

    /// <summary>The WPF BooleanConverter protocol identifier.</summary>
    private const short BooleanConverterId = -46;

    /// <summary>The WPF BoolIListConverter protocol identifier.</summary>
    private const short BoolIListConverterId = -42;

    /// <summary>Gets or sets the actual writer factory supplied by an enclosing compiled reader.</summary>
    internal IXamlObjectWriterFactory? DeferredObjectWriterFactory { private get; set; }

    /// <summary>Gets the sorted WPF converter IDs whose node replay is outside the raw-string cohort.</summary>
    /// <remarks>
    /// The pinned WPF CreateKnownTypeConverter switch supplies these protocol IDs except StringConverter (-615),
    /// which WPF emits as a raw string. EnumConverter (-195) also needs separate handling.
    /// The static data does not load or construct converter types.
    /// </remarks>
    private static ReadOnlySpan<short> WrappedCompiledConverterIds =>
    [
        XmlLanguageConverterId, VectorConverterId, VectorCollectionConverterId,
        Vector3DConverterId, Vector3DCollectionConverterId, UriTypeConverterId,
        UShortIListConverterId, UInt64ConverterId, UInt32ConverterId,
        UInt16ConverterId, TypeTypeConverterId, TransformConverterId,
        TimeSpanConverterId, ThicknessConverterId, TextDecorationCollectionConverterId,
        TemplateKeyConverterId, TemplateBindingExtensionConverterId, TemplateBindingExpressionConverterId,
        StrokeCollectionConverterId, SizeConverterId, Size3DConverterId,
        SingleConverterId, SByteConverterId, RoutedEventConverterId,
        RepeatBehaviorConverterId, RectConverterId, Rect3DConverterId,
        QuaternionConverterId, PropertyPathConverterId, PointIListConverterId,
        PointConverterId, PointCollectionConverterId, Point4DConverterId,
        Point3DConverterId, Point3DCollectionConverterId, PixelFormatConverterId,
        PathFigureCollectionConverterId, NullableBoolConverterId, MouseGestureConverterId,
        MouseActionConverterId, ModifierKeysConverterId, MatrixConverterId,
        Matrix3DConverterId, LengthConverterId, KeyTimeConverterId,
        KeySplineConverterId, KeyGestureConverterId, KeyConverterId,
        Int64ConverterId, Int32RectConverterId, Int32ConverterId,
        Int32CollectionConverterId, Int16ConverterId, InputScopeNameConverterId,
        InputScopeConverterId, ImageSourceConverterId, GuidConverterId,
        GridLengthConverterId, GeometryConverterId, FontWeightConverterId,
        FontStyleConverterId, FontStretchConverterId, FontSizeConverterId,
        FontFamilyConverterId, FigureLengthConverterId, ExpressionConverterId,
        EnumConverterId, DynamicResourceExtensionConverterId, DurationConverterId,
        DoubleIListConverterId, DoubleConverterId, DoubleCollectionConverterId,
        DialogResultConverterId, DependencyPropertyConverterId, DecimalConverterId,
        DateTimeConverter2Id, DateTimeConverterId, CursorConverterId,
        CultureInfoIetfLanguageTagConverterId, CultureInfoConverterId, CornerRadiusConverterId,
        ComponentResourceKeyConverterId, CommandConverterId, ColorConverterId,
        CharIListConverterId, CharConverterId, ByteConverterId,
        BrushConverterId, BooleanConverterId, BoolIListConverterId,
    ];

    /// <summary>Preserves the component identity for the built-in compiled writer factory.</summary>
    /// <param name="writer">The independently constructed resource writer.</param>
    /// <param name="root">The original component root.</param>
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SetRootObjectContext")]
    private static extern void SetCompiledRoot(XamlObjectWriter writer, object root);

    /// <summary>Connects to the internal framework bridge using statically rooted framework types.</summary>
    /// <param name="target">The framework type declaring the static bridge method.</param>
    /// <param name="localAssembly">The component assembly.</param>
    /// <param name="readerFactory">The actual bounded section decoder.</param>
    /// <returns>The internal BAML schema represented by its public base type.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "CreateCompiledSchema")]
    private static extern XamlSchemaContext CreateCompiledSchema(
        ResourceDictionary target,
        Assembly localAssembly,
        Func<Stream, IReadOnlyList<(object Key, bool Shared, Func<System.Xaml.XamlReader?> Reader)>> readerFactory);

    /// <summary>Wraps an inert compiled key for ordered evaluation by the dictionary.</summary>
    /// <param name="target">The framework type declaring the static bridge method.</param>
    /// <param name="nodes">The completed key nodes.</param>
    /// <returns>The opaque key marker.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "CreateCompiledKey")]
    private static extern object CreateCompiledKey(ResourceDictionary target, XamlNodeList nodes);

    /// <summary>Writes a scalar property after validating its serialized owner and schema member.</summary>
    /// <param name="writer">The node buffer writer.</param>
    /// <param name="member">The exact schema member.</param>
    /// <param name="value">The decoded scalar value.</param>
    private static void WriteCompiledMember(XamlWriter writer, XamlMember member, object value)
    {
        writer.WriteStartMember(member);
        writer.WriteValue(value);
        writer.WriteEndMember();
    }

    /// <summary>Checks whether the converter record supports bounded raw-string replay.</summary>
    /// <param name="converterId">The serialized converter identifier.</param>
    /// <returns>Whether the original string can be replayed.</returns>
    private static bool IsRawCompiledConverter(short converterId) => WrappedCompiledConverterIds.BinarySearch(converterId) < 0;

    /// <summary>Identifies explicit member records encountered while implicit Items is open.</summary>
    /// <param name="record">The serialized record identifier.</param>
    /// <returns>Whether the record needs special handling after implicit Items.</returns>
    private static bool IsExplicitCompiledMemberRecord(BamlRecordType record) => record is
        BamlRecordType.PropertyComplexStart or BamlRecordType.PropertyComplexEnd or
        BamlRecordType.PropertyIListStart or BamlRecordType.PropertyIListEnd or BamlRecordType.PropertyArrayEnd or
        BamlRecordType.Property or BamlRecordType.PropertyWithConverter or BamlRecordType.PropertyStringReference or
        BamlRecordType.PropertyTypeReference or BamlRecordType.ConnectionId;

    /// <summary>Identifies property starts that can follow an implicit member.</summary>
    /// <param name="record">The serialized record identifier.</param>
    /// <returns>Whether the property start belongs to the supported cohort.</returns>
    private static bool IsSupportedCompiledPropertyStart(BamlRecordType record) => record is
        BamlRecordType.Property or BamlRecordType.PropertyWithConverter or
        BamlRecordType.PropertyStringReference or BamlRecordType.PropertyTypeReference or
        BamlRecordType.PropertyComplexStart or BamlRecordType.PropertyIListStart;

    /// <summary>Closes an open implicit member and clears its frame state.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <param name="current">The owning object frame.</param>
    private static void CloseCompiledImplicitMember(CompiledNodeScope scope, CompiledObjectFrame current)
    {
        scope.Writer.WriteEndMember();
        current.ImplicitItemsOpen = false;
        if (!current.ImplicitContentOpen)
        {
            return;
        }

        current.Member = null;
        current.HasChild = false;
        current.ImplicitContentOpen = false;
    }

    /// <summary>Closes an implicit member before a supported property starts.</summary>
    /// <param name="record">The serialized record identifier.</param>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the record may continue through the compiled path.</returns>
    private static bool PrepareCompiledImplicitItems(BamlRecordType record, CompiledNodeScope scope)
    {
        if (scope.Current is not { } current || (!current.ImplicitItemsOpen && !current.ImplicitContentOpen) ||
            !IsExplicitCompiledMemberRecord(record))
        {
            return true;
        }

        if (!IsSupportedCompiledPropertyStart(record))
        {
            return false;
        }

        CloseCompiledImplicitMember(scope, current);
        return true;
    }

    /// <summary>Checks the bounded explicit destination for a compiled null extension.</summary>
    /// <param name="scope">The current compiled node scope.</param>
    /// <returns>Whether the destination is an ordinary writable scalar property.</returns>
    private static bool IsSupportedCompiledNullProperty(CompiledNodeScope scope) =>
        scope.Current is
        {
            IsListProperty: false,
            HasChild: false,
            Member: { IsReadOnly: false, IsAttachable: false, IsDirective: false, IsEvent: false },
        };

    /// <summary>Checks the supported compiled object and null-extension destination.</summary>
    /// <param name="scope">The current compiled node scope.</param>
    /// <param name="type">The resolved object type, if available.</param>
    /// <param name="retrieved">Whether the node retrieves an existing value.</param>
    /// <param name="isNullExtension">Whether the serialized type is the known null extension.</param>
    /// <returns>Whether this object can be translated.</returns>
    private static bool CanStartCompiledElement(CompiledNodeScope scope, Type? type, bool retrieved, bool isNullExtension) =>
        type is not null &&
        (!isNullExtension || (!retrieved && IsSupportedCompiledNullProperty(scope))) &&
        CanStartCompiledObject(scope, type, retrieved);

    /// <summary>Checks the metadata-only destination for an explicit object node.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <param name="type">The exact serialized object type.</param>
    /// <param name="retrieved">Whether the node retrieves the current property value.</param>
    /// <returns>Whether the destination belongs to the supported explicit-property cohort.</returns>
    private static bool CanStartCompiledObject(CompiledNodeScope scope, Type type, bool retrieved)
    {
        if (scope.IsComplete)
        {
            return false;
        }

        return CanStartOpenCompiledObject(scope, type, retrieved);
    }

    /// <summary>Checks an object node before its fragment scope completes.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <param name="type">The exact serialized object type.</param>
    /// <param name="retrieved">Whether the node retrieves the current property value.</param>
    /// <returns>Whether the open scope supports the object node.</returns>
    private static bool CanStartOpenCompiledObject(CompiledNodeScope scope, Type type, bool retrieved)
    {
        if (scope.Current is { IsCollectionItem: true, Member: null } collectionItem)
        {
            return CanStartCollectionItemChild(collectionItem, type, retrieved);
        }

        if (!IsCompiledDestinationOpen(scope))
        {
            return false;
        }

        if (scope.Current?.IsListProperty == true)
        {
            return CanStartCompiledListItem(scope.Current, type, retrieved);
        }

        var member = scope.Current?.Member;
        return retrieved
            ? member?.IsWriteOnly == false && member.Type.UnderlyingType.IsAssignableFrom(type)
            : member?.IsReadOnly != true;
    }

    /// <summary>Checks that another explicit object may begin in the current protocol scope.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the root or an unfilled explicit property can receive an object.</returns>
    private static bool IsCompiledDestinationOpen(CompiledNodeScope scope) =>
        !scope.IsComplete && scope.Current is not { Member: null } &&
        scope.Current is not { IsListProperty: false, HasChild: true };

    /// <summary>Checks a child against the collection item's implicit destination.</summary>
    /// <param name="parent">The collection item's frame.</param>
    /// <param name="type">The serialized child type.</param>
    /// <param name="retrieved">Whether the child requests retrieval.</param>
    /// <returns>Whether the child belongs to the supported cohort.</returns>
    private static bool CanStartCollectionItemChild(CompiledObjectFrame parent, Type type, bool retrieved) =>
        parent.ContentProperty is { } content
            ? CanStartImplicitContent(content, type, retrieved)
            : CanStartImplicitCollectionItem(parent, type, retrieved);

    /// <summary>Checks an ordinary child of a validated scalar content property.</summary>
    /// <param name="member">The serialized and schema content member.</param>
    /// <param name="type">The serialized child type.</param>
    /// <param name="retrieved">Whether the child requests retrieval.</param>
    /// <returns>Whether the child supports direct content assignment.</returns>
    private static bool CanStartImplicitContent(XamlMember member, Type type, bool retrieved) =>
        !retrieved && !typeof(MarkupExtension).IsAssignableFrom(type) && !typeof(IEnumerable).IsAssignableFrom(type) &&
        member.Type.UnderlyingType.IsAssignableFrom(type);

    /// <summary>Checks an ordinary child of an already-created collection item.</summary>
    /// <param name="parent">The collection item's frame.</param>
    /// <param name="type">The serialized child type.</param>
    /// <param name="retrieved">Whether the child requests retrieval.</param>
    /// <returns>Whether the child supports implicit Items framing.</returns>
    private static bool CanStartImplicitCollectionItem(CompiledObjectFrame parent, Type type, bool retrieved)
    {
        if (retrieved || typeof(MarkupExtension).IsAssignableFrom(type) || typeof(IEnumerable).IsAssignableFrom(type) ||
            !HasSingleGenericCollectionInterface(parent.Type.UnderlyingType))
        {
            return false;
        }

        return parent.Type.IsCollection && !parent.Type.IsDictionary && parent.Type.ContentProperty is null &&
            parent.Type.ItemType?.UnderlyingType?.IsAssignableFrom(type) == true;
    }

    /// <summary>Rejects ambiguous generic collection shapes before resolving their item type.</summary>
    /// <param name="type">The serialized collection type.</param>
    /// <returns>Whether the type has exactly one generic collection interface.</returns>
    private static bool HasSingleGenericCollectionInterface(Type type)
    {
        var found = false;
        foreach (var candidate in type.GetInterfaces())
        {
            if (!candidate.IsGenericType || candidate.GetGenericTypeDefinition() != typeof(ICollection<>))
            {
                continue;
            }

            if (found)
            {
                return false;
            }

            found = true;
        }

        return found;
    }

    /// <summary>Checks a concrete list item without constructing it.</summary>
    /// <param name="parent">The element owning the list property.</param>
    /// <param name="type">The serialized item type.</param>
    /// <param name="retrieved">Whether the serialized item requests retrieval.</param>
    /// <returns>Whether the ordinary object is assignable to the declared list item type.</returns>
    private static bool CanStartCompiledListItem(CompiledObjectFrame parent, Type type, bool retrieved) =>
        !retrieved && parent.Member!.Type.ItemType.UnderlyingType.IsAssignableFrom(type) &&
        !typeof(MarkupExtension).IsAssignableFrom(type) &&
        (!typeof(IEnumerable).IsAssignableFrom(type) || IsSupportedCompiledCollectionItem(parent, type));

    /// <summary>Checks a bounded collection-valued item without constructing it.</summary>
    /// <param name="parent">The element owning the list property.</param>
    /// <param name="type">The serialized item type.</param>
    /// <returns>Whether the item supports the existing explicit-object replay path.</returns>
    private static bool IsSupportedCompiledCollectionItem(CompiledObjectFrame parent, Type type)
    {
        if (!parent.ListItemsOpen && !parent.Member!.IsReadOnly && parent.Member.Type.UnderlyingType.IsAssignableFrom(type))
        {
            // WPF assigns a first child of the property type instead of retrieving the existing list.
            return false;
        }

        return IsSupportedCompiledCollectionItemType(type);
    }

    /// <summary>Checks the bounded collection item type shape.</summary>
    /// <param name="type">The serialized item type.</param>
    /// <returns>Whether the type supports the bounded collection cohort.</returns>
    private static bool IsSupportedCompiledCollectionItemType(Type type)
    {
        if (!type.IsClass || !type.IsVisible || type.IsAbstract || type.ContainsGenericParameters ||
            type.GetConstructor(Type.EmptyTypes) is null)
        {
            return false;
        }

        if (typeof(ICollection).IsAssignableFrom(type))
        {
            return true;
        }

        foreach (var candidate in type.GetInterfaces())
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(ICollection<>))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks the supported generic list and collection declarations.</summary>
    /// <param name="member">The exact owner-qualified property.</param>
    /// <returns>Whether metadata identifies a readable List, IList, or ICollection generic declaration.</returns>
    private static bool IsCompiledListMember(XamlMember member)
    {
        if (member.IsWriteOnly || !member.Type.IsCollection || member.Type.IsDictionary)
        {
            return false;
        }

        var type = member.Type.UnderlyingType;
        if (type?.IsGenericType != true)
        {
            return false;
        }

        var definition = type.GetGenericTypeDefinition();
        return definition == typeof(List<>) || definition == typeof(IList<>) || definition == typeof(ICollection<>);
    }

    /// <summary>Closes the implicit list scope and its explicit property.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the matching list end record was handled.</returns>
    private static bool ReadCompiledListEnd(CompiledNodeScope scope)
    {
        if (scope.Current is not { IsListProperty: true, Member: not null } current)
        {
            throw new InvalidDataException("A compiled list property requires a matching end record.");
        }

        if (current.ListItemsOpen)
        {
            scope.Writer.WriteEndMember();
            scope.Writer.WriteEndObject();
        }

        scope.Writer.WriteEndMember();
        current.Member = null;
        current.HasChild = false;
        current.IsListProperty = false;
        current.ListItemsOpen = false;
        return true;
    }

    /// <summary>Retrieves a nonempty list only when its first serialized item begins.</summary>
    /// <param name="scope">The independent node translation state.</param>
    private static void WriteCompiledListPreamble(CompiledNodeScope scope)
    {
        if (scope.Current is not { IsListProperty: true, ListItemsOpen: false } current)
        {
            return;
        }

        scope.Writer.WriteGetObject();
        scope.Writer.WriteStartMember(XamlLanguage.Items);
        current.ListItemsOpen = true;
    }

    /// <summary>Ends the current compiled object after its members are closed.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the matching end record was handled.</returns>
    private static bool ReadCompiledEnd(CompiledNodeScope scope)
    {
        if (!scope.IsOpen)
        {
            throw new InvalidDataException("A compiled resource has an unmatched element end.");
        }

        if (scope.Current!.Member is not null && !scope.Current.ImplicitContentOpen)
        {
            throw new InvalidDataException("A compiled resource has an unclosed complex property.");
        }

        if (scope.Current.ImplicitItemsOpen || scope.Current.ImplicitContentOpen)
        {
            scope.Writer.WriteEndMember();
        }

        if (scope.Current.DelayedConnectionId != NoDelayedConnectionId)
        {
            WriteCompiledMember(scope.Writer, XamlLanguage.ConnectionId, scope.Current.DelayedConnectionId);
        }

        scope.Writer.WriteEndObject();
        _ = scope.Frames.Pop();
        if (scope.Current is { } parent)
        {
            parent.HasChild = true;
        }

        scope.IsComplete = !scope.IsOpen;
        return true;
    }

    /// <summary>Closes the complex property on the same object that opened it.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the matching end record was handled.</returns>
    private static bool ReadCompiledComplexEnd(CompiledNodeScope scope)
    {
        if (scope.Current is { IsListProperty: true })
        {
            return ReadCompiledListEnd(scope);
        }

        if (scope.Current is not { Member: not null, IsListProperty: false } current)
        {
            throw new InvalidDataException("A compiled property end requires an open property.");
        }

        scope.Writer.WriteEndMember();
        current.Member = null;
        current.HasChild = false;
        return true;
    }

    /// <summary>Opens the implicit member on a collection item before child line lookahead.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <param name="parent">The current parent object frame.</param>
    private static void WriteCompiledImplicitMember(CompiledNodeScope scope, CompiledObjectFrame? parent)
    {
        if (parent is not { IsCollectionItem: true, Member: null, ImplicitItemsOpen: false })
        {
            return;
        }

        if (parent.ContentProperty is { } content)
        {
            scope.Writer.WriteStartMember(content);
            parent.Member = content;
            parent.ImplicitContentOpen = true;
            parent.HasChild = false;
            return;
        }

        scope.Writer.WriteStartMember(XamlLanguage.Items);
        parent.ImplicitItemsOpen = true;
    }

    /// <summary>Checks the bounded ordinary scalar content-member shape.</summary>
    /// <param name="member">The exact serialized and schema member.</param>
    /// <returns>Whether the member supports direct reference assignment.</returns>
    private static bool IsSupportedCompiledContentMember(XamlMember member)
    {
        if (member.IsReadOnly || member.IsAttachable || member.IsDirective || member.IsEvent)
        {
            return false;
        }

        var type = member.Type;
        return !type.IsCollection && !type.IsDictionary && type.UnderlyingType is { IsValueType: false };
    }

    /// <summary>Uses the real converter and dictionary consumer for translatable resource sections.</summary>
    /// <param name="dictionary">The receiving resource dictionary.</param>
    /// <param name="bytes">The bounded section beginning with its key records.</param>
    /// <returns>Whether the finite compiled-node cohort handled the complete section.</returns>
    private bool TryReadDeferrableContent(ResourceDictionary dictionary, byte[] bytes)
    {
        CompiledFragmentReader provider = new(this);
        var schema = CreateCompiledSchema(dictionary, LocalAssembly, provider.ReadKeys);
        provider.SetSchema(schema);

        // Preflight translates only metadata and nodes; it never invokes constructors or ProvideValue.
        if (dictionary.Source is null)
        {
            using var validation = new MemoryStream(bytes, false);
            if (!provider.TryValidateKeys(validation))
            {
                if (DeferredObjectWriterFactory is not null)
                {
                    throw new NotSupportedException("The compiled section cannot be replayed through the supplied writer factory.");
                }

                return false;
            }
        }

        var namespaces = CaptureNamespaces();
        var context = new CompiledConversionContext(
            dictionary,
            _component,
            schema,
            DeferredObjectWriterFactory ?? new CompiledWriterFactory(schema, _component, namespaces),
            namespaces);
        dictionary.DeferrableContent = (DeferrableContent)new DeferrableContentConverter().ConvertFrom(context, null, bytes)!;
        return true;
    }

    /// <summary>Copies the metadata snapshot into a bounded independent protocol reader.</summary>
    /// <param name="stream">The bounded fragment stream.</param>
    /// <returns>The independent protocol reader.</returns>
    private BamlDocumentReader CreateFragmentReader(Stream stream)
    {
        var copy = new BamlDocumentReader(_component, new BinaryReader(stream, new UTF8Encoding(false, true), true)) { _localAssembly = _localAssembly };
        CopyTable(_types, copy._types);
        CopyTable(_typeAssemblies, copy._typeAssemblies);
        CopyTable(_assemblies, copy._assemblies);
        CopyTable(_attributes, copy._attributes);
        CopyTable(_attributeOwners, copy._attributeOwners);
        CopyTable(_strings, copy._strings);
        return copy;
    }

    /// <summary>Translates the finite explicit-property cohort without constructing objects.</summary>
    /// <param name="schema">The original document schema.</param>
    /// <returns>The completed nodes, or null for a record outside this cohort.</returns>
    private XamlNodeList? ReadCompiledNodes(XamlSchemaContext schema) =>
        ReadCompiledNodesWithLineState(schema, new());

    /// <summary>Translates a compiled fragment with the supplied reader line state.</summary>
    /// <param name="schema">The original document schema.</param>
    /// <param name="lineState">The state retained across actual resource reads.</param>
    /// <returns>The completed nodes, or null for a record outside this cohort.</returns>
    private XamlNodeList? ReadCompiledNodesWithLineState(XamlSchemaContext schema, CompiledLineState lineState)
    {
        XamlNodeList nodes = new(schema);
        CompiledNodeScope scope = new(nodes.Writer, schema, lineState);
        while (_reader.BaseStream.Position < _reader.BaseStream.Length)
        {
            var offset = _reader.BaseStream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            var end = RecordEnd(record);
            if (!ReadCompiledRecord(record, end, scope))
            {
                return null;
            }

            FinishRecord(end, offset, record);
            if (scope.IsComplete)
            {
                break;
            }
        }

        if (!scope.IsComplete || scope.IsOpen)
        {
            throw new InvalidDataException("A compiled resource does not contain one complete object.");
        }

        nodes.Writer.Close();
        return nodes;
    }

    /// <summary>Dispatches the explicitly supported compiled node records.</summary>
    /// <param name="record">The serialized record identifier.</param>
    /// <param name="end">The exclusive record boundary.</param>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the record belongs to the finite compiled cohort.</returns>
    private bool ReadCompiledRecord(BamlRecordType record, long end, CompiledNodeScope scope) =>
        record == BamlRecordType.ConnectionId &&
        scope.Current is { ImplicitItemsOpen: true } or { Member: not null }
            ? ReadCompiledDelayedConnection(scope)
            : PrepareCompiledImplicitItems(record, scope) && ReadCompiledRecordCore(record, end, scope);

    /// <summary>Dispatches a record that does not require unsupported member transitions.</summary>
    /// <param name="record">The serialized record identifier.</param>
    /// <param name="end">The exclusive record boundary.</param>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the record belongs to the finite compiled cohort.</returns>
    private bool ReadCompiledRecordCore(BamlRecordType record, long end, CompiledNodeScope scope) => record switch
    {
        BamlRecordType.ElementStart => ReadCompiledStart(scope),
        BamlRecordType.ElementEnd => ReadCompiledEnd(scope),
        BamlRecordType.PropertyComplexStart => ReadCompiledComplexStart(scope),
        BamlRecordType.PropertyIListStart => ReadCompiledListStart(scope),
        BamlRecordType.PropertyComplexEnd or BamlRecordType.PropertyIListEnd or BamlRecordType.PropertyArrayEnd => ReadCompiledComplexEnd(scope),
        BamlRecordType.Property or BamlRecordType.PropertyWithConverter => ReadCompiledProperty(record, end, scope),
        BamlRecordType.DefAttribute => ReadCompiledUid(end, scope),
        BamlRecordType.ContentProperty => ReadCompiledContentProperty(scope),
        BamlRecordType.PropertyStringReference => ReadCompiledStringReference(scope),
        BamlRecordType.PropertyTypeReference => ReadCompiledTypeReference(scope),
        BamlRecordType.ConnectionId => ReadCompiledConnection(scope),
        BamlRecordType.LineNumberAndPosition or BamlRecordType.LinePosition => ReadCompiledLineInfo(record, scope),
        _ => false,
    };

    /// <summary>Records a compiled line update without constructing its resource.</summary>
    /// <param name="record">The line record to consume.</param>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the record was handled.</returns>
    private bool ReadCompiledLineInfo(BamlRecordType record, CompiledNodeScope scope)
    {
        if (record == BamlRecordType.LineNumberAndPosition)
        {
            scope.LineState.LineNumber = ReadCompiledLineValue();
        }

        scope.LineState.LinePosition = ReadCompiledLineValue();
        ((IXamlLineInfoConsumer)scope.Writer).SetLineInfo(scope.LineState.LineNumber, scope.LineState.LinePosition);
        return true;
    }

    /// <summary>Reads one bounded line coordinate with the existing truncation diagnostic.</summary>
    /// <returns>The next serialized coordinate.</returns>
    private int ReadCompiledLineValue()
    {
        if (_reader.BaseStream.Length - _reader.BaseStream.Position < sizeof(int))
        {
            throw new EndOfStreamException("Truncated BAML record.");
        }

        return _reader.ReadInt32();
    }

    /// <summary>Consumes line records that WPF processes before an element start node.</summary>
    /// <param name="scope">The independent node translation state.</param>
    private void ReadCompiledElementLineInfo(CompiledNodeScope scope)
    {
        var stream = _reader.BaseStream;
        while (stream.Position < stream.Length)
        {
            var offset = stream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            if (record is not (BamlRecordType.LineNumberAndPosition or BamlRecordType.LinePosition))
            {
                stream.Position = offset;
                return;
            }

            _ = ReadCompiledLineInfo(record, scope);
        }
    }

    /// <summary>Begins an explicitly assigned compiled object without invoking its constructor.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the object has supported flags and an explicit destination.</returns>
    private bool ReadCompiledStart(CompiledNodeScope scope)
    {
        const short nullExtensionTypeId = -422;
        var typeId = _reader.ReadInt16();
        var type = typeId == nullExtensionTypeId ? typeof(NullExtension) : ResolveAvailableCompiledType(typeId);
        var flags = _reader.ReadByte();
        if (flags > ValidElementFlags)
        {
            throw new InvalidDataException("A compiled resource has invalid element flags.");
        }

        // WPF ignores bit 0 here and uses bit 1 to retrieve the current member value.
        // Keep the serialized type for subsequent owner-qualified property records; the
        // writer alone invokes the getter when this retained fragment is inflated.
        var retrieved = (flags & RetrievedObjectFlag) != 0;
        if (!CanStartCompiledElement(scope, type, retrieved, typeId == nullExtensionTypeId))
        {
            return false;
        }

        var parent = scope.Current;
        var isCollectionItem = parent is { IsListProperty: true } && typeof(IEnumerable).IsAssignableFrom(type);
        var xamlType = scope.Schema.GetXamlType(type);
        WriteCompiledListPreamble(scope);
        WriteCompiledImplicitMember(scope, parent);

        scope.Frames.Push(new(xamlType) { IsCollectionItem = isCollectionItem });
        ReadCompiledElementLineInfo(scope);
        if (retrieved)
        {
            scope.Writer.WriteGetObject();
        }
        else
        {
            scope.Writer.WriteStartObject(xamlType);
        }

        return true;
    }

    /// <summary>Records an exact scalar content property for a collection-valued item.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the serialized and schema members belong to the supported cohort.</returns>
    private bool ReadCompiledContentProperty(CompiledNodeScope scope)
    {
        if (scope.Current is not { IsCollectionItem: true, Member: null, ImplicitItemsOpen: false, ContentProperty: null } current)
        {
            return false;
        }

        var attributeId = _reader.ReadInt16();
        if (attributeId < 0 || !_attributeOwners.ContainsKey(attributeId) || !_attributes.ContainsKey(attributeId))
        {
            return false;
        }

        var member = ResolveCompiledMember(current.Type, true, attributeId);
        if (member is null || !Equals(member, current.Type.ContentProperty) || !IsSupportedCompiledContentMember(member))
        {
            return false;
        }

        current.ContentProperty = member;
        return true;
    }

    /// <summary>Opens an exact owner-qualified complex property on the current object.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the property belongs to the explicit assignment cohort.</returns>
    private bool ReadCompiledComplexStart(CompiledNodeScope scope)
    {
        var member = ResolveCompiledMember(scope.CurrentType, scope.IsOpen, _reader.ReadInt16());
        if (member is null || scope.Current!.Member is not null ||
            ((member.Type.IsCollection || member.Type.IsDictionary) && !IsCompiledListMember(member)))
        {
            return false;
        }

        scope.Current.Member = member;
        scope.Current.HasChild = false;
        scope.Current.IsListProperty = IsCompiledListMember(member);
        scope.Writer.WriteStartMember(member);
        return true;
    }

    /// <summary>Opens an explicit readable generic list property.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the property supports native implicit list framing.</returns>
    private bool ReadCompiledListStart(CompiledNodeScope scope)
    {
        var member = ResolveCompiledMember(scope.CurrentType, scope.IsOpen, _reader.ReadInt16());
        if (member is null || scope.Current!.Member is not null || !IsCompiledListMember(member))
        {
            return false;
        }

        scope.Current.Member = member;
        scope.Current.HasChild = false;
        scope.Current.IsListProperty = true;
        scope.Writer.WriteStartMember(member);
        return true;
    }

    /// <summary>Translates the known x:Uid directive without resolving its writer-owned alias.</summary>
    /// <param name="end">The exclusive record boundary.</param>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the directive belongs to the supported cohort.</returns>
    private bool ReadCompiledUid(long end, CompiledNodeScope scope)
    {
        if (scope.Current is not { } current || (current.Member is not null && !current.ImplicitContentOpen))
        {
            return false;
        }

        var value = ReadString(end);
        if (end - _reader.BaseStream.Position < sizeof(short))
        {
            throw new InvalidDataException("BAML directive identifier exceeds its record boundary.");
        }

        if (_reader.ReadInt16() != UidDirectiveId)
        {
            return false;
        }

        if (current.ImplicitItemsOpen || current.ImplicitContentOpen)
        {
            CloseCompiledImplicitMember(scope, current);
        }

        WriteCompiledMember(scope.Writer, XamlLanguage.Uid, value);
        return true;
    }

    /// <summary>Translates a scalar property when its serialized owner and converter record are supported.</summary>
    /// <param name="record">The property record kind.</param>
    /// <param name="end">The exclusive record boundary.</param>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the property can be faithfully replayed.</returns>
    private bool ReadCompiledProperty(BamlRecordType record, long end, CompiledNodeScope scope)
    {
        var member = ResolveCompiledMember(scope.CurrentType, scope.IsOpen, _reader.ReadInt16());
        if (member is null || scope.Current!.Member is not null)
        {
            return false;
        }

        var text = ReadString(end);
        if (record == BamlRecordType.PropertyWithConverter)
        {
            var converterId = _reader.ReadInt16();

            // WPF emits a raw string when the ID selects no converter, and for StringConverter.
            if (!IsRawCompiledConverter(converterId))
            {
                return false;
            }
        }

        WriteCompiledMember(scope.Writer, member, text);
        return true;
    }

    /// <summary>Translates a string-table reference through its serialized owner.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the member belongs to the finite compiled cohort.</returns>
    private bool ReadCompiledStringReference(CompiledNodeScope scope)
    {
        var member = ResolveCompiledMember(scope.CurrentType, scope.IsOpen, _reader.ReadInt16());
        if (member is null || scope.Current!.Member is not null)
        {
            return false;
        }

        var id = _reader.ReadInt16();
        var text = _strings.GetValueOrDefault(id)
            ?? throw new InvalidDataException($"Undefined BAML string identifier {id}.");
        WriteCompiledMember(scope.Writer, member, text);
        return true;
    }

    /// <summary>Translates a type-table reference through its serialized owner.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the member belongs to the finite compiled cohort.</returns>
    private bool ReadCompiledTypeReference(CompiledNodeScope scope)
    {
        var member = ResolveCompiledMember(scope.CurrentType, scope.IsOpen, _reader.ReadInt16());
        if (member is null || scope.Current!.Member is not null)
        {
            return false;
        }

        var type = ResolveAvailableCompiledType(_reader.ReadInt16());
        if (type is null)
        {
            return false;
        }

        WriteCompiledMember(scope.Writer, member, type);
        return true;
    }

    /// <summary>Retains a connection identifier until the owning object ends.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the connection record was handled.</returns>
    private bool ReadCompiledDelayedConnection(CompiledNodeScope scope)
    {
        scope.Current!.DelayedConnectionId = _reader.ReadInt32();
        return true;
    }

    /// <summary>Translates a component connection identifier on an open compiled object.</summary>
    /// <param name="scope">The independent node translation state.</param>
    /// <returns>Whether the connection record was handled.</returns>
    private bool ReadCompiledConnection(CompiledNodeScope scope)
    {
        if (!scope.IsOpen)
        {
            throw new InvalidDataException("A compiled connection identifier requires an open object.");
        }

        if (scope.Current!.Member is not null)
        {
            return false;
        }

        scope.Writer.WriteStartMember(XamlLanguage.ConnectionId);
        scope.Writer.WriteValue(_reader.ReadInt32());
        scope.Writer.WriteEndMember();
        return true;
    }

    /// <summary>Resolves only already available component and portable framework types during preflight.</summary>
    /// <param name="id">The serialized type identifier.</param>
    /// <returns>The available type, or null so the existing loader retains lazy assembly resolution.</returns>
    private Type? ResolveAvailableCompiledType(short id)
    {
        var name = id < 0 && -id < BamlKnownTypes.GetCount()
            ? BamlKnownTypes.GetName(-id)
            : _types.GetValueOrDefault(id);

        // Undefined identifiers retain the existing protocol error rather than becoming a fallback.
        return name is null ? ResolveType(id) : LocalAssembly.GetType(name) ?? FindRuntimeType(name);
    }

    /// <summary>Resolves owner metadata without eagerly loading an unused external resource assembly.</summary>
    /// <param name="attributeId">The owner-qualified property identifier.</param>
    /// <returns>The available owner, or null for legacy lazy handling.</returns>
    private Type? ResolveAvailableCompiledOwner(short attributeId)
    {
        if (attributeId < 0)
        {
            try
            {
                return AttributeOwner(attributeId);
            }
            catch (NotSupportedException)
            {
                // Valid known owners outside the legacy namespace resolver remain on its existing path.
                return null;
            }
        }

        if (!_attributeOwners.TryGetValue(attributeId, out var ownerId))
        {
            throw new InvalidDataException($"Undefined BAML property identifier {attributeId}.");
        }

        return ResolveAvailableCompiledType(ownerId);
    }

    /// <summary>Requires an exact serialized owner and schema member before choosing finite node replay.</summary>
    /// <param name="type">The open compiled type.</param>
    /// <param name="open">Whether the resource object is open.</param>
    /// <param name="attributeId">The serialized owner-qualified member identifier.</param>
    /// <returns>The exact supported member, or null for legacy compiler handling.</returns>
    private XamlMember? ResolveCompiledMember(XamlType? type, bool open, short attributeId)
    {
        if (!open || type is null)
        {
            throw new InvalidDataException("A compiled property requires an open object.");
        }

        var owner = ResolveAvailableCompiledOwner(attributeId);
        if (owner is null || type.UnderlyingType != owner)
        {
            return null;
        }

        var member = type.GetMember(Attribute(attributeId));
        return member?.IsAttachable == false && member.DeclaringType.UnderlyingType == owner ? member : null;
    }

    /// <summary>Retains the last line coordinates consumed by a compiled reader.</summary>
    private sealed class CompiledLineState
    {
        /// <summary>Gets or sets the most recently observed source line.</summary>
        internal int LineNumber { get; set; }

        /// <summary>Gets or sets the most recently observed source position.</summary>
        internal int LinePosition { get; set; }
    }

    /// <summary>Retains node translation state without allocating the serialized resource.</summary>
    /// <param name="writer">The independent node buffer writer.</param>
    /// <param name="schema">The document schema.</param>
    /// <param name="lineState">The reader's current line state.</param>
    private sealed class CompiledNodeScope(XamlWriter writer, XamlSchemaContext schema, CompiledLineState lineState)
    {
        /// <summary>Gets the independent node buffer writer.</summary>
        internal XamlWriter Writer { get; } = writer;

        /// <summary>Gets the original document schema.</summary>
        internal XamlSchemaContext Schema { get; } = schema;

        /// <summary>Gets the open object frames, bounded by the serialized fragment.</summary>
        internal Stack<CompiledObjectFrame> Frames { get; } = new();

        /// <summary>Gets the line state for this translation.</summary>
        internal CompiledLineState LineState { get; } = lineState;

        /// <summary>Gets the current object frame.</summary>
        internal CompiledObjectFrame? Current => Frames.Count == 0 ? null : Frames.Peek();

        /// <summary>Gets the exact current object type.</summary>
        internal XamlType? CurrentType => Current?.Type;

        /// <summary>Gets whether an object scope is open.</summary>
        internal bool IsOpen => Frames.Count != 0;

        /// <summary>Gets or sets whether the root object has completed.</summary>
        internal bool IsComplete { get; set; }
    }

    /// <summary>Retains only schema metadata for one explicit object assignment.</summary>
    /// <param name="type">The exact serialized object type.</param>
    private sealed class CompiledObjectFrame(XamlType type)
    {
        /// <summary>Gets the exact serialized object type.</summary>
        internal XamlType Type { get; } = type;

        /// <summary>Gets or sets the explicitly open complex property.</summary>
        internal XamlMember? Member { get; set; }

        /// <summary>Gets or sets whether the explicit property uses list records.</summary>
        internal bool IsListProperty { get; set; }

        /// <summary>Gets or sets whether this object was accepted as a collection-valued list item.</summary>
        internal bool IsCollectionItem { get; set; }

        /// <summary>Gets or sets the validated serialized content property.</summary>
        internal XamlMember? ContentProperty { get; set; }

        /// <summary>Gets or sets whether the implicit content member is open.</summary>
        internal bool ImplicitContentOpen { get; set; }

        /// <summary>Gets or sets whether this collection's implicit Items member is open.</summary>
        internal bool ImplicitItemsOpen { get; set; }

        /// <summary>Gets or sets the final connection identifier delayed by an open member or implicit Items.</summary>
        internal int DelayedConnectionId { get; set; } = NoDelayedConnectionId;

        /// <summary>Gets or sets whether a nonempty list has its implicit writer scope.</summary>
        internal bool ListItemsOpen { get; set; }

        /// <summary>Gets or sets whether that property has a completed object value.</summary>
        internal bool HasChild { get; set; }
    }

    /// <summary>Retains private protocol tables independently of the live component reader.</summary>
    private sealed class CompiledFragmentReader
    {
        /// <summary>The immutable metadata owner; it never reads from the original document stream.</summary>
        private readonly BamlDocumentReader _snapshot;

        /// <summary>Serializes actual fragment translation against the shared line state.</summary>
        private readonly Lock _lineGate = new();

        /// <summary>The coordinates retained across actual resource reads.</summary>
        private readonly CompiledLineState _lineState = new();

        /// <summary>The WPF schema shared by independent fragment readers.</summary>
        private XamlSchemaContext? _schema;

        /// <summary>Initializes a new instance of the <see cref="CompiledFragmentReader"/> class.</summary>
        /// <param name="source">The live document reader.</param>
        /// <param name="schema">The document schema.</param>
        internal CompiledFragmentReader(BamlDocumentReader source, XamlSchemaContext? schema = null)
        {
            _snapshot = source.CreateFragmentReader(Stream.Null);
            _schema = schema;
        }

        /// <summary>Connects the document schema before any retained fragment is translated.</summary>
        /// <param name="schema">The actual BAML document schema.</param>
        internal void SetSchema(XamlSchemaContext schema) => _schema = schema;

        /// <summary>Reads only the key table and retains bounded value segments without inspecting value nodes.</summary>
        /// <param name="stream">The bounded compiled section.</param>
        /// <returns>The independent compiled resource entries.</returns>
        internal List<(object Key, bool Shared, Func<System.Xaml.XamlReader?> Reader)> ReadKeys(Stream stream)
        {
            List<(object Key, bool Shared, Func<System.Xaml.XamlReader?> Reader)> entries = [];
            foreach (var section in ReadSectionsWithSharedLineState(stream))
            {
                entries.Add((section.Key, section.Shared, () =>
                {
                    if (section.Offset == section.Bytes.Length)
                    {
                        return null;
                    }

                    var nodes = (section.Offset == 0
                        ? ReadNodesWithSharedLineState(section.Bytes)
                        : ReadNodesWithSharedLineStateAtOffset(section.Bytes, section.Offset))
                        ?? throw new NotSupportedException("The compiled resource is outside the supported explicit-property fragment cohort.");
                    return nodes.GetReader();
                }));
            }

            return entries;
        }

        /// <summary>Validates every compiled resource without retaining its translated nodes.</summary>
        /// <param name="stream">The bounded compiled section.</param>
        /// <returns>Whether all entries belong to the implemented fragment cohort.</returns>
        internal bool TryValidateKeys(Stream stream)
        {
            foreach (var section in ReadSections(stream))
            {
                if (section.Offset == section.Bytes.Length)
                {
                    continue;
                }

                if ((section.Offset == 0
                    ? ReadNodes(section.Bytes)
                    : ReadNodesAtOffset(section.Bytes, section.Offset)) is null)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Translates one independently retained value segment.</summary>
        /// <param name="bytes">The exact serialized resource tree.</param>
        /// <returns>The translated nodes, or null when the record cohort is unsupported.</returns>
        private XamlNodeList? ReadNodes(byte[] bytes) => ReadNodesAtOffset(bytes, 0);

        /// <summary>Translates a value at its offset using isolated preflight line state.</summary>
        /// <param name="bytes">The complete bounded value section.</param>
        /// <param name="offset">The value's position in the section.</param>
        /// <returns>The translated nodes, or null when the record cohort is unsupported.</returns>
        private XamlNodeList? ReadNodesAtOffset(byte[] bytes, int offset)
        {
            using var stream = new MemoryStream(bytes, false) { Position = offset };
            var parser = _snapshot.CreateFragmentReader(stream);
            return parser.ReadCompiledNodes(_schema ?? throw new InvalidOperationException("The compiled fragment schema has not been connected."));
        }

        /// <summary>Translates a resource while retaining this reader's latest line coordinates.</summary>
        /// <param name="bytes">The exact serialized resource tree.</param>
        /// <returns>The translated nodes, or null when the record cohort is unsupported.</returns>
        private XamlNodeList? ReadNodesWithSharedLineState(byte[] bytes) => ReadNodesWithSharedLineStateAtOffset(bytes, 0);

        /// <summary>Translates a value at its offset while retaining reader line coordinates.</summary>
        /// <param name="bytes">The complete bounded value section.</param>
        /// <param name="offset">The value's position in the section.</param>
        /// <returns>The translated nodes, or null when the record cohort is unsupported.</returns>
        private XamlNodeList? ReadNodesWithSharedLineStateAtOffset(byte[] bytes, int offset)
        {
            lock (_lineGate)
            {
                using var stream = new MemoryStream(bytes, false) { Position = offset };
                var parser = _snapshot.CreateFragmentReader(stream);
                return parser.ReadCompiledNodesWithLineState(
                    _schema ?? throw new InvalidOperationException("The compiled fragment schema has not been connected."),
                    _lineState);
            }
        }

        /// <summary>Reads keys while retaining line coordinates consumed by their records.</summary>
        /// <param name="stream">The bounded compiled section.</param>
        /// <returns>The retained key and value locations.</returns>
        private List<(object Key, bool Shared, byte[] Bytes, int Offset)> ReadSectionsWithSharedLineState(Stream stream)
        {
            lock (_lineGate)
            {
                return ReadSections(stream, _lineState);
            }
        }

        /// <summary>Retains the bounded value section and each key's independent position.</summary>
        /// <param name="stream">The bounded section positioned at its first key.</param>
        /// <param name="lineState">The optional shared line state for actual key reads.</param>
        /// <returns>The resource keys, sharing flags, value section and offsets.</returns>
        private List<(object Key, bool Shared, byte[] Bytes, int Offset)> ReadSections(Stream stream, CompiledLineState? lineState = null)
        {
            var parser = _snapshot.CreateFragmentReader(stream);
            var keys = parser.ReadDeferredKeys(stream.Length, _schema, lineState ?? new());
            var length = stream.Length - stream.Position;
            ValidateDeferredOffsets(keys, length, validateUniqueKeys: false, allowIndependentOffsets: true);
            var bytes = parser._reader.ReadBytes(checked((int)length));
            List<(object Key, bool Shared, byte[] Bytes, int Offset)> sections = [];
            foreach (var key in keys)
            {
                sections.Add((key.Key, key.Shared, bytes, key.Offset));
            }

            return sections;
        }
    }

    /// <summary>Constructs independent resource writers while preserving the original component root.</summary>
    /// <param name="schema">The document schema.</param>
    /// <param name="root">The component root.</param>
    /// <param name="namespaces">The enclosing namespace snapshot.</param>
    private sealed class CompiledWriterFactory(XamlSchemaContext schema, object root, IReadOnlyDictionary<string, string> namespaces) : IXamlObjectWriterFactory
    {
        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new()
        {
            IgnoreCanConvert = true,
            PreferUnconvertedDictionaryKeys = true,
            SkipDuplicatePropertyCheck = true,
        };

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            var writer = new XamlObjectWriter(schema, settings);
            SetCompiledRoot(writer, root);
            foreach (var entry in namespaces)
            {
                if (settings is not null || entry.Value.StartsWith("clr-namespace:", StringComparison.Ordinal))
                {
                    writer.WriteNamespace(new(entry.Value, entry.Key));
                }
            }

            return writer;
        }
    }

    /// <summary>Provides the actual dictionary destination to binary content conversion.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="root">The original component root.</param>
    /// <param name="schema">The document schema.</param>
    /// <param name="factory">The enclosing writer factory.</param>
    /// <param name="namespaces">The enclosing namespace snapshot.</param>
    private sealed class CompiledConversionContext(
        ResourceDictionary dictionary,
        object root,
        XamlSchemaContext schema,
        IXamlObjectWriterFactory factory,
        IReadOnlyDictionary<string, string> namespaces) :
        ITypeDescriptorContext, IXamlSchemaContextProvider, IProvideValueTarget, IRootObjectProvider, IXamlNamespaceResolver, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object Instance => dictionary;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext => schema;

        /// <inheritdoc/>
        public object TargetObject => dictionary;

        /// <inheritdoc/>
        public object TargetProperty => typeof(ResourceDictionary).GetProperty(nameof(ResourceDictionary.DeferrableContent))!;

        /// <inheritdoc/>
        public object RootObject => root;

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(IXamlObjectWriterFactory))
            {
                return factory;
            }

            return serviceType == typeof(IXamlSchemaContextProvider) || serviceType == typeof(IProvideValueTarget) ||
                serviceType == typeof(IRootObjectProvider) || serviceType == typeof(IXamlNamespaceResolver) ||
                serviceType == typeof(IXamlTypeResolver) ? this : null;
        }

        /// <inheritdoc/>
        public string GetNamespace(string prefix) => namespaces.GetValueOrDefault(prefix)!;

        /// <inheritdoc/>
        public IEnumerable<NamespaceDeclaration> GetNamespacePrefixes()
        {
            foreach (var entry in namespaces)
            {
                yield return new NamespaceDeclaration(entry.Value, entry.Key);
            }
        }

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName)
        {
            var name = XamlTypeName.Parse(qualifiedTypeName, this);
            if (!name.Namespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
            {
                throw new NotSupportedException("Compiled static keys require a CLR namespace mapping.");
            }

            return schema.GetXamlType(name)?.UnderlyingType
                ?? throw new XamlObjectWriterException($"Cannot resolve type '{qualifiedTypeName}'.");
        }

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;
    }
}
