// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Exercises template capture through actual object-writer deferred services.</summary>
[NotInParallel]
public sealed class TemplateContentTests
{
    /// <summary>The name repeated safely in independent template instances.</summary>
    private const string InstanceName = "templateChild";

    /// <summary>The enclosing resource key retained after the parent writer is closed.</summary>
    private const string ResourceKey = "templateLabel";

    /// <summary>The enclosing resource value resolved by the replayed markup extension.</summary>
    private const string ResourceValue = "from parent context";

    /// <summary>The replacement resource value observed by a later replay.</summary>
    private const string UpdatedResourceValue = "updated parent context";

    /// <summary>TemplateContent keeps the canonical opaque public shape and defer-load metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicContractIsOpaqueAndUsesTypedDeferredMetadata()
    {
        var type = typeof(TemplateContent);
        var attribute = type.GetCustomAttribute<XamlDeferLoadAttribute>();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length).IsEqualTo(0);
        await Assert.That(type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
        await Assert.That(attribute!.LoaderType).IsEqualTo(typeof(TemplateContentLoader));
        await Assert.That(attribute.ContentType).IsEqualTo(typeof(FrameworkElement));
        var load = typeof(TemplateContentLoader).GetMethod(nameof(TemplateContentLoader.Load))!;
        var nullability = new NullabilityInfoContext();
        await Assert.That(nullability.Create(load.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (var parameter in load.GetParameters())
        {
            await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>The actual deferred writer delays creation and preserves ambient resources for fresh replays.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredWriterCreatesFreshTreesWithSavedParentResources()
    {
        var host = CaptureContent(out var constructedButtons, out var externalNames);
        await Assert.That(constructedButtons).IsEqualTo(0);
        var first = (Button)CreateInstance(host.Content!);
        var second = (Button)CreateInstance(host.Content!);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(first.Name).IsEqualTo(InstanceName);
        await Assert.That(second.Name).IsEqualTo(InstanceName);
        await Assert.That(first.Content).IsEqualTo(ResourceValue);
        await Assert.That(second.Content).IsEqualTo(ResourceValue);
        first.Content = "changed instance";
        await Assert.That(second.Content).IsEqualTo(ResourceValue);
        await Assert.That(ReferenceEquals(externalNames.FindName(InstanceName), host)).IsTrue();
    }

    /// <summary>Documents that this foundation resolves resources at replay time from retained ambient objects.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplayObservesChangesToRetainedAmbientResources()
    {
        var host = CaptureContent(out _, out _);
        var first = (Button)CreateInstance(host.Content!);
        host.Resources[ResourceKey] = UpdatedResourceValue;
        var second = (Button)CreateInstance(host.Content!);
        await Assert.That(first.Content).IsEqualTo(ResourceValue);
        await Assert.That(second.Content).IsEqualTo(UpdatedResourceValue);
    }

    /// <summary>Load checks provider, then reader, before requesting the required factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadUsesCanonicalValidationAndMissingServiceDiagnostics()
    {
        var loader = new TemplateContentLoader();
        var provider = new MissingServices();
        var providerError = await Assert.That(() => loader.Load(null!, null!)).Throws<ArgumentNullException>();
        var readerError = await Assert.That(() => loader.Load(null!, provider)).Throws<ArgumentNullException>();
        await Assert.That(provider.RequestedService).IsNull();
        var nodes = new XamlNodeList(new XamlSchemaContext());
        nodes.Writer.Close();
        using var reader = nodes.GetReader();
        var serviceError = await Assert.That(() => loader.Load(reader, provider)).Throws<InvalidOperationException>();
        await Assert.That(providerError!.ParamName).IsEqualTo("serviceProvider");
        await Assert.That(readerError!.ParamName).IsEqualTo("xamlReader");
        await Assert.That(provider.RequestedService).IsEqualTo(typeof(IXamlObjectWriterFactory));
        await Assert.That(serviceError!.Message).IsEqualTo(
            "Deferring loader 'TemplateContentLoader' requires that 'IXamlObjectWriterFactory' be implemented in the IServiceProvider.");
    }

    /// <summary>Save rejects every argument combination before trying to use services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SaveUsesCanonicalUnsupportedContract()
    {
        var error = await Assert.That(static () => new TemplateContentLoader().Save(null!, null!))
            .Throws<NotSupportedException>();
        await Assert.That(error!.Message).IsEqualTo(
            "Deferring loader 'TemplateContentLoader' does not support the Save operation.");
    }

    /// <summary>Captures a real deferred member while a FrameworkElement supplies ambient resources.</summary>
    /// <param name="constructedButtons">Receives the number of child buttons constructed during capture.</param>
    /// <param name="externalNames">Receives the parent namescope, which template instances must not modify.</param>
    /// <returns>The completed enclosing object after its writer is closed.</returns>
    private static DeferredContentHost CaptureContent(out int constructedButtons, out NameScope externalNames)
    {
        var schema = new XamlSchemaContext();
        var hostType = schema.GetXamlType(typeof(DeferredContentHost));
        var buttonType = schema.GetXamlType(typeof(Button));
        var extensionType = schema.GetXamlType(typeof(StaticResourceExtension));
        var createdButtons = 0;
        var root = new DeferredContentHost();
        externalNames = new();
        externalNames.RegisterName(InstanceName, root);
        var settings = new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = externalNames,
            RegisterNamesOnExternalNamescope = true,
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not Button)
                {
                    return;
                }

                createdButtons++;
            },
        };
        using var writer = new XamlObjectWriter(schema, settings);
        writer.WriteStartObject(hostType);
        writer.WriteStartMember(hostType.GetMember(nameof(FrameworkElement.Resources)));
        writer.WriteValue(new ResourceDictionary { [ResourceKey] = ResourceValue });
        writer.WriteEndMember();
        writer.WriteStartMember(hostType.GetMember(nameof(DeferredContentHost.Content)));
        writer.WriteStartObject(buttonType);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(InstanceName);
        writer.WriteEndMember();
        writer.WriteStartMember(buttonType.GetMember(nameof(Button.Content)));
        writer.WriteStartObject(extensionType);
        writer.WriteStartMember(extensionType.GetMember(nameof(StaticResourceExtension.ResourceKey)));
        writer.WriteValue(ResourceKey);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.Close();
        settings.RootObjectInstance = new();
        settings.AfterBeginInitHandler = static (_, _) => throw new InvalidOperationException("Caller settings changed after capture.");
        constructedButtons = createdButtons;
        return (DeferredContentHost)writer.Result;
    }

    /// <summary>Calls the internal framework integration point without widening its public contract.</summary>
    /// <param name="content">The retained template content.</param>
    /// <returns>The newly created root.</returns>
    private static DependencyObject CreateInstance(TemplateContent content) =>
        (DependencyObject)typeof(TemplateContent)
            .GetMethod("LoadContent", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(content, null)!;

    /// <summary>Provides an ordinary typed destination for the real deferring-loader pipeline.</summary>
    public sealed class DeferredContentHost : FrameworkElement
    {
        /// <summary>Gets or sets the deferred child tree.</summary>
        public TemplateContent? Content { get; set; }
    }

    /// <summary>Records the service requested by the loader while supplying no services.</summary>
    private sealed class MissingServices : IServiceProvider
    {
        /// <summary>Gets the last service type requested by the loader.</summary>
        internal Type? RequestedService { get; private set; }

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            RequestedService = serviceType;
            return null;
        }
    }
}
