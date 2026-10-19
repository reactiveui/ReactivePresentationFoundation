// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the complete WPF document-page completion contract.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1600", Justification = "Private focused-test helpers are described by their callers and surrounding assertions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Maintainability",
    "SST1442",
    Justification = "The bounded completion matrix intentionally covers error, cancellation, repetition, and both result getters together.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Small reflection inventories are clearer as exact queries and are not hot paths.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1208", Justification = "The focused assertion helper keeps its single exceptional path local.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Boundary values, member counts, and delegate arities are pinned contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Repeated delegate observation labels make the multicast ordering test explicit.")]
public sealed class GetPageCompletedEventArgsTests
{
    private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>Successful results preserve page, number, and state identities across boundary values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuccessfulResultsPreserveIdentityAndBoundaries()
    {
        var page = new DocumentPage(null!);
        var state = new object();
        foreach (var pageNumber in new[] { int.MinValue, -17, 0, 23, int.MaxValue })
        {
            var completion = new GetPageCompletedEventArgs(page, pageNumber, null!, false, state);
            await Assert.That(completion.DocumentPage).IsSameReferenceAs(page);
            await Assert.That(completion.PageNumber).IsEqualTo(pageNumber);
            await Assert.That(completion.DocumentPage).IsSameReferenceAs(page);
            await Assert.That(completion.PageNumber).IsEqualTo(pageNumber);
            await Assert.That(completion.UserState).IsSameReferenceAs(state);
            await Assert.That(completion.Error).IsNull();
            await Assert.That(completion.Cancelled).IsFalse();

            var nullCompletion = new GetPageCompletedEventArgs(null!, pageNumber, null!, false, null!);
            await Assert.That(nullCompletion.DocumentPage).IsNull();
            await Assert.That(nullCompletion.PageNumber).IsEqualTo(pageNumber);
            await Assert.That(nullCompletion.UserState).IsNull();
        }
    }

    /// <summary>Both result getters preserve the BCL error and cancellation gates on every read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResultGettersMatchBclCompletionMatrix()
    {
        foreach (var cancelled in new[] { false, true })
        {
            foreach (var error in new Exception?[] { null, new InvalidOperationException("marker"), new OperationCanceledException("marker-cancel") })
            {
                var state = new object();
                var completion = new GetPageCompletedEventArgs(DocumentPage.Missing, -9, error!, cancelled, state);
                var baseline = new CompletionProbe(error, cancelled, state);
                await Assert.That(completion.Error).IsSameReferenceAs(error);
                await Assert.That(completion.Cancelled).IsEqualTo(cancelled);
                await Assert.That(completion.UserState).IsSameReferenceAs(state);

                for (var repeat = 0; repeat < 2; repeat++)
                {
                    var expected = Capture(baseline.Check);
                    var pageFailure = Capture(() => _ = completion.DocumentPage);
                    var numberFailure = Capture(() => _ = completion.PageNumber);
                    await Assert.That(pageFailure?.GetType()).IsEqualTo(expected?.GetType());
                    await Assert.That(pageFailure?.Message).IsEqualTo(expected?.Message);
                    await Assert.That(numberFailure?.GetType()).IsEqualTo(expected?.GetType());
                    await Assert.That(numberFailure?.Message).IsEqualTo(expected?.Message);
                    if (error is not null)
                    {
                        await Assert.That(((TargetInvocationException)pageFailure!).InnerException).IsSameReferenceAs(error);
                        await Assert.That(((TargetInvocationException)numberFailure!).InnerException).IsSameReferenceAs(error);
                    }

                    if (expected is null)
                    {
                        await Assert.That(completion.DocumentPage).IsSameReferenceAs(DocumentPage.Missing);
                        await Assert.That(completion.PageNumber).IsEqualTo(-9);
                    }
                }
            }
        }
    }

    /// <summary>Separate instances own separate values, and the canonical class remains derivable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SeparateInstancesAndDerivedTypePreserveValues()
    {
        var firstPage = new DocumentPage(null!);
        var secondPage = new DocumentPage(null!);
        var firstState = new object();
        var secondState = new object();
        var first = new DerivedCompletion(firstPage, 17, firstState);
        var second = new GetPageCompletedEventArgs(secondPage, 29, null!, false, secondState);

        await Assert.That(first.DocumentPage).IsSameReferenceAs(firstPage);
        await Assert.That(first.PageNumber).IsEqualTo(17);
        await Assert.That(first.UserState).IsSameReferenceAs(firstState);
        await Assert.That(second.DocumentPage).IsSameReferenceAs(secondPage);
        await Assert.That(second.PageNumber).IsEqualTo(29);
        await Assert.That(second.UserState).IsSameReferenceAs(secondState);
    }

    /// <summary>The typed delegate preserves sender, payload identity, multicast order, and removal behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelegateTransportsValues()
    {
        var sender = new object();
        var completion = new GetPageCompletedEventArgs(null!, 3, null!, false, null!);
        var observations = new List<string>();
        object? observedSender = null;
        GetPageCompletedEventArgs? observedCompletion = null;
        GetPageCompletedEventHandler first = (actualSender, actualCompletion) =>
        {
            observedSender = actualSender;
            observedCompletion = actualCompletion;
            observations.Add("first");
        };
        GetPageCompletedEventHandler second = (_, _) => observations.Add("second");
        var combined = first + second;

        combined(sender, completion);
        await Assert.That(observedSender).IsSameReferenceAs(sender);
        await Assert.That(observedCompletion).IsSameReferenceAs(completion);
        await Assert.That(observations).IsEquivalentTo(["first", "second"], TUnit.Assertions.Enums.CollectionOrdering.Matching);

        observations.Clear();
        combined -= first;
        combined!(null!, null!);
        await Assert.That(observations).IsEquivalentTo(["second"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        first(null!, null!);
        await Assert.That(observedSender).IsNull();
        await Assert.That(observedCompletion).IsNull();
    }

    /// <summary>The complete declared carrier and delegate metadata matches the canonical WPF shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesExactDeclaredMetadata()
    {
        var type = typeof(GetPageCompletedEventArgs);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.BaseType).IsEqualTo(typeof(System.ComponentModel.AsyncCompletedEventArgs));
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(DeclaredMembers).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(DeclaredMembers).Length).IsEqualTo(0);

        var fields = type.GetFields(DeclaredMembers);
        await Assert.That(fields.Length).IsEqualTo(2);
        AssertField(fields, "_page", typeof(DocumentPage));
        AssertField(fields, "_pageNumber", typeof(int));

        var constructor = type.GetConstructors(DeclaredMembers).Single();
        await Assert.That(constructor.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(constructor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(constructor.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        await AssertParameters(
            constructor.GetParameters(),
            ("page", typeof(DocumentPage)),
            ("pageNumber", typeof(int)),
            ("error", typeof(Exception)),
            ("cancelled", typeof(bool)),
            ("userState", typeof(object)));

        var properties = type.GetProperties(DeclaredMembers);
        await Assert.That(properties.Length).IsEqualTo(2);
        await AssertProperty(properties, nameof(GetPageCompletedEventArgs.DocumentPage), typeof(DocumentPage));
        await AssertProperty(properties, nameof(GetPageCompletedEventArgs.PageNumber), typeof(int));
        await Assert.That(type.GetMethods(DeclaredMembers).Length).IsEqualTo(2);

        var handler = typeof(GetPageCompletedEventHandler);
        await Assert.That(handler.Assembly).IsSameReferenceAs(type.Assembly);
        await Assert.That(handler.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.Sealed);
        await Assert.That(handler.BaseType).IsEqualTo(typeof(MulticastDelegate));
        await Assert.That(handler.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(handler.GetFields(DeclaredMembers).Length).IsEqualTo(0);
        await Assert.That(handler.GetProperties(DeclaredMembers).Length).IsEqualTo(0);
        await Assert.That(handler.GetEvents(DeclaredMembers).Length).IsEqualTo(0);

        var handlerConstructor = handler.GetConstructors(DeclaredMembers).Single();
        await Assert.That(handlerConstructor.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(handlerConstructor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.Runtime);
        await AssertParameters(handlerConstructor.GetParameters(), ("object", typeof(object)), ("method", typeof(nint)));

        var methods = handler.GetMethods(DeclaredMembers);
        await Assert.That(methods.Length).IsEqualTo(3);
        await AssertDelegateMethod(methods, "Invoke", typeof(void), ("sender", typeof(object)), ("e", type));
        await AssertDelegateMethod(methods, "BeginInvoke", typeof(IAsyncResult), ("sender", typeof(object)), ("e", type), ("callback", typeof(AsyncCallback)), ("object", typeof(object)));
        await AssertDelegateMethod(methods, "EndInvoke", typeof(void), ("result", typeof(IAsyncResult)));
    }

    private static Exception? Capture(Action read)
    {
        try
        {
            read();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private static void AssertField(FieldInfo[] fields, string name, Type fieldType)
    {
        var field = fields.Single(value => value.Name == name);
        if (field.FieldType != fieldType || field.Attributes != (FieldAttributes.Private | FieldAttributes.InitOnly) || field.GetCustomAttributesData().Count != 0)
        {
            throw new InvalidOperationException($"Field {name} does not match the canonical contract.");
        }
    }

    private static async Task AssertProperty(PropertyInfo[] properties, string name, Type propertyType)
    {
        var property = properties.Single(value => value.Name == name);
        await Assert.That(property.PropertyType).IsEqualTo(propertyType);
        await Assert.That(property.Attributes).IsEqualTo(PropertyAttributes.None);
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
        var getter = property.GetMethod!;
        await Assert.That(getter.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName);
        await Assert.That(getter.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(getter.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
        await Assert.That(getter.GetParameters().Length).IsEqualTo(0);
        await Assert.That(getter.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(getter.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
    }

    private static async Task AssertDelegateMethod(MethodInfo[] methods, string name, Type returnType, params (string Name, Type Type)[] parameters)
    {
        var method = methods.Single(value => value.Name == name);
        await Assert.That(method.ReturnType).IsEqualTo(returnType);
        await Assert.That(method.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot);
        await Assert.That(method.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(method.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
        await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(method.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
        await AssertParameters(method.GetParameters(), parameters);
    }

    private static async Task AssertParameters(ParameterInfo[] actual, params (string Name, Type Type)[] expected)
    {
        await Assert.That(actual.Length).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(actual[index].Name).IsEqualTo(expected[index].Name);
            await Assert.That(actual[index].ParameterType).IsEqualTo(expected[index].Type);
            await Assert.That(actual[index].Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(actual[index].GetCustomAttributesData().Count).IsEqualTo(0);
        }
    }

    private sealed class CompletionProbe(Exception? error, bool cancelled, object state) : System.ComponentModel.AsyncCompletedEventArgs(error, cancelled, state)
    {
        internal void Check() => RaiseExceptionIfNecessary();
    }

    private sealed class DerivedCompletion(DocumentPage page, int pageNumber, object state) : GetPageCompletedEventArgs(page, pageNumber, null!, false, state);
}
