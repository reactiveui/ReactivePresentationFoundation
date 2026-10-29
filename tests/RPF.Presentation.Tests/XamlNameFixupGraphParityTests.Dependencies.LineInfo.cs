// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks saved runtime coordinates independently from callback-updated context.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The source line supplied by the pending Add callback.</summary>
    private const int CallbackLine = 99;

    /// <summary>The source column supplied by the pending Add callback.</summary>
    private const int CallbackColumn = 8;

    /// <summary>Pending Add protects its own location while preserving callback line updates.</summary>
    /// <param name="throwAdd">Whether Add itself fails instead of the subsequent root EndInit.</param>
    /// <returns>The assertion task.</returns>
    /// <remarks>WPF ExecutePendingAdds temporarily assigns Runtime.LineInfo, not context line fields.</remarks>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PendingAddLineOverridePreservesCallbackContextUpdate(bool throwAdd)
    {
        var root = new DependencyLineRoot();
        var names = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
        });
        try
        {
            WritePendingLineInfoCollection(writer);
            var type = writer.SchemaContext.GetXamlType(typeof(DependencyLineRoot));
            root.Items.OnAdd = () =>
            {
                writer.SetLineInfo(CallbackLine, CallbackColumn);
                if (!throwAdd)
                {
                    return;
                }

                throw new InvalidOperationException("pending Add callback");
            };
            writer.WriteStartMember(type.GetMember(nameof(DependencyLineRoot.Trigger)));
            writer.WriteStartObject(XamlLanguage.Object);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(RequestedName);
            writer.WriteEndMember();
            writer.SetLineInfo(DeferredRootLine, DeferredRootColumn);
            if (throwAdd)
            {
                var addError = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(addError!.LineNumber).IsEqualTo(DeferredCollectionLine);
                await Assert.That(addError.LinePosition).IsEqualTo(DeferredCollectionColumn);
                await Assert.That(root.EndCalls).IsEqualTo(0);
                return;
            }

            writer.WriteEndObject();
            writer.WriteEndMember();
            var rootError = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(rootError!.LineNumber).IsEqualTo(CallbackLine);
            await Assert.That(rootError.LinePosition).IsEqualTo(CallbackColumn);
            await Assert.That(rootError.InnerException!.Message).IsEqualTo("root EndInit callback");
            await Assert.That(root.EndCalls).IsEqualTo(1);
            await Assert.That(root.Items.Count).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the collection retaining the pending Add source coordinates.</summary>
    /// <param name="writer">The active writer.</param>
    private static void WritePendingLineInfoCollection(XamlObjectWriter writer)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(DependencyLineRoot));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(DependencyLineRoot.Items)));
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
        writer.SetLineInfo(DeferredCollectionLine, DeferredCollectionColumn);
        WriteCollectionReference(writer, RequestedName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Composes a pending collection with a later failing initialization callback.</summary>
    public sealed class DependencyLineRoot : ISupportInitialize
    {
        /// <summary>Gets the collection whose Add changes the live line information.</summary>
        public PendingReentryCollection Items { get; } = new();

        /// <summary>Gets or sets an ordinary object that triggers name resolution.</summary>
        public object? Trigger { get; set; }

        /// <summary>Gets the number of root initialization completion attempts.</summary>
        public int EndCalls { get; private set; }

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit()
        {
            EndCalls++;
            throw new InvalidOperationException("root EndInit callback");
        }
    }
}
