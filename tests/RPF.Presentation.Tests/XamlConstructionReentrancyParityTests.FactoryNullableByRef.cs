// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks nullable reference slots in authorized private factory delegates.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.LoadArguments, Emit_CastTo and UnloadArguments
/// at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// Nullable locals accept null or the underlying box through unbox.any, with original-array
/// copyback only after a normal return. These are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The number of arguments supplied to the nullable reference factory.</summary>
    private const int NullableByRefFactoryArgumentCount = 2;

    /// <summary>The non-default nullable reference value.</summary>
    private const int NullableByRefFactoryNumber = 149;

    /// <summary>Nullable reference changes copy back only after successful factory invocation.</summary>
    /// <param name="hasValue">Whether the original slot contains an underlying integer box.</param>
    /// <param name="throwFromBody">Whether the callback throws after changing its local.</param>
    /// <param name="outParameter">Whether to use an out parameter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(true, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, true, false)]
    [Arguments(false, false, true)]
    [Arguments(true, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, true, true)]
    public async Task ElevatedPrivateFactoryCopiesBackNullableReferenceSlotsOnlyOnSuccess(bool hasValue, bool throwFromBody, bool outParameter)
    {
        using var writer = await CreateNullableByRefFactoryWriter();
        try
        {
            object? original = hasValue ? NullableByRefFactoryNumber : null;
            var state = new NullableByRefFactoryState
            {
                ThrowFromBody = throwFromBody,
                Replacement = hasValue ? null : NullableByRefFactoryNumber,
            };
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(NullableByRefFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(outParameter ? nameof(NullableByRefFactoryRoot.CreateOut) : nameof(NullableByRefFactoryRoot.Create));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(original);
            writer.WriteValue(state);
            writer.WriteEndMember();
            var arguments = await CaptureByRefFactoryArguments(writer);
            await Assert.That(arguments.Length).IsEqualTo(NullableByRefFactoryArgumentCount);
            await Assert.That(arguments[0]).IsSameReferenceAs(original);
            await Assert.That(arguments[1]).IsSameReferenceAs(state);
            if (throwFromBody)
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
                await Assert.That(arguments[0]).IsSameReferenceAs(original);
            }
            else
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<NullableByRefFactoryRoot>();
                await Assert.That(arguments[0]).IsEqualTo((object?)state.Replacement);
            }

            await Assert.That(state.Calls).IsEqualTo(1);
            if (!outParameter)
            {
                await Assert.That(state.Original).IsEqualTo(hasValue ? NullableByRefFactoryNumber : (int?)null);
            }

            await Assert.That(state.Changed).IsEqualTo(state.Replacement);
            await Assert.That(arguments[1]).IsSameReferenceAs(state);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a writer authorized to invoke the private nullable factories.</summary>
    /// <returns>The authorized writer.</returns>
    private static async Task<XamlObjectWriter> CreateNullableByRefFactoryWriter()
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var grant = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(grant).IsNotNull();
        property.SetValue(settings, grant!.Invoke(null, [typeof(NullableByRefFactoryRoot)]));
        return new(new(), settings);
    }

    /// <summary>Provides nullable ref and out locals behind incompatible public candidates.</summary>
    public sealed class NullableByRefFactoryRoot
    {
        /// <summary>The error raised if an incompatible public candidate runs.</summary>
        private const string IncompatiblePublicCandidateMessage = "Incompatible public candidate must not run.";

        /// <summary>Initializes a new instance of the <see cref="NullableByRefFactoryRoot"/> class.</summary>
        private NullableByRefFactoryRoot()
        {
        }

        /// <summary>Preserves the nullable reference factory signature.</summary>
        /// <param name="number">The nullable reference local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private delegate NullableByRefFactoryRoot RefFactory(ref int? number, NullableByRefFactoryState state);

        /// <summary>Preserves the nullable output factory signature.</summary>
        /// <param name="number">The nullable output local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private delegate NullableByRefFactoryRoot OutFactory(out int? number, NullableByRefFactoryState state);

        /// <summary>Forces fallback to the authorized private reference overload.</summary>
        /// <returns>The incompatible public candidate never returns.</returns>
        public static NullableByRefFactoryRoot Create()
        {
            _ = (RefFactory)Create;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Forces fallback to the authorized private output overload.</summary>
        /// <returns>The incompatible public candidate never returns.</returns>
        public static NullableByRefFactoryRoot CreateOut()
        {
            _ = (OutFactory)CreateOut;
            throw new InvalidOperationException(IncompatiblePublicCandidateMessage);
        }

        /// <summary>Changes the nullable local before returning or throwing.</summary>
        /// <param name="number">The nullable reference local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private static NullableByRefFactoryRoot Create(ref int? number, NullableByRefFactoryState state)
        {
            state.Original = number;
            number = state.Replacement;
            return Finish(number, state);
        }

        /// <summary>Assigns the nullable local before returning or throwing.</summary>
        /// <param name="number">The nullable output local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private static NullableByRefFactoryRoot CreateOut(out int? number, NullableByRefFactoryState state)
        {
            number = state.Replacement;
            return Finish(number, state);
        }

        /// <summary>Records assignment before optionally throwing the exact known failure.</summary>
        /// <param name="number">The assigned local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private static NullableByRefFactoryRoot Finish(int? number, NullableByRefFactoryState state)
        {
            state.Calls++;
            state.Changed = number;
            if (state.ThrowFromBody)
            {
                throw state.Failure;
            }

            return new();
        }
    }

    /// <summary>Isolates nullable callback observations for every case.</summary>
    public sealed class NullableByRefFactoryState
    {
        /// <summary>Gets the exact callback failure.</summary>
        public InvalidOperationException Failure { get; } = new("nullable reference factory body");

        /// <summary>Gets or sets whether to fail after assigning the local.</summary>
        public bool ThrowFromBody { get; set; }

        /// <summary>Gets or sets the value assigned to the local.</summary>
        public int? Replacement { get; set; }

        /// <summary>Gets or sets the number of body calls.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the original nullable reference value.</summary>
        public int? Original { get; set; }

        /// <summary>Gets or sets the changed nullable value.</summary>
        public int? Changed { get; set; }
    }
}
