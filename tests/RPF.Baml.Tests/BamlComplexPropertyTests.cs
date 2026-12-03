// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Windows.Data;
using System.Windows.Media;

namespace RPF.Baml.Tests;

/// <summary>Exercises complex property records from an actual Microsoft WPF Page compilation.</summary>
public sealed partial class BamlComplexPropertyTests
{
    /// <summary>The frozen stream's SHA-256, independently checked when extracting the fixture.</summary>
    private const string FixtureHash = "f6648e824c778d67c5e3daa4d2f9c1dd270cc9cb0bc1a3559efb25f96a509bc7";

    /// <summary>The load-time name referenced by the genuine forward Binding.</summary>
    private const string SourceName = "DeferredSource";

    /// <summary>The number of direct visual children in the original Page.</summary>
    private const int PageChildren = 2;

    /// <summary>The connection identifier assigned to the Page root.</summary>
    private const int RootConnection = 1;

    /// <summary>The connection identifier assigned to the forward binding target.</summary>
    private const int TargetConnection = 2;

    /// <summary>The connection identifier assigned to the templated content owner.</summary>
    private const int OwnerConnection = 3;

    /// <summary>The connection identifier assigned by the Microsoft generated Page connector.</summary>
    private const int SourceConnection = 4;

    /// <summary>The first byte of the genuine Binding value element.</summary>
    private const int BindingStart = 853;

    /// <summary>The first byte after the genuine Binding element-start record.</summary>
    private const int BindingStartEnd = 857;

    /// <summary>The first byte after the genuine Binding value element.</summary>
    private const int BindingEnd = 921;

    /// <summary>The position of the genuine Binding property's closing record.</summary>
    private const int BindingPropertyEnd = 921;

    /// <summary>The position of the genuine Template property's closing record.</summary>
    private const int TemplatePropertyEnd = 1083;

    /// <summary>The position of the genuine Content property's closing record.</summary>
    private const int ContentPropertyEnd = 1173;

    /// <summary>The position of the genuine complex property's two-byte identifier.</summary>
    private const int BindingPropertyIdentifier = 846;

    /// <summary>The position of the high byte of the genuine TemplateBinding extension identifier.</summary>
    private const int TemplateBindingExtensionHighByte = 1064;

    /// <summary>The position of the genuine deferred ContentPresenter element-end record.</summary>
    private const int PresenterElementEnd = 1072;

    /// <summary>The first byte of the genuine source ConnectionId record.</summary>
    private const int SourceConnectionStart = 1109;

    /// <summary>The first byte after the genuine source ConnectionId record.</summary>
    private const int SourceConnectionEnd = 1114;

    /// <summary>The protocol bit marking a type-valued extension argument.</summary>
    private const byte TypeArgumentFlag = 0x40;

    /// <summary>The protocol record closing an element rather than a property.</summary>
    private const byte ElementEndRecord = 4;

    /// <summary>The protocol record prematurely closing the document.</summary>
    private const byte DocumentEndRecord = 2;

    /// <summary>
    /// Unchanged NamesPage.baml compiled on Linux with Microsoft's net10.0-windows WPF SDK
    /// from validation/COHORTS.md (cohort GeneratedPageNames); license: third-party/dotnet-wpf/LICENSE.TXT and its shared Page source on 2026-10-24.
    /// The corresponding unchanged DLL SHA-256 is 895d224338eef86c2f2600938cdf847ae76be6edbf0828247441017938838f47.
    /// Keeping these actual bytes as C# text avoids a binary-only fixture update; this is a newly
    /// compiled fixture, not the unavailable historical DLL described by older validation receipts.
    /// </summary>
    private const string FixtureBase64 =
        "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcJwAAI0dlbmVyYXRlZFBhZ2VOYW1lcy5SZWZlcmVuY2VGaXh0dXJlHSkAAAAAI0dlbmVyYXRlZFBhZ2VOYW1lc0ZpeHR1cmUuTmFtZXNQYWdlAwAAADUBAAAADQAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABxTBQBPU3lzdGVtLlhhbWwsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49Yjc3YTVjNTYxOTM0ZTA4ORQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAANAAAALQEAAAA1AAAAAAAAAAAfCwAAp/0DBE5hbWUkDwAACVJvb3RTY29wZZn9NQMAAAA7AAAALiv/NQQAAAAEAAAAA4L9AC0CAAAANQAAAAAAAAAAHwsBAIL9AwROYW1lJBMBAA1Gb3J3YXJkVGFyZ2V0mf01BAAAAA4AAAAHkv82JQAAAAPs/wAfEgIA7P8AC0VsZW1lbnROYW1lJBQCAA5EZWZlcnJlZFNvdXJjZZn9HwsDAOz/AARQYXRoJAoDAARUZXh0FP4ECAQDnP8ANQUAAAAEAAAALQMAAAA1AAAAAAAAAAAfCwQAnP8DBE5hbWUkEwQADURlZmVycmVkT3duZXKZ/TUFAAAAEwAAAAfb/zUGAAAABgAAAAOU/wA1BwAAAAgAAAAfEQUAlP8AClRhcmdldFR5cGUiBQCc/zYYAAAALlL/NQgAAAAKAAAAA5r/ACPt/3oC8v82GwAAAAQENQkAAAAJAAAACAfy/zULAAAABgAAAAOC/QA1DAAAAAgAAAAtBAAAADUAAAAAAAAAACQUAQAORGVmZXJyZWRTb3VyY2WZ/TUMAAAAEgAAACQNkv8HaW5pdGlhbJn9NioAAAAECAQ1DgAAAAUAAAAENQ8AAAADAAAAAg==";

    /// <summary>Hydrates the actual complex Template and Content records and generated connections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HydratesGenuineComplexPropertiesAndConnections()
    {
        var bytes = Convert.FromBase64String(FixtureBase64);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var page = Load(bytes);
        var owner = (ContentControl)page.Children[1];
        var source = (TextBlock)owner.Content!;

        await Assert.That(page.Children.Count).IsEqualTo(PageChildren);
        await Assert.That(source.Text).IsEqualTo("initial");
        await Assert.That(ReferenceEquals(source.Parent, owner)).IsTrue();
        await Assert.That(VisualTreeHelper.GetParent(source)).IsNull();
        await Assert.That(ReferenceEquals(page.Connections[RootConnection], page)).IsTrue();
        await Assert.That(ReferenceEquals(page.Connections[TargetConnection], page.Children[0])).IsTrue();
        await Assert.That(ReferenceEquals(page.Connections[OwnerConnection], owner)).IsTrue();
        await Assert.That(ReferenceEquals(page.Connections[SourceConnection], source)).IsTrue();
        await Assert.That(ReferenceEquals(page.FindName("RootScope"), page)).IsTrue();
        await Assert.That(ReferenceEquals(page.FindName("DeferredOwner"), owner)).IsTrue();
        await Assert.That(ReferenceEquals(page.FindName(SourceName), source)).IsTrue();
    }

    /// <summary>Attaches the genuine complex Binding after a later logical-content name registers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResolvesGenuineForwardElementNameBindingAndUpdates()
    {
        var page = LoadFixture();
        var target = (TextBlock)page.Children[0];
        var source = (TextBlock)((ContentControl)page.Children[1]).Content!;
        var binding = BindingOperations.GetBinding(target, TextBlock.TextProperty)!;

        await Assert.That(binding).IsNotNull();
        await Assert.That(binding.ElementName).IsEqualTo(SourceName);
        await Assert.That(binding.Path.Path).IsEqualTo("Text");
        await Assert.That(target.Text).IsEqualTo("initial");
        source.Text = "updated";
        await Assert.That(target.Text).IsEqualTo("updated");
        await Assert.That(VisualTreeHelper.GetParent(source)).IsNull();
    }

    /// <summary>Preserves the load-time registration key when the actual content changes its Name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesOriginalNameRegistrationBeforeLayout()
    {
        var page = LoadFixture();
        var source = (TextBlock)((ContentControl)page.Children[1]).Content!;
        source.Name = "RenamedAfterLoad";

        await Assert.That(ReferenceEquals(page.FindName(SourceName), source)).IsTrue();
        await Assert.That(page.FindName("RenamedAfterLoad")).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(source)).IsNull();
    }

    /// <summary>Retains a deferred template definition and applies its actual TemplateBinding at instantiation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefinesDeferredVisualTreeAndInstantiatesTemplateBinding()
    {
        var page = LoadFixture();
        var owner = (ContentControl)page.Children[1];
        var source = (TextBlock)owner.Content!;
        var template = owner.Template!;

        await Assert.That(template).IsNotNull();
        await Assert.That(template.TargetType).IsEqualTo(typeof(ContentControl));
        await Assert.That(template.VisualTree.Type).IsEqualTo(typeof(ContentPresenter));
        await Assert.That(VisualTreeHelper.GetChildrenCount(owner)).IsEqualTo(0);
        template.Seal();
        var first = template.LoadContent();
        var second = template.LoadContent();
        await Assert.That(first).IsTypeOf<ContentPresenter>();
        await Assert.That(second).IsTypeOf<ContentPresenter>();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(VisualTreeHelper.GetChildrenCount(owner)).IsEqualTo(0);
        await Assert.That(owner.ApplyTemplate()).IsTrue();
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(owner, 0);
        await Assert.That(ReferenceEquals(presenter.Content, source)).IsTrue();
        await Assert.That(BindingOperations.GetBinding(presenter, ContentPresenter.ContentProperty)).IsNull();
        await Assert.That(presenter.ReadLocalValue(ContentPresenter.ContentProperty)).IsEqualTo(System.Windows.DependencyProperty.UnsetValue);
        owner.Content = "replacement content";
        await Assert.That(presenter.Content).IsEqualTo("replacement content");
    }

    /// <summary>Rejects a missing closure at each genuine complex property nesting level.</summary>
    /// <param name="offset">The genuine property-end record to remove.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingPropertyEnd)]
    [Arguments(TemplatePropertyEnd)]
    [Arguments(ContentPropertyEnd)]
    public async Task RejectsMissingComplexPropertyClosure(int offset)
    {
        var bytes = Convert.FromBase64String(FixtureBase64);
        await Assert.That(() => Load([.. bytes[..offset], .. bytes[(offset + 1)..]])).Throws<InvalidDataException>();
    }

    /// <summary>Rejects element or document closure while a genuine complex property frame is still open.</summary>
    /// <param name="record">The incorrect closing record.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ElementEndRecord)]
    [Arguments(DocumentEndRecord)]
    public async Task RejectsWrongClosureInsideComplexProperty(byte record)
    {
        var bytes = Convert.FromBase64String(FixtureBase64);
        bytes[BindingPropertyEnd] = record;
        await Assert.That(() => Load(bytes)).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a property frame whose genuine Binding child was removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsEmptyComplexProperty()
    {
        var bytes = Convert.FromBase64String(FixtureBase64);
        await Assert.That(() => Load([.. bytes[..BindingStart], .. bytes[BindingEnd..]])).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a second scalar value using genuine Binding element start and end records.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsMultipleComplexPropertyValues()
    {
        var bytes = Convert.FromBase64String(FixtureBase64);
        await Assert.That(() => Load(
            [.. bytes[..BindingEnd], .. bytes[BindingStart..BindingStartEnd], .. bytes[(BindingEnd - 1)..BindingEnd], .. bytes[BindingEnd..]]))
            .Throws<InvalidDataException>();
    }

    /// <summary>Rejects a partial fixed-size property identifier at the stream boundary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsTruncatedComplexPropertyIdentifier()
    {
        var bytes = Convert.FromBase64String(FixtureBase64);
        await Assert.That(() => Load(bytes[..(BindingPropertyIdentifier + 1)])).Throws<EndOfStreamException>();
    }

    /// <summary>Reports an unsupported extension argument flag instead of silently ignoring it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsUnsupportedTemplateBindingArgumentFlag()
    {
        var bytes = Convert.FromBase64String(FixtureBase64);
        bytes[TemplateBindingExtensionHighByte] |= TypeArgumentFlag;
        await Assert.That(() => Load(bytes)).Throws<NotSupportedException>();
    }

    /// <summary>Reports an unsupported deferred connector without dispatching it to the loaded Page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsDeferredTemplateConnectionWithoutCallingPageConnector()
    {
        var bytes = Convert.FromBase64String(FixtureBase64);
        var root = new PageRoot();
        await using var stream = new MemoryStream(
            [.. bytes[..PresenterElementEnd], .. bytes[SourceConnectionStart..SourceConnectionEnd], .. bytes[PresenterElementEnd..]]);

        await Assert.That(() => new BamlComponentLoader().Load(root, stream)).Throws<NotSupportedException>();
        await Assert.That(root.Connections.ContainsKey(SourceConnection)).IsFalse();
    }

    /// <summary>Loads a fresh copy of the frozen genuine Page stream.</summary>
    /// <returns>The hydrated existing root.</returns>
    private static PageRoot LoadFixture() => Load(Convert.FromBase64String(FixtureBase64));

    /// <summary>Loads a supplied stream into an existing connector without synthetic success records.</summary>
    /// <param name="bytes">The genuine stream or its malformed mutation.</param>
    /// <returns>The hydrated existing root.</returns>
    private static PageRoot Load(byte[] bytes)
    {
        var root = new PageRoot();
        using var stream = new MemoryStream(bytes);
        new BamlComponentLoader().Load(root, stream);
        return root;
    }

    /// <summary>Records the same generated connection identifiers without recompiling the Page actor.</summary>
    private sealed class PageRoot : StackPanel, IComponentConnector
    {
        /// <summary>Gets each actual ConnectionId target encountered by the loader.</summary>
        internal Dictionary<int, object> Connections { get; } = [];

        /// <inheritdoc/>
        public void InitializeComponent()
        {
        }

        /// <inheritdoc/>
        public void Connect(int connectionId, object target) => Connections.Add(connectionId, target);
    }
}
