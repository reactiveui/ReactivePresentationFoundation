// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the declared WPF parser context contract and XML conversion behavior.</summary>
public sealed class ParserContextTests
{
    /// <summary>The number of public constructors declared by WPF.</summary>
    private const int ConstructorCount = 2;

    /// <summary>The OuterNamespace test value.</summary>
    private const string OuterNamespace = "urn:outer";

    /// <summary>The InnerNamespace test value.</summary>
    private const string InnerNamespace = "urn:inner";

    /// <summary>The Language test value.</summary>
    private const string Language = "fr-CA";

    /// <summary>The TargetTypeProperty test value.</summary>
    private const string TargetTypeProperty = "TargetType";

    /// <summary>The SchemaContextProperty test value.</summary>
    private const string SchemaContextProperty = "SchemaContext";

    /// <summary>The Prefix test value.</summary>
    private const string Prefix = "p";

    /// <summary>The RootNamespace test value.</summary>
    private const string RootNamespace = "urn:root";

    /// <summary>The ChangedNamespace test value.</summary>
    private const string ChangedNamespace = "urn:changed";

    /// <summary>The AbsoluteUri test value.</summary>
    private const string AbsoluteUri = "https://example.test/a%20b.xaml?q=x%23y";

    /// <summary>The RelativeUri test value.</summary>
    private const string RelativeUri = "relative.xaml";

    /// <summary>The FolderUri test value.</summary>
    private const string FolderUri = "folder/view.xaml";

    /// <summary>The EnglishLanguage test value.</summary>
    private const string EnglishLanguage = "en";

    /// <summary>The FreezeProperty test value.</summary>
    private const string FreezeProperty = "FreezeFreezables";

    /// <summary>The PushScopeMethod test value.</summary>
    private const string PushScopeMethod = "PushScope";

    /// <summary>The PopScopeMethod test value.</summary>
    private const string PopScopeMethod = "PopScope";

    /// <summary>The public properties declared by the pinned WPF ParserContext.</summary>
    private static readonly string[] PropertyNames =
    [
        nameof(ParserContext.BaseUri), nameof(ParserContext.XamlTypeMapper), nameof(ParserContext.XmlLang),
        nameof(ParserContext.XmlnsDictionary), nameof(ParserContext.XmlSpace),
    ];

    /// <summary>The public methods declared by the pinned WPF ParserContext.</summary>
    private static readonly string[] MethodNames =
    [
        "get_BaseUri", "get_XamlTypeMapper", "get_XmlLang", "get_XmlnsDictionary", "get_XmlSpace",
        "set_BaseUri", "set_XamlTypeMapper", "set_XmlLang", "set_XmlSpace", "op_Implicit", "ToXmlParserContext",
    ];

    /// <summary>Default state is empty, lazy, stable, and exposed through IUriContext.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAndNullAssignmentsMatchWpf()
    {
        var context = new ParserContext();
        var dictionary = context.XmlnsDictionary;
        await Assert.That(context.BaseUri).IsNull();
        await Assert.That(context.XamlTypeMapper).IsNull();
        await Assert.That(context.XmlLang).IsEqualTo(string.Empty);
        await Assert.That(context.XmlSpace).IsEqualTo(string.Empty);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(dictionary, context.XmlnsDictionary)).IsTrue();
        context.XmlLang = null;
        context.XmlSpace = null;
        context.XamlTypeMapper = null;
        ((IUriContext)context).BaseUri = new(RelativeUri, UriKind.Relative);
        await Assert.That(context.XmlLang).IsEqualTo(string.Empty);
        await Assert.That(context.XmlSpace).IsNull();
        await Assert.That(context.BaseUri.OriginalString).IsEqualTo(RelativeUri);
        ((IUriContext)context).BaseUri = null;
        await Assert.That(context.BaseUri).IsNull();
    }

    /// <summary>XML constructors and both conversion entry points preserve active namespace and XML settings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlContextRoundTripCopiesNamespaceScopes()
    {
        var manager = new XmlNamespaceManager(new NameTable());
        manager.AddNamespace(string.Empty, RootNamespace);
        manager.AddNamespace(Prefix, OuterNamespace);
        manager.PushScope();
        manager.AddNamespace(Prefix, InnerNamespace);
        var source = new XmlParserContext(null, manager, Language, XmlSpace.Preserve)
        {
            BaseURI = AbsoluteUri,
        };
        var context = new ParserContext(source);
        _ = manager.PopScope();
        await Assert.That(() => ParserContext.ToXmlParserContext(context)).Throws<ArgumentException>();
        context.XmlnsDictionary.Remove("xmlns");
        XmlParserContext converted = context;
        await Assert.That(context.XmlLang).IsEqualTo(Language);
        await Assert.That(context.XmlSpace).IsEqualTo(nameof(XmlSpace.Preserve));
        await Assert.That(context.XmlnsDictionary[Prefix]).IsEqualTo(InnerNamespace);
        await Assert.That(converted.NamespaceManager!.LookupNamespace(Prefix)).IsEqualTo(InnerNamespace);
        await Assert.That(converted.NamespaceManager.LookupNamespace(string.Empty)).IsEqualTo(RootNamespace);
        await Assert.That(converted.XmlSpace).IsEqualTo(XmlSpace.Preserve);
        await Assert.That(converted.XmlLang).IsEqualTo(Language);
        await Assert.That(converted.BaseURI).IsEqualTo(AbsoluteUri);
        context.XmlnsDictionary[Prefix] = ChangedNamespace;
        await Assert.That(converted.NamespaceManager.LookupNamespace(Prefix)).IsEqualTo(InnerNamespace);
        var roundTrip = new ParserContext(ParserContext.ToXmlParserContext(context));
        await Assert.That(roundTrip.XmlnsDictionary[Prefix]).IsEqualTo(ChangedNamespace);
        await Assert.That(roundTrip.BaseUri).IsEqualTo(context.BaseUri);
    }

    /// <summary>XML whitespace conversion accepts enum names, ignores format failures, and retains null source whitespace.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WhitespaceAndEmptyXmlContextsFollowConverterBehavior()
    {
        var context = new ParserContext(new XmlParserContext(null, null, null, XmlSpace.None));
        await Assert.That(context.XmlLang).IsEqualTo(string.Empty);
        await Assert.That(context.XmlSpace).IsEqualTo(nameof(XmlSpace.None));
        await Assert.That(context.BaseUri).IsNull();
        await Assert.That(context.XmlnsDictionary.Count).IsEqualTo(0);
        context.XmlSpace = nameof(XmlSpace.Default);
        await Assert.That(ParserContext.ToXmlParserContext(context).XmlSpace).IsEqualTo(XmlSpace.Default);
        context.XmlSpace = "preserve";
        await Assert.That(ParserContext.ToXmlParserContext(context).XmlSpace).IsEqualTo(XmlSpace.Preserve);
        context.XmlSpace = "invalid-whitespace";
        await Assert.That(ParserContext.ToXmlParserContext(context).XmlSpace).IsEqualTo(XmlSpace.None);
        context.XmlSpace = null;
        await Assert.That(ParserContext.ToXmlParserContext(context).XmlSpace).IsEqualTo(XmlSpace.None);
        await Assert.That(context.XmlSpace).IsNull();
        await Assert.That(ParserContext.ToXmlParserContext(context).BaseURI).IsEqualTo(string.Empty);
    }

    /// <summary>Relative URIs survive construction but the upstream conversion path rejects their absolute reconstruction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeUrisAndNullContextsKeepUpstreamFailureBehavior()
    {
        var source = new XmlParserContext(null, null, EnglishLanguage, XmlSpace.Default) { BaseURI = FolderUri };
        var context = new ParserContext(source);
        await Assert.That(context.BaseUri.IsAbsoluteUri).IsFalse();
        await Assert.That(context.BaseUri.OriginalString).IsEqualTo(FolderUri);
        await Assert.That(() => ParserContext.ToXmlParserContext(context)).Throws<UriFormatException>();
        await Assert.That(static () => new ParserContext((XmlParserContext)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ParserContext.ToXmlParserContext(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ConvertImplicitNull()).Throws<ArgumentNullException>();
    }

    /// <summary>Namespace, language, whitespace, target, and freeze scopes restore while mapper and URI remain shared.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedScopesRestoreOnlyScopedState()
    {
        var context = new ParserContext { XmlLang = EnglishLanguage, XmlSpace = nameof(XmlSpace.Default) };
        context.XmlnsDictionary[Prefix] = OuterNamespace;
        SetInternal(context, TargetTypeProperty, typeof(string));
        InvokeScope(context, PushScopeMethod);
        InvokeScope(context, PushScopeMethod);
        context.XmlLang = "de";
        context.XmlSpace = null;
        context.XmlnsDictionary[Prefix] = InnerNamespace;
        SetInternal(context, TargetTypeProperty, typeof(int));
        SetInternal(context, FreezeProperty, true);
        var mapper = new XamlTypeMapper([]);
        context.XamlTypeMapper = mapper;
        context.BaseUri = new("https://example.test/inner.xaml");
        InvokeScope(context, PopScopeMethod);
        await Assert.That(context.XmlLang).IsEqualTo(EnglishLanguage);
        await Assert.That(context.XmlSpace).IsEqualTo(nameof(XmlSpace.Default));
        await Assert.That(context.XmlnsDictionary[Prefix]).IsEqualTo(OuterNamespace);
        await Assert.That(GetInternal(context, TargetTypeProperty)).IsEqualTo(typeof(string));
        await Assert.That((bool)GetInternal(context, FreezeProperty)!).IsFalse();
        InvokeScope(context, PopScopeMethod);
        await Assert.That(context.XmlLang).IsEqualTo(EnglishLanguage);
        await Assert.That(ReferenceEquals(context.XamlTypeMapper, mapper)).IsTrue();
        await Assert.That(context.BaseUri.AbsolutePath).IsEqualTo("/inner.xaml");
    }

    /// <summary>Mapper transitions bind actual schema contexts and preserve the upstream null-after-assignment exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MapperTransitionsRebindResolutionContext()
    {
        var mapper = new XamlTypeMapper([]);
        var context = new ParserContext { XamlTypeMapper = mapper };
        var original = GetInternal(context, SchemaContextProperty);
        await Assert.That(original).IsNotNull();
        context.XamlTypeMapper = mapper;
        await Assert.That(ReferenceEquals(original, GetInternal(context, SchemaContextProperty))).IsTrue();
        context.XamlTypeMapper = new([]);
        await Assert.That(ReferenceEquals(original, GetInternal(context, SchemaContextProperty))).IsFalse();
        await Assert.That(() => context.XamlTypeMapper = null).Throws<NullReferenceException>();
        await Assert.That(context.XamlTypeMapper).IsNull();
        context.XamlTypeMapper = null;
        await Assert.That(context.XamlTypeMapper).IsNull();
    }

    /// <summary>Declared public metadata has the exact WPF shape with oblivious reference slots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaredMetadataMatchesWpf()
    {
        var type = typeof(ParserContext);
        const BindingFlags PublicDeclared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var properties = type.GetProperties(PublicDeclared);
        var methods = type.GetMethods(PublicDeclared);
        var nullability = new NullabilityInfoContext();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.GetInterfaces()).IsEquivalentTo([typeof(IUriContext)]);
        await Assert.That(type.GetConstructors().Length).IsEqualTo(ConstructorCount);
        await Assert.That(properties.Length).IsEqualTo(PropertyNames.Length);
        await Assert.That(methods.Length).IsEqualTo(MethodNames.Length);
        foreach (string name in PropertyNames)
        {
            var property = type.GetProperty(name) ?? throw new InvalidOperationException(name);
            await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(property.CanWrite).IsEqualTo(name != nameof(ParserContext.XmlnsDictionary));
        }

        foreach (var constructor in type.GetConstructors())
        {
            foreach (var parameter in constructor.GetParameters())
            {
                await Assert.That(parameter.ParameterType).IsEqualTo(typeof(XmlParserContext));
                await Assert.That(parameter.Name).IsEqualTo("xmlParserContext");
                await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }

        foreach (string name in MethodNames)
        {
            var method = type.GetMethod(name, PublicDeclared) ?? throw new InvalidOperationException(name);
            if (!method.ReturnType.IsValueType)
            {
                await Assert.That(nullability.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }

            foreach (var parameter in method.GetParameters())
            {
                await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Exercises the conversion operator with a null input.</summary>
    /// <returns>The XML context if conversion succeeds.</returns>
    private static XmlParserContext ConvertImplicitNull() => (ParserContext)null!;

    /// <summary>Calls a scope operation through internal metadata.</summary>
    /// <param name="context">The parser context.</param>
    /// <param name="method">The scope method name.</param>
    private static void InvokeScope(ParserContext context, string method) =>
        _ = typeof(ParserContext).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(context, null);

    /// <summary>Reads an internal context property.</summary>
    /// <param name="context">The parser context.</param>
    /// <param name="property">The property name.</param>
    /// <returns>The current internal value.</returns>
    private static object? GetInternal(ParserContext context, string property) =>
        typeof(ParserContext).GetProperty(property, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(context);

    /// <summary>Assigns an internal context property.</summary>
    /// <param name="context">The parser context.</param>
    /// <param name="property">The property name.</param>
    /// <param name="value">The new property value.</param>
    private static void SetInternal(ParserContext context, string property, object value) =>
        typeof(ParserContext).GetProperty(property, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(context, value);
}
