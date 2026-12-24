# Validation

This folder holds test harnesses that are separate from the main test projects in `tests/`.
A **harness** is a small project or script that checks one behavior.

- A folder ending in `Aot` publishes with Native AOT, which compiles to native code before it runs.
- A folder ending in `Oracle` takes the expected answer from real WPF.
- The shell scripts here set up and use the Linux test machine described in [wsl2](wsl2/README.md).

| Folder | What it checks or holds |
| --- | --- |
| [AclGuardianProbeTests](AclGuardianProbeTests/README.md) | Restoring a Windows file permission after a process stops. |
| [AnimationConverterAot](AnimationConverterAot/README.md) | Key time, repeat and duration converters. |
| [AttributeProviderRegistryAot](AttributeProviderRegistryAot/README.md) | Registered attribute provider types. |
| BgraPngEncoderAot | The internal PNG encoder. |
| [BitmapComponentResolverAot](BitmapComponentResolverAot/README.md) | Resolving component resource assemblies. |
| BitmapComponentResources | A resource assembly that bitmap tests load. |
| [BitmapMetadataAot](BitmapMetadataAot/README.md) | Image metadata reading. |
| [BitmapPalettesOracle](BitmapPalettesOracle/README.md) | Built-in palette colors from WPF. |
| BitmapSignedComponentResources | A signed resource assembly that bitmap tests load. |
| [BitmapSourcePixelOracle](BitmapSourcePixelOracle/README.md) | Bitmap decoding, conversion and pixels. |
| [CollectionViewLiteralAot](CollectionViewLiteralAot/README.md) | Registration of literal collection view items. |
| [CollectionViewTypeRegistryAot](CollectionViewTypeRegistryAot/README.md) | Collection view type lookup. |
| [CommandConverterAot](CommandConverterAot/README.md) | Command text conversion. |
| [CommonDialogResourcesAot](CommonDialogResourcesAot/README.md) | Translated dialog labels. |
| [CompatibilityApp](CompatibilityApp/README.md) | Reusable control libraries. |
| [DataGridEnumValuesAot](DataGridEnumValuesAot/README.md) | Enum values for data grid columns. |
| [DecoratorContent](DecoratorContent/README.md) | Content ownership in shared XAML. |
| [DescriptorSpecialMethodAot](DescriptorSpecialMethodAot/README.md) | Special method lookup on descriptors. |
| DesktopControlLab | The desktop control sample built with the RPF SDK. |
| [DirectPropertyFactoryAot](DirectPropertyFactoryAot/README.md) | Direct property factory registry. |
| [DocumentAot](DocumentAot/README.md) | Fixed document page breaking. |
| [FigureLengthAot](FigureLengthAot/README.md) | `FigureLength` conversion. |
| FileDialogCallbackOracle | Cancel after a rejected file selection. |
| [FileDialogs](FileDialogs/README.md) | Open, save and folder dialogs. |
| FixedDocumentSequenceInline | Page breaking callbacks on real WPF. |
| [FolderLinkAot](FolderLinkAot/README.md) | Folder dialog file system code. |
| [FolderWorkspaceWpf11Oracle](FolderWorkspaceWpf11Oracle/README.md) | The showcase folder workspace on WPF 11. |
| [FontsAot](FontsAot/README.md) | Font loading. |
| [FontsGeneratedResourcesAot](FontsGeneratedResourcesAot/README.md) | Fonts from generated resources. |
| [FrameworkElementFactoryTypeRegistryAot](FrameworkElementFactoryTypeRegistryAot/README.md) | Element creation from registered types. |
| [GlyphTypefaceOracle](GlyphTypefaceOracle/README.md) | Glyph behavior on real WPF. |
| [GtkShortcutFailure](GtkShortcutFailure/README.md) | GLib error handling. |
| [GtkSidebarOrdering](GtkSidebarOrdering/README.md) | A model for chooser sidebar order. |
| [IccColorAot](IccColorAot/README.md) | ICC color profiles. |
| [IccMatrixProfile](IccMatrixProfile/README.md) | Matrix profile colors against WPF. |
| IccProfileTransformAot | Transforms between ICC profiles. |
| [InputSerializerAot](InputSerializerAot/README.md) | Key and mouse value serializers. |
| ItemsTextAot | Trim metadata for item text. |
| [JpegDpiAot](JpegDpiAot/README.md) | JPEG resolution reading. |
| [LocalWindowsCaptureV810](LocalWindowsCaptureV810/README.md) | Local Windows capture runner. |
| Matrix3DProjectiveOracle | Projective 3D transforms on real WPF. |
| [MenuSharedLab](MenuSharedLab/README.md) | Menu XAML built three ways. |
| MetadataPrerequisite | Metadata lookup from a WPF-compiled assembly. |
| NativeAotGeometry | Native asset provenance. |
| [NavigationAot](NavigationAot/README.md) | Frame navigation. |
| [NullableBoolConverterAot](NullableBoolConverterAot/README.md) | `NullableBoolConverter`. |
| [NullableRegistrationAot](NullableRegistrationAot/README.md) | Registration of nullable property types. |
| OpenFolderManagedContract | Folder dialog state and selection order against WPF. |
| [OpenFolderSidebarNativeOracle](OpenFolderSidebarNativeOracle/README.md) | Sidebar order in the WPF folder dialog. |
| [OpenTypeGeometryOracle](OpenTypeGeometryOracle/README.md) | TrueType glyph outlines. |
| PrintTicketXml | Print ticket media sizes. |
| [PropertyPathConversionAot](PropertyPathConversionAot/README.md) | Property path value conversion. |
| RawBitmapConversionAot | Raw pixel format conversion. |
| [RelativeSourceReparentingOracle](RelativeSourceReparentingOracle/README.md) | Ancestor bindings after a parent change. |
| [RPF.MigrationSample](RPF.MigrationSample/README.md) | Migration of a WPF window. |
| [ShaderEffectAot](ShaderEffectAot/README.md) | Shader effect cloning. |
| [StandardColorProfileAot](StandardColorProfileAot/README.md) | Fallback color profiles. |
| [StaticExtensionAot](StaticExtensionAot/README.md) | `x:Static` lookup. |
| [StaticExtensionGeneratorAot](StaticExtensionGeneratorAot/README.md) | Generated `x:Static` registration. |
| [TextChangeBlockContract](TextChangeBlockContract/README.md) | Text box change blocks and undo. |
| [TextFormatterLinesAot](TextFormatterLinesAot/README.md) | Text line formatting. |
| [TextRunCacheOracle](TextRunCacheOracle/README.md) | Text run caching on real WPF. |
| [ThemedControlsAot](ThemedControlsAot/README.md) | Themed built-in controls. |
| [ValueSerializerAot](ValueSerializerAot/README.md) | Value serializer lookup. |
| [ValueSerializerAttributeReaderAot](ValueSerializerAttributeReaderAot/README.md) | A registered serializer attribute reader. |
| Viewport3DVisualGeometryHitOracle | Hit testing and bounds of visual trees. |
| VisualTreeHelperOffsetOracle | Visual changes during rendering preparation. |
| [WeakEventManagerAot](WeakEventManagerAot/README.md) | Weak event subscription. |
| [WindowSizeWpf11Oracle](WindowSizeWpf11Oracle/README.md) | Window sizing on WPF 11. |
| [WpfEditedExistingFileOracle](WpfEditedExistingFileOracle/README.md) | Typed names in the WPF folder dialog. |
| [WpfPublicPlaceShutdown](WpfPublicPlaceShutdown/README.md) | Shutdown while the WPF folder dialog opens. |
| [WpfSdkSwitch](WpfSdkSwitch/README.md) | Moving a WPF project to the RPF SDK. |
| [wsl2](wsl2/README.md) | Fedora WSL2 test machine profile and installer tests. |
| XamlAmbientAccessParity | Metadata comparison for ambient and access types. |
| [XamlArrayAot](XamlArrayAot/README.md) | Array creation. |
| [XamlArrayGeneratorAot](XamlArrayGeneratorAot/README.md) | Generated array registration. |
| [XamlArrayWriterAot](XamlArrayWriterAot/README.md) | Array types in the XAML writer. |
| [XamlAttributeTypeNameAot](XamlAttributeTypeNameAot/README.md) | Type names in attributes. |
| [XamlCollectionMethodAot](XamlCollectionMethodAot/README.md) | Collection `Add` method lookup. |
| [XamlCollectionSchemaAot](XamlCollectionSchemaAot/README.md) | Collection classification. |
| [XamlDependencyPropertyFieldAot](XamlDependencyPropertyFieldAot/README.md) | Dependency property field lookup. |
| [XamlDictionaryEntryAot](XamlDictionaryEntryAot/README.md) | Dictionary entry reading. |
| XamlDictionaryEntryGeneratorAot | Generated dictionary entry registration. |
| [XamlPrivateAccessAot](XamlPrivateAccessAot/README.md) | Private access type lookup. |
| [XamlSchemaMemberAot](XamlSchemaMemberAot/README.md) | XAML member discovery. |
| [XamlSchemaTypesAot](XamlSchemaTypesAot/README.md) | XAML schema type lookup. |
| [XamlShouldSerializeAot](XamlShouldSerializeAot/README.md) | `ShouldSerialize` method lookup. |
| [XamlValueConverterAot](XamlValueConverterAot/README.md) | Registered value converters. |
| [XamlValueConverterFactoryAot](XamlValueConverterFactoryAot/README.md) | Generated converter construction. |
| [XamlValueConverterNarrowAot](XamlValueConverterNarrowAot/README.md) | A directly named converter. |
| [XamlWriterAttributesAot](XamlWriterAttributesAot/README.md) | Type attributes in the XAML writer. |
| [XpsTextAot](XpsTextAot/README.md) | XPS documents and text. |
