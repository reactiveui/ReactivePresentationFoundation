// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks elevated factories against WPF's original-argument invocation.</summary>
/// <remarks>
/// Source-derived from ClrObjectRuntime.GetFactoryMethod and DynamicMethodRuntime.LoadArguments
/// at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d; not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The selected optional default does not replace the original empty array.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedOptionalFactoryWithMissingArgumentReadsOriginalEmptyArray()
    {
        using var writer = await CreateExpandedArgumentWriter(typeof(ExpandedOptionalFactoryRoot), grant: true);
        try
        {
            StartExpandedArgumentFactory(writer, typeof(ExpandedOptionalFactoryRoot), nameof(ExpandedOptionalFactoryRoot.Create), []);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<IndexOutOfRangeException>();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>The selected params factory reads its first original slot and ignores surplus slots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedParamsFactoryWithExcessArgumentsUsesOriginalArraySlot()
    {
        using var writer = await CreateExpandedArgumentWriter(typeof(ExpandedParamsFactoryRoot), grant: true);
        try
        {
            object[] actualArray = [new object()];
            var ignored = new object();
            StartExpandedArgumentFactory(writer, typeof(ExpandedParamsFactoryRoot), nameof(ExpandedParamsFactoryRoot.Create), [actualArray, ignored]);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<ExpandedParamsFactoryRoot>();
            await Assert.That(((ExpandedParamsFactoryRoot)writer.Result!).Values).IsSameReferenceAs(actualArray);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>The selected params factory does not receive the binder's expanded scalar array.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedParamsFactoryWithExcessScalarArgumentsFailsOriginalCast()
    {
        using var writer = await CreateExpandedArgumentWriter(typeof(ExpandedParamsFactoryRoot), grant: true);
        try
        {
            StartExpandedArgumentFactory(writer, typeof(ExpandedParamsFactoryRoot), nameof(ExpandedParamsFactoryRoot.Create), ["first", "second"]);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Inapplicable public candidates cannot reach the private overload without a grant.</summary>
    /// <param name="useParams">Whether to exercise the surplus params case.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExpandedFactoryArgumentsRequireAccessForPrivateFallback(bool useParams)
    {
        var type = useParams ? typeof(ExpandedParamsFactoryRoot) : typeof(ExpandedOptionalFactoryRoot);
        using var writer = await CreateExpandedArgumentWriter(type, grant: false);
        try
        {
            object?[] arguments = useParams ? [new object[] { new object() }, new object()] : [];
            StartExpandedArgumentFactory(writer, type, "Create", arguments);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MissingMethodException>();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a writer with an optional exact private-type access grant.</summary>
    /// <param name="type">The factory owner.</param>
    /// <param name="grant">Whether to grant private access.</param>
    /// <returns>The configured writer.</returns>
    private static async Task<XamlObjectWriter> CreateExpandedArgumentWriter(Type type, bool grant)
    {
        var settings = new XamlObjectWriterSettings();
        if (grant)
        {
            var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
            await Assert.That(property).IsNotNull();
            var method = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
            await Assert.That(method).IsNotNull();
            var permission = method!.Invoke(null, [type]);
            await Assert.That(permission).IsNotNull();
            property.SetValue(settings, permission);
        }

        return new(new(), settings);
    }

    /// <summary>Writes the factory and explicit argument directives.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="type">The factory owner.</param>
    /// <param name="method">The factory name.</param>
    /// <param name="arguments">Original argument slots.</param>
    private static void StartExpandedArgumentFactory(XamlObjectWriter writer, Type type, string method, object?[] arguments)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(type));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        foreach (var argument in arguments)
        {
            writer.WriteValue(argument);
        }

        writer.WriteEndMember();
    }

    /// <summary>Provides an optional private factory and an inapplicable public candidate.</summary>
    public sealed class ExpandedOptionalFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ExpandedOptionalFactoryRoot"/> class.</summary>
        /// <param name="value">The factory value.</param>
        private ExpandedOptionalFactoryRoot(string value) => Value = value;

        /// <summary>Gets the supplied factory value.</summary>
        public string Value { get; }

        /// <summary>Prevents the public candidate from matching the empty call.</summary>
        /// <param name="value">The required public argument.</param>
        /// <returns>A new root.</returns>
        public static ExpandedOptionalFactoryRoot Create(int value)
        {
            _ = value;
            _ = (Func<string, ExpandedOptionalFactoryRoot>)Create;
            return new("public");
        }

        /// <summary>Supplies a default that binding records only in its replacement array.</summary>
        /// <param name="value">The optional argument.</param>
        /// <returns>A new root.</returns>
        private static ExpandedOptionalFactoryRoot Create(string value = "default")
        {
            return new(value);
        }
    }

    /// <summary>Provides a private params factory behind an inapplicable public candidate.</summary>
    public sealed class ExpandedParamsFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ExpandedParamsFactoryRoot"/> class.</summary>
        /// <param name="values">The actual array supplied to the factory.</param>
        private ExpandedParamsFactoryRoot(object[] values) => Values = values;

        /// <summary>Gets the array received by the factory.</summary>
        public object[] Values { get; }

        /// <summary>Provides an inapplicable public candidate.</summary>
        /// <returns>A new root.</returns>
        public static ExpandedParamsFactoryRoot Create()
        {
            _ = (Func<object[], ExpandedParamsFactoryRoot>)Create;
            return new([]);
        }

        /// <summary>Stores the original argument array.</summary>
        /// <param name="values">The actual array argument.</param>
        /// <returns>A new root.</returns>
        private static ExpandedParamsFactoryRoot Create(params object[] values) => new(values);
    }
}

/// <summary>Checks validation and reference writeback when factory binding changes argument count.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>A surplus params call copies a reference slot back only after the factory returns.</summary>
    /// <param name="throwFromBody">Whether the factory throws after changing its reference local.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedExpandedFactoryCopiesReferenceBackOnlyOnSuccess(bool throwFromBody)
    {
        using var writer = await CreateExpandedArgumentWriter(typeof(ExpandedByRefFactoryRoot), grant: true);
        try
        {
            var original = new object();
            var state = new ExpandedByRefFactoryState { ThrowFromBody = throwFromBody };
            object[] consumedArray = [state];
            var ignored = new object();
            StartExpandedArgumentFactory(writer, typeof(ExpandedByRefFactoryRoot), nameof(ExpandedByRefFactoryRoot.Create), [original, consumedArray, ignored]);
            var arguments = await CaptureByRefFactoryArguments(writer);
            if (throwFromBody)
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
                await Assert.That(writer.Result).IsNull();
            }
            else
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<ExpandedByRefFactoryRoot>();
                await Assert.That(((ExpandedByRefFactoryRoot)writer.Result!).Reference).IsSameReferenceAs(state.Replacement);
            }

            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(state.Original).IsSameReferenceAs(original);
            await Assert.That(arguments[0]).IsSameReferenceAs(throwFromBody ? original : state.Replacement);
            await Assert.That(arguments[1]).IsSameReferenceAs(consumedArray);
            await Assert.That(arguments[2]).IsSameReferenceAs(ignored);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A failed earlier unbox takes precedence over a later absent params slot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedExpandedFactoryValidatesEarlierSlotBeforeMissingParamsSlot()
    {
        using var writer = await CreateExpandedArgumentWriter(typeof(ExpandedOrderedFailureFactoryRoot), grant: true);
        try
        {
            StartExpandedArgumentFactory(writer, typeof(ExpandedOrderedFailureFactoryRoot), nameof(ExpandedOrderedFailureFactoryRoot.Create), [1]);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Observes the reference local and controls the factory's return.</summary>
    public sealed class ExpandedByRefFactoryState
    {
        /// <summary>Gets the replacement reference.</summary>
        public object Replacement { get; } = new();

        /// <summary>Gets the exception thrown when requested.</summary>
        public InvalidOperationException Failure { get; } = new("expanded reference factory body");

        /// <summary>Gets or sets whether the body throws after mutation.</summary>
        public bool ThrowFromBody { get; set; }

        /// <summary>Gets or sets the body entry count.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the original reference.</summary>
        public object? Original { get; set; }
    }

    /// <summary>Provides a private reference factory with a trailing params array.</summary>
    public sealed class ExpandedByRefFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ExpandedByRefFactoryRoot"/> class.</summary>
        /// <param name="reference">The updated reference.</param>
        private ExpandedByRefFactoryRoot(object reference) => Reference = reference;

        /// <summary>Preserves the private reference factory for schema reflection.</summary>
        /// <param name="reference">The reference local to update.</param>
        /// <param name="values">The supplied params array.</param>
        /// <returns>A new root.</returns>
        private delegate ExpandedByRefFactoryRoot Factory(ref object reference, object[] values);

        /// <summary>Gets the factory reference.</summary>
        public object Reference { get; }

        /// <summary>Provides an inapplicable public candidate and roots the private factory.</summary>
        /// <returns>A new root.</returns>
        public static ExpandedByRefFactoryRoot Create()
        {
            _ = (Factory)Create;
            return new(new());
        }

        /// <summary>Changes the reference local and optionally throws.</summary>
        /// <param name="reference">The reference local to update.</param>
        /// <param name="values">The array containing the observation state.</param>
        /// <returns>A new root.</returns>
        private static ExpandedByRefFactoryRoot Create(ref object reference, params object[] values)
        {
            var state = (ExpandedByRefFactoryState)values[0];
            state.Calls++;
            state.Original = reference;
            reference = state.Replacement;
            if (state.ThrowFromBody)
            {
                throw state.Failure;
            }

            return new(reference);
        }
    }

    /// <summary>Provides a binder-compatible numeric widening before an omitted params slot.</summary>
    public sealed class ExpandedOrderedFailureFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ExpandedOrderedFailureFactoryRoot"/> class.</summary>
        /// <param name="marker">The factory marker.</param>
        private ExpandedOrderedFailureFactoryRoot(string marker) => Marker = marker;

        /// <summary>Gets the selected factory marker.</summary>
        public string Marker { get; }

        /// <summary>Provides an inapplicable public candidate and roots the private factory.</summary>
        /// <returns>A new root.</returns>
        public static ExpandedOrderedFailureFactoryRoot Create()
        {
            _ = (Func<long, object[], ExpandedOrderedFailureFactoryRoot>)Create;
            return new("public");
        }

        /// <summary>Throws if argument validation incorrectly reaches the factory body.</summary>
        /// <param name="number">The numeric argument.</param>
        /// <param name="values">The params array.</param>
        /// <returns>Never returns.</returns>
        private static ExpandedOrderedFailureFactoryRoot Create(long number, params object[] values) =>
            throw new InvalidOperationException("Factory body should not be entered.");
    }
}
