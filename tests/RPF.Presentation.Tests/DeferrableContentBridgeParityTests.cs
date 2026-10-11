// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public shape and conversion contract of WPF's deferred-content bridge.</summary>
public sealed class DeferrableContentBridgeParityTests
{
    /// <summary>The native deferred-content constructor parameter count.</summary>
    private const int ConstructorParameterCount = 5;

    /// <summary>The first byte in the binary-content test payload.</summary>
    private const byte FirstPayloadByte = 3;

    /// <summary>The second byte in the binary-content test payload.</summary>
    private const byte SecondPayloadByte = 1;

    /// <summary>The third byte in the binary-content test payload.</summary>
    private const byte ThirdPayloadByte = 4;

    /// <summary>The value returned after the test payload is exhausted.</summary>
    private const int EndOfStream = -1;

    /// <summary>The exact missing schema-provider message from PresentationFramework resources.</summary>
    private const string MissingSchemaService = "Deferring loader 'DeferrableContentConverter' requires that 'IXamlSchemaContextProvider' be implemented in the IServiceProvider.";

    /// <summary>The exact missing writer-factory message from PresentationFramework resources.</summary>
    private const string MissingWriterService = "Deferring loader 'DeferrableContentConverter' requires that 'IXamlObjectWriterFactory' be implemented in the IServiceProvider.";

    /// <summary>The exact missing target-provider message from PresentationFramework resources.</summary>
    private const string MissingTargetService = "Deferring loader 'DeferrableContentConverter' requires that 'IProvideValueTarget' be implemented in the IServiceProvider.";

    /// <summary>The exact missing root-provider message from PresentationFramework resources.</summary>
    private const string MissingRootService = "Deferring loader 'DeferrableContentConverter' requires that 'IRootObjectProvider' be implemented in the IServiceProvider.";

    /// <summary>The exact unsupported-schema message from PresentationFramework resources.</summary>
    private const string ExpectedBamlSchema = "DeferrableContentConverter requires that the SchemaContext be of type System.Windows.Baml2006.Baml2006SchemaContext.";

    /// <summary>The exact invalid-target message from PresentationFramework resources.</summary>
    private const string ExpectedDictionary = "DeferrableContent is only allowed on ResourceDictionaries.";

    /// <summary>The exact invalid-binary-content message from PresentationFramework resources.</summary>
    private const string ExpectedBinary = "Unexpected value. Deferrable content must be provided as a System.Stream or System.Byte[].";

    /// <summary>Checks the reference-assembly visibility and TypeConverter metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicTypesAndConverterMetadataMatchWpfReferenceApi()
    {
        Type contentType = GetPublicType("System.Windows.DeferrableContent");
        Type converterType = GetPublicType("System.Windows.DeferrableContentConverter");

        await Assert.That(contentType.IsPublic).IsTrue();
        await Assert.That(contentType.IsClass).IsTrue();

        ConstructorInfo[] publicConstructors = contentType.GetConstructors(BindingFlags.Instance | BindingFlags.Public);
        await Assert.That(publicConstructors.Length).IsEqualTo(0);

        ConstructorInfo[] internalConstructors = contentType.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        await Assert.That(internalConstructors.Length).IsEqualTo(1);
        ParameterInfo[] constructorParameters = internalConstructors[0].GetParameters();
        await Assert.That(constructorParameters.Length).IsEqualTo(ConstructorParameterCount);
        await Assert.That(constructorParameters[0].ParameterType).IsEqualTo(typeof(Stream));
        await Assert.That(constructorParameters[1].ParameterType.FullName).IsEqualTo("System.Windows.Baml2006.Baml2006SchemaContext");
        await Assert.That(constructorParameters[2].ParameterType).IsEqualTo(typeof(IXamlObjectWriterFactory));
        await Assert.That(constructorParameters[3].ParameterType).IsEqualTo(typeof(IServiceProvider));
        await Assert.That(constructorParameters[4].ParameterType).IsEqualTo(typeof(object));

        await Assert.That(converterType.IsPublic).IsTrue();
        await Assert.That(converterType.IsClass).IsTrue();
        await Assert.That(typeof(TypeConverter).IsAssignableFrom(converterType)).IsTrue();
        await Assert.That(converterType.GetConstructor(Type.EmptyTypes) is not null).IsTrue();

        TypeConverterAttribute? attribute = contentType.GetCustomAttribute<TypeConverterAttribute>();
        await Assert.That(attribute).IsNotNull();
        await Assert.That(Type.GetType(attribute!.ConverterTypeName, throwOnError: true)).IsEqualTo(converterType);
    }

    /// <summary>Checks that only streams and byte arrays are added as binary converter inputs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanConvertFromAcceptsStreamSubtypesAndByteArrays()
    {
        TypeConverter converter = CreateConverter();

        await Assert.That(converter.CanConvertFrom(typeof(Stream))).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(MemoryStream))).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(byte[]))).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(object))).IsFalse();
    }

    /// <summary>Checks null-value fallback and the null-context guard for non-null input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertFromPreservesNullFallbackAndRequiresContextForBinaryInput()
    {
        TypeConverter converter = CreateConverter();

        await Assert.That(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, null!))
            .Throws<NotSupportedException>();
        ArgumentNullException? exception = await Assert.That(
            () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, Array.Empty<byte>()))
            .Throws<ArgumentNullException>();
        await Assert.That(exception).IsNotNull();
        await Assert.That(exception?.ParamName).IsEqualTo("context");
    }

    /// <summary>Checks required service ordering and native missing-service messages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertFromRequiresServicesInSchemaWriterTargetRootOrder()
    {
        TypeConverter converter = CreateConverter();
        object schemaContext = GetBamlSchemaContext();

        InvalidOperationException? noSchema = await Assert.That(
            () => converter.ConvertFrom(
                new ConversionContext(schemaContext, missing: typeof(IXamlSchemaContextProvider)),
                CultureInfo.InvariantCulture,
                new MemoryStream()))
            .Throws<InvalidOperationException>();
        await Assert.That(noSchema).IsNotNull();
        await Assert.That(noSchema?.Message).IsEqualTo(MissingSchemaService);

        InvalidOperationException? noWriter = await Assert.That(
            () => converter.ConvertFrom(
                new ConversionContext(schemaContext, missing: typeof(IXamlObjectWriterFactory)),
                CultureInfo.InvariantCulture,
                new MemoryStream()))
            .Throws<InvalidOperationException>();
        await Assert.That(noWriter).IsNotNull();
        await Assert.That(noWriter?.Message).IsEqualTo(MissingWriterService);

        InvalidOperationException? noTarget = await Assert.That(
            () => converter.ConvertFrom(
                new ConversionContext(schemaContext, missing: typeof(IProvideValueTarget)),
                CultureInfo.InvariantCulture,
                new MemoryStream()))
            .Throws<InvalidOperationException>();
        await Assert.That(noTarget).IsNotNull();
        await Assert.That(noTarget?.Message).IsEqualTo(MissingTargetService);

        InvalidOperationException? noRoot = await Assert.That(
            () => converter.ConvertFrom(
                new ConversionContext(schemaContext, missing: typeof(IRootObjectProvider)),
                CultureInfo.InvariantCulture,
                new MemoryStream()))
            .Throws<InvalidOperationException>();
        await Assert.That(noRoot).IsNotNull();
        await Assert.That(noRoot?.Message).IsEqualTo(MissingRootService);
    }

    /// <summary>Checks invalid schema rejection before the converter requests its writer factory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertFromRejectsNonBamlSchemaContextBeforeRequestingWriterServices()
    {
        TypeConverter converter = CreateConverter();
        ConversionContext context = new(new XamlSchemaContext(), missing: typeof(IXamlObjectWriterFactory));

        InvalidOperationException? exception = await Assert.That(
            () => converter.ConvertFrom(context, CultureInfo.InvariantCulture, new MemoryStream()))
            .Throws<InvalidOperationException>();
        await Assert.That(exception).IsNotNull();
        await Assert.That(exception?.Message).IsEqualTo(ExpectedBamlSchema);
        await Assert.That(context.RequestedServices.Count).IsEqualTo(1);
        await Assert.That(context.RequestedServices[0]).IsEqualTo(typeof(IXamlSchemaContextProvider));
    }

    /// <summary>Checks target validation and unsupported values after required services are available.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertFromValidatesResourceDictionaryTargetAndBinaryValue()
    {
        TypeConverter converter = CreateConverter();
        object schemaContext = GetBamlSchemaContext();
        ConversionContext wrongTarget = new(schemaContext, targetObject: new object());

        InvalidOperationException? targetException = await Assert.That(
            () => converter.ConvertFrom(wrongTarget, CultureInfo.InvariantCulture, new MemoryStream()))
            .Throws<InvalidOperationException>();
        await Assert.That(targetException).IsNotNull();
        await Assert.That(targetException?.Message).IsEqualTo(ExpectedDictionary);

        ConversionContext validTarget = new(schemaContext, targetObject: new ResourceDictionary());
        InvalidOperationException? valueException = await Assert.That(
            () => converter.ConvertFrom(validTarget, CultureInfo.InvariantCulture, "not binary"))
            .Throws<InvalidOperationException>();
        await Assert.That(valueException).IsNotNull();
        await Assert.That(valueException?.Message).IsEqualTo(ExpectedBinary);
    }

    /// <summary>Checks successful stream and byte-array conversion and retained deferred payload state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertFromCreatesDeferredContentWithStreamAndParentContext()
    {
        TypeConverter converter = CreateConverter();
        object schemaContext = GetBamlSchemaContext();
        byte[] bytes = [FirstPayloadByte, SecondPayloadByte, ThirdPayloadByte];
        await using MemoryStream stream = new(bytes);
        ConversionContext streamContext = new(schemaContext);

        object deferred = converter.ConvertFrom(streamContext, CultureInfo.InvariantCulture, stream)!;
        await Assert.That(deferred.GetType()).IsEqualTo(GetPublicType("System.Windows.DeferrableContent"));
        await Assert.That(ReadDeferredProperty(deferred, nameof(Stream))).IsSameReferenceAs(stream);
        await Assert.That(ReadDeferredProperty(deferred, "SchemaContext")).IsSameReferenceAs(schemaContext);
        await Assert.That(ReadDeferredProperty(deferred, "ObjectWriterFactory")).IsSameReferenceAs(streamContext);
        await Assert.That(ReadDeferredProperty(deferred, "ObjectWriterParentSettings"))
            .IsSameReferenceAs(streamContext.ParentSettings);
        await Assert.That(ReadDeferredProperty(deferred, "ServiceProvider")).IsSameReferenceAs(streamContext);
        await Assert.That(ReadDeferredProperty(deferred, "RootObject")).IsSameReferenceAs(streamContext.RootObject);

        ConversionContext byteContext = new(schemaContext);
        object byteDeferred = converter.ConvertFrom(byteContext, CultureInfo.InvariantCulture, bytes)!;
        Stream wrappedStream = (Stream)ReadDeferredProperty(byteDeferred, nameof(Stream))!;
        await Assert.That(wrappedStream).IsNotSameReferenceAs(bytes);
        await Assert.That(wrappedStream.ReadByte()).IsEqualTo(FirstPayloadByte);
        await Assert.That(wrappedStream.ReadByte()).IsEqualTo(SecondPayloadByte);
        await Assert.That(wrappedStream.ReadByte()).IsEqualTo(ThirdPayloadByte);
        await Assert.That(wrappedStream.ReadByte()).IsEqualTo(EndOfStream);
    }

    /// <summary>Checks parent metadata identity and the local assembly captured by both constructors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BamlSchemaContextDelegatesMetadataAndRetainsLocalAssembly()
    {
        Assembly localAssembly = typeof(DeferrableContentBridgeParityTests).Assembly;
        XamlSchemaContext sharedParent = System.Windows.Markup.XamlReader.GetWpfSchemaContext();
        XamlSchemaContext sharedParentContext = (XamlSchemaContext)CreateBamlSchemaContext(localAssembly);

        await Assert.That(ReadSchemaProperty(sharedParentContext, "LocalAssembly")).IsSameReferenceAs(localAssembly);
        await Assert.That(sharedParentContext.GetXamlType(typeof(ResourceDictionary)))
            .IsSameReferenceAs(sharedParent.GetXamlType(typeof(ResourceDictionary)));

        XamlSchemaContext explicitParent = new();
        XamlSchemaContext explicitParentContext = (XamlSchemaContext)CreateBamlSchemaContext(localAssembly, explicitParent);
        await Assert.That(ReadSchemaProperty(explicitParentContext, "LocalAssembly")).IsSameReferenceAs(localAssembly);
        await Assert.That(explicitParentContext.GetXamlType(typeof(string)))
            .IsSameReferenceAs(explicitParent.GetXamlType(typeof(string)));
    }

    /// <summary>Gets a public framework type from the PresentationFramework assembly.</summary>
    /// <param name="fullName">The fully qualified type name.</param>
    /// <returns>The resolved type.</returns>
    private static Type GetPublicType(string fullName) =>
        typeof(Application).Assembly.GetType(fullName, throwOnError: true)!;

    /// <summary>Creates the public deferrable-content converter.</summary>
    /// <returns>The converter instance.</returns>
    private static TypeConverter CreateConverter() =>
        (TypeConverter)Activator.CreateInstance(GetPublicType("System.Windows.DeferrableContentConverter"))!;

    /// <summary>Constructs the internal BAML schema context through its runtime constructor.</summary>
    /// <param name="localAssembly">The local assembly to retain.</param>
    /// <param name="parent">An optional schema context used for metadata lookup.</param>
    /// <returns>The constructed schema context.</returns>
    private static object CreateBamlSchemaContext(Assembly? localAssembly, XamlSchemaContext? parent = null)
    {
        Type schemaType = typeof(Application).Assembly.GetType(
            "System.Windows.Baml2006.Baml2006SchemaContext",
            throwOnError: true)!;
        Type[] signature = parent is null
            ? [typeof(Assembly)]
            : [typeof(Assembly), typeof(XamlSchemaContext)];
        ConstructorInfo constructor = schemaType.GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            signature,
            null)!;
        object?[] arguments = parent is null ? [localAssembly] : [localAssembly, parent];
        return constructor.Invoke(arguments);
    }

    /// <summary>Creates the BAML schema context used by converter contract tests.</summary>
    /// <returns>The context with no local assembly.</returns>
    private static object GetBamlSchemaContext() => CreateBamlSchemaContext(localAssembly: null);

    /// <summary>Reads an internal property from a framework instance.</summary>
    /// <param name="instance">The framework object.</param>
    /// <param name="propertyName">The property name.</param>
    /// <returns>The property value, if present.</returns>
    private static object? ReadDeferredProperty(object instance, string propertyName) =>
        instance.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(instance);

    /// <summary>Reads an internal property from a schema context.</summary>
    /// <param name="schemaContext">The schema context.</param>
    /// <param name="propertyName">The property name.</param>
    /// <returns>The property value, if present.</returns>
    private static object? ReadSchemaProperty(object schemaContext, string propertyName) =>
        schemaContext.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(schemaContext);

    /// <summary>Provides schema, writer, target, and root services to converter calls.</summary>
    private sealed class ConversionContext :
        ITypeDescriptorContext,
        IXamlSchemaContextProvider,
        IXamlObjectWriterFactory,
        IProvideValueTarget,
        IRootObjectProvider
    {
        /// <summary>The optional service omitted by this context.</summary>
        private readonly Type? _missing;

        /// <summary>Initializes a new instance of the <see cref="ConversionContext"/> class.</summary>
        /// <param name="schemaContext">The schema context returned to the converter.</param>
        /// <param name="targetObject">The target object, or a resource dictionary by default.</param>
        /// <param name="missing">An optional service to omit.</param>
        public ConversionContext(object schemaContext, object? targetObject = null, Type? missing = null)
        {
            SchemaContext = (XamlSchemaContext)schemaContext;
            TargetObject = targetObject ?? new ResourceDictionary();
            _missing = missing;
        }

        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext { get; }

        /// <inheritdoc/>
        public object TargetObject { get; }

        /// <inheritdoc/>
        public object TargetProperty => this;

        /// <inheritdoc/>
        public object RootObject { get; } = new();

        /// <summary>Gets the parent writer settings returned to the deferred-content constructor.</summary>
        public XamlObjectWriterSettings ParentSettings { get; } = new();

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <summary>Gets the service requests made by the converter.</summary>
        public List<Type> RequestedServices { get; } = new();

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            RequestedServices.Add(serviceType);
            if (serviceType == _missing)
            {
                return null;
            }

            return serviceType.IsInstanceOfType(this) ? this : null;
        }

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => ParentSettings;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged() { }
    }
}
