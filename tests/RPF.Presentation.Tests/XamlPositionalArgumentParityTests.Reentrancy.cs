// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks native constructor-argument unpacking after a nested extension clears the context.</summary>
public sealed partial class XamlPositionalArgumentParityTests
{
    /// <summary>Argument unpacking retains the declared type but rereads live constructor arguments after Clear.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorArgumentExtensionClearDiscardsOriginalArgumentArray()
    {
        using var writer = new XamlObjectWriter(new());
        var argument = new ClearingExtension(writer);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(IntegerExtension)));
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(argument);
        writer.WriteEndMember();
        await Assert.That(argument.Calls).IsEqualTo(0);

        // Logic_CreateAndAssignToParentStart rereads CurrentCtorArgs after the callback.
        // IntegerExtension has no parameterless constructor for the fresh context.
        await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        await Assert.That(argument.Calls).IsEqualTo(1);
        writer.Clear();
    }

    /// <summary>Clears the writer when evaluated during constructor argument unpacking.</summary>
    /// <param name="writer">The writer whose live context is replaced.</param>
    public sealed class ClearingExtension(XamlObjectWriter writer) : MarkupExtension
    {
        /// <summary>Gets the number of constructor argument evaluations.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            Calls++;
            writer.Clear();
            return ExpectedValue;
        }
    }
}
