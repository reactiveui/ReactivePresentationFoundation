// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks original-array copyback from elevated factory reference slots.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.CreateFactoryDelegate, LoadArguments and
/// UnloadArguments at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// Reference slots use locals and copy back only after a normal factory return.
/// This white-box regression reflects the private RPF frame solely to observe its
/// original argument array. It is not a native WPF runtime receipt.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The number of arguments supplied to the reference factory.</summary>
    private const int ByRefFactoryArgumentCount = 3;

    /// <summary>The integer supplied to the reference factory.</summary>
    private const int OriginalByRefFactoryNumber = 7;

    /// <summary>The integer written back by the reference factory.</summary>
    private const int ChangedByRefFactoryNumber = 41;

    /// <summary>Copies both reference locals back only when the callback returns normally.</summary>
    /// <param name="throwFromBody">Whether to throw after changing both locals.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedPrivateFactoryCopiesBackReferenceSlotsOnlyOnSuccess(bool throwFromBody)
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var grant = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(grant).IsNotNull();
        property.SetValue(settings, grant!.Invoke(null, [typeof(ByRefFactoryRoot)]));
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var original = new object();
            var state = new ByRefFactoryState { ThrowFromBody = throwFromBody };
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ByRefFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(nameof(ByRefFactoryRoot.Create));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(OriginalByRefFactoryNumber);
            writer.WriteValue(original);
            writer.WriteValue(state);
            writer.WriteEndMember();
            var arguments = await CaptureByRefFactoryArguments(writer);
            await Assert.That(arguments.Length).IsEqualTo(ByRefFactoryArgumentCount);
            await Assert.That(arguments[0]).IsEqualTo(OriginalByRefFactoryNumber);
            await Assert.That(arguments[1]).IsSameReferenceAs(original);
            if (throwFromBody)
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
                await Assert.That(writer.Result).IsNull();
            }
            else
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<ByRefFactoryRoot>();
            }

            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(state.OriginalNumber).IsEqualTo(OriginalByRefFactoryNumber);
            await Assert.That(state.OriginalReference).IsSameReferenceAs(original);
            await Assert.That(state.ChangedNumber).IsEqualTo(ChangedByRefFactoryNumber);
            await Assert.That(state.ChangedReference).IsSameReferenceAs(state.Replacement);
            await Assert.That(arguments[0]).IsEqualTo(throwFromBody ? OriginalByRefFactoryNumber : ChangedByRefFactoryNumber);
            await Assert.That(arguments[1]).IsSameReferenceAs(throwFromBody ? original : state.Replacement);
            await Assert.That(arguments[2]).IsSameReferenceAs(state);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Captures the original frame array before successful construction clears it.</summary>
    /// <param name="writer">The writer after its argument directive completes.</param>
    /// <returns>The original argument array.</returns>
    private static async Task<object?[]> CaptureByRefFactoryArguments(XamlObjectWriter writer)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var current = typeof(XamlObjectWriter).GetProperty("Current", flags);
        await Assert.That(current).IsNotNull();
        var frame = current!.GetValue(writer);
        await Assert.That(frame).IsNotNull();
        var field = frame!.GetType().GetField("ConstructorArguments", flags);
        await Assert.That(field).IsNotNull();
        var arguments = field!.GetValue(frame);
        await Assert.That(arguments).IsTypeOf<object[]>();
        return (object?[])arguments!;
    }

    /// <summary>Provides a private reference factory behind an incompatible public candidate.</summary>
    public sealed class ByRefFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ByRefFactoryRoot"/> class.</summary>
        private ByRefFactoryRoot()
        {
        }

        /// <summary>Preserves the private signature for schema reflection.</summary>
        /// <param name="number">The integer reference local.</param>
        /// <param name="reference">The object reference local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A newly constructed root.</returns>
        private delegate ByRefFactoryRoot Factory(ref int number, ref object reference, ByRefFactoryState state);

        /// <summary>Forces the transparent path to retry authorized private binding.</summary>
        /// <returns>The public candidate never returns.</returns>
        public static ByRefFactoryRoot Create()
        {
            _ = (Factory)Create;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Changes both locals before returning or throwing the known failure.</summary>
        /// <param name="number">The integer reference local.</param>
        /// <param name="reference">The object reference local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A newly constructed root.</returns>
        private static ByRefFactoryRoot Create(ref int number, ref object reference, ByRefFactoryState state)
        {
            state.Calls++;
            state.OriginalNumber = number;
            state.OriginalReference = reference;
            number = ChangedByRefFactoryNumber;
            reference = state.Replacement;
            state.ChangedNumber = number;
            state.ChangedReference = reference;
            if (state.ThrowFromBody)
            {
                throw state.Failure;
            }

            return new();
        }
    }

    /// <summary>Isolates callback observations without shared state between cases.</summary>
    public sealed class ByRefFactoryState
    {
        /// <summary>Gets the replacement reference.</summary>
        public object Replacement { get; } = new();

        /// <summary>Gets the exact callback failure.</summary>
        public InvalidOperationException Failure { get; } = new("reference factory body");

        /// <summary>Gets or sets whether mutation is followed by failure.</summary>
        public bool ThrowFromBody { get; set; }

        /// <summary>Gets or sets the callback entry count.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the original integer.</summary>
        public int OriginalNumber { get; set; }

        /// <summary>Gets or sets the original reference.</summary>
        public object? OriginalReference { get; set; }

        /// <summary>Gets or sets the changed integer.</summary>
        public int ChangedNumber { get; set; }

        /// <summary>Gets or sets the changed reference.</summary>
        public object? ChangedReference { get; set; }
    }
}
