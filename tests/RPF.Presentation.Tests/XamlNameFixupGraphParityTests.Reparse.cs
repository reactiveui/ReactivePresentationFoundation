// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the final reparse context against pinned WPF source.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The initial extension evaluation and the final reparse.</summary>
    private const int ReparseCalls = 2;

    /// <summary>Final reparses retain the abandoned scope and cannot request further fixup tokens.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FinalReparseAfterClearUsesCapturedScopeAndDisablesTokens()
    {
        using var writer = new XamlObjectWriter(new());
        var state = new ReparseState();
        var abandoned = StartReparseRoot(writer, state);
        writer.Clear();
        WriteNamedRoot(writer);
        writer.WriteEndObject();
        await Assert.That(state.Calls).IsEqualTo(ReparseCalls);
        await Assert.That(state.Available).IsFalse();
        await Assert.That(state.Token).IsNull();
        await Assert.That(state.NullDirectToken).IsNull();
        await Assert.That(state.NullNonDirectToken).IsNull();
        await Assert.That(state.Root).IsSameReferenceAs(abandoned);
        await Assert.That(abandoned.Value).IsSameReferenceAs(state);
    }

    /// <summary>Starts a named root with a non-direct reference to an absent name.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="state">The observations shared with the extension.</param>
    /// <returns>The incomplete named root.</returns>
    private static FixupRoot StartReparseRoot(XamlObjectWriter writer, ReparseState state)
    {
        var rootType = writer.SchemaContext.GetXamlType(typeof(FixupRoot));
        var extensionType = writer.SchemaContext.GetXamlType(typeof(ReparseExtension));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(nameof(FixupRoot));
        writer.WriteEndMember();
        var root = (FixupRoot)writer.RootNameScope.FindName(nameof(FixupRoot))!;
        writer.WriteStartMember(rootType.GetMember(nameof(FixupRoot.Value)));
        writer.WriteStartObject(extensionType);
        writer.WriteStartMember(extensionType.GetMember(nameof(ReparseExtension.State)));
        writer.WriteValue(state);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        return root;
    }

    /// <summary>Retains observations without static shared state.</summary>
    public sealed class ReparseState
    {
        /// <summary>Gets or sets the number of extension evaluations.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the final availability observation.</summary>
        public bool Available { get; set; }

        /// <summary>Gets or sets the final token request result.</summary>
        public object? Token { get; set; }

        /// <summary>Gets or sets the final direct token request with null names.</summary>
        public object? NullDirectToken { get; set; } = new();

        /// <summary>Gets or sets the final non-direct token request with null names.</summary>
        public object? NullNonDirectToken { get; set; } = new();

        /// <summary>Gets or sets the root resolved during the final evaluation.</summary>
        public object? Root { get; set; }
    }

    /// <summary>Requests a reparse once, then observes the final name-resolution context.</summary>
    public sealed class ReparseExtension : MarkupExtension
    {
        /// <summary>Gets or sets the observations owned by the current test.</summary>
        public ReparseState? State { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var resolver = (IXamlNameResolver)serviceProvider.GetService(typeof(IXamlNameResolver))!;
            var state = State!;
            state.Calls++;
            if (state.Calls == 1)
            {
                return resolver.GetFixupToken([RequestedName], false);
            }

            state.Available = resolver.IsFixupTokenAvailable;
            state.Token = resolver.GetFixupToken([RequestedName], false);
            state.NullDirectToken = resolver.GetFixupToken(null!, true);
            state.NullNonDirectToken = resolver.GetFixupToken(null!, false);
            state.Root = resolver.Resolve(nameof(FixupRoot));
            return state;
        }
    }
}
