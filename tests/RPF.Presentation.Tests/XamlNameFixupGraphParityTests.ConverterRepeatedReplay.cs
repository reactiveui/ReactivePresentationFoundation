// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks repeated converter reparses against pinned WPF source.</summary>
/// <remarks>
/// Expectations derive from ServiceProviderContext.GetFixupToken and
/// XamlObjectWriter.ProcessNameFixup_Reparse at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d, without a native runtime receipt.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The first forward name requested by the converter.</summary>
    private const string RepeatedFirstName = "repeatFirst";

    /// <summary>The second forward name requested by the converter.</summary>
    private const string RepeatedSecondName = "repeatSecond";

    /// <summary>The namespace captured by the initial conversion context.</summary>
    private const string RepeatedNamespace = "urn:repeated-replay";

    /// <summary>The initial value node's line.</summary>
    private const int RepeatedValueLine = 41;

    /// <summary>The initial value node's position.</summary>
    private const int RepeatedValuePosition = 13;

    /// <summary>The first replay invocation count.</summary>
    private const int RepeatedFirstReplayCall = 2;

    /// <summary>The second replay invocation count.</summary>
    private const int RepeatedSecondReplayCall = 3;

    /// <summary>The parser line used for the first dependency.</summary>
    private const int RepeatedFirstDependencyLine = 70;

    /// <summary>The parser line used for the second dependency.</summary>
    private const int RepeatedSecondDependencyLine = 90;

    /// <summary>The parser position used for dependency nodes.</summary>
    private const int RepeatedDependencyPosition = 5;

    /// <summary>The parser line used for root completion.</summary>
    private const int RepeatedRootEndLine = 120;

    /// <summary>The parser position used for root completion.</summary>
    private const int RepeatedRootEndPosition = 7;

    /// <summary>Successive tokens retain their original input and saved conversion context.</summary>
    /// <param name="finishAtRoot">Whether the second dependency remains until final resolution.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedConverterReplayRetainsOriginalContext(bool finishAtRoot)
    {
        var root = new RepeatedReplayRoot();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            var input = StartRepeatedReplay(writer);
            await Assert.That(root.Observations.Count).IsEqualTo(1);
            await Assert.That(root.SetterCalls).IsEqualTo(0);

            var first = WriteRepeatedName(writer, nameof(RepeatedReplayRoot.First), RepeatedFirstName, RepeatedFirstDependencyLine);
            await Assert.That(root.Observations.Count).IsEqualTo(RepeatedFirstReplayCall);
            await Assert.That(root.SetterCalls).IsEqualTo(0);

            object? second = null;
            if (!finishAtRoot)
            {
                second = WriteRepeatedName(writer, nameof(RepeatedReplayRoot.Second), RepeatedSecondName, RepeatedSecondDependencyLine);
                await Assert.That(root.Observations.Count).IsEqualTo(RepeatedSecondReplayCall);
                await Assert.That(root.SetterCalls).IsEqualTo(1);
            }

            writer.SetLineInfo(RepeatedRootEndLine, RepeatedRootEndPosition);
            writer.WriteEndObject();
            await Assert.That(root.Observations.Count).IsEqualTo(RepeatedSecondReplayCall);
            await Assert.That(root.SetterCalls).IsEqualTo(1);
            await Assert.That(root.Value!.First).IsSameReferenceAs(first);
            await Assert.That(root.Value.Second).IsSameReferenceAs(second);

            var property = typeof(RepeatedReplayRoot).GetProperty(nameof(RepeatedReplayRoot.Value));
            foreach (var observation in root.Observations)
            {
                await Assert.That(observation.Input).IsSameReferenceAs(input);
                await Assert.That(observation.Target).IsSameReferenceAs(root);
                await Assert.That(observation.Property).IsEqualTo(property);
                await Assert.That(observation.Root).IsSameReferenceAs(root);
                await Assert.That(observation.Namespace).IsEqualTo(RepeatedNamespace);
            }

            await Assert.That(root.Observations[0].First).IsNull();
            await Assert.That(root.Observations[1].First).IsSameReferenceAs(first);
            await Assert.That(root.Observations[2].First).IsSameReferenceAs(first);
            await Assert.That(root.Observations[2].Second).IsSameReferenceAs(second);
            await Assert.That(root.Observations[0].Available).IsTrue();
            await Assert.That(root.Observations[1].Available).IsTrue();
            await Assert.That(root.Observations[2].Available).IsEqualTo(!finishAtRoot);
            await Assert.That(root.Observations[1].Context).IsNotSameReferenceAs(root.Observations[0].Context);
            await Assert.That(root.Observations[2].Context).IsNotSameReferenceAs(root.Observations[1].Context);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Both replay attempts report the original token's line on failure.</summary>
    /// <param name="failureCall">The conversion invocation that throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(RepeatedFirstReplayCall)]
    [Arguments(RepeatedSecondReplayCall)]
    public async Task RepeatedConverterReplayRetainsTokenLine(int failureCall)
    {
        var root = new RepeatedReplayRoot { FailureCall = failureCall };
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            var input = StartRepeatedReplay(writer);
            if (failureCall == RepeatedSecondReplayCall)
            {
                _ = WriteRepeatedName(writer, nameof(RepeatedReplayRoot.First), RepeatedFirstName, RepeatedFirstDependencyLine);
            }

            var name = failureCall == RepeatedFirstReplayCall ? RepeatedFirstName : RepeatedSecondName;
            var property = failureCall == RepeatedFirstReplayCall ? nameof(RepeatedReplayRoot.First) : nameof(RepeatedReplayRoot.Second);
            var exception = await Assert.That(() => WriteRepeatedName(writer, property, name, RepeatedSecondDependencyLine)).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(root.Failure);
            await Assert.That(exception.LineNumber).IsEqualTo(RepeatedValueLine);
            await Assert.That(exception.LinePosition).IsEqualTo(RepeatedValuePosition);
            await Assert.That(root.Observations.Count).IsEqualTo(failureCall);
            await Assert.That(root.Observations[^1].Input).IsSameReferenceAs(input);
            await Assert.That(root.SetterCalls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the initial property value and captures its original string instance.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <returns>The original converter input.</returns>
    private static string StartRepeatedReplay(XamlObjectWriter writer)
    {
        writer.WriteNamespace(new(RepeatedNamespace, "repeat"));
        var type = writer.SchemaContext.GetXamlType(typeof(RepeatedReplayRoot));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(RepeatedReplayRoot.Value)));
        var input = new string("replay input".ToCharArray());
        writer.SetLineInfo(RepeatedValueLine, RepeatedValuePosition);
        writer.WriteValue(input);
        writer.WriteEndMember();
        return input;
    }

    /// <summary>Completes one named dependency and returns its identity.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="property">The root property holding the dependency.</param>
    /// <param name="name">The registered name.</param>
    /// <param name="line">The later parser line.</param>
    /// <returns>The named object.</returns>
    private static object? WriteRepeatedName(XamlObjectWriter writer, string property, string name, int line)
    {
        writer.SetLineInfo(line, RepeatedDependencyPosition);
        var type = writer.SchemaContext.GetXamlType(typeof(RepeatedReplayRoot));
        writer.WriteStartMember(type.GetMember(property));
        writer.WriteStartObject(XamlLanguage.Object);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(name);
        writer.WriteEndMember();
        var result = writer.RootNameScope.FindName(name);
        writer.WriteEndObject();
        writer.WriteEndMember();
        return result;
    }

    /// <summary>Records the target, saved services and conversion results for one parse.</summary>
    public sealed class RepeatedReplayRoot
    {
        /// <summary>Gets observations from each converter call.</summary>
        public List<RepeatedReplayObservation> Observations { get; } = [];

        /// <summary>Gets or sets the conversion call that should fail.</summary>
        public int FailureCall { get; set; }

        /// <summary>Gets the exception used by failure cases.</summary>
        public InvalidOperationException Failure { get; } = new("replay failure");

        /// <summary>Gets the number of converted-value assignments.</summary>
        public int SetterCalls { get; private set; }

        /// <summary>Gets or sets the converted result.</summary>
        [TypeConverter(typeof(RepeatedReplayConverter))]
        public RepeatedReplayValue? Value
        {
            get => field;
            set
            {
                SetterCalls++;
                field = value;
            }
        }

        /// <summary>Gets or sets the first named dependency.</summary>
        public object? First { get; set; }

        /// <summary>Gets or sets the second named dependency.</summary>
        public object? Second { get; set; }
    }

    /// <summary>Contains the objects resolved by the last conversion.</summary>
    public sealed class RepeatedReplayValue
    {
        /// <summary>Gets or sets the first resolved object.</summary>
        public object? First { get; set; }

        /// <summary>Gets or sets the second resolved object.</summary>
        public object? Second { get; set; }
    }

    /// <summary>Captures the services observed by one converter invocation.</summary>
    public sealed class RepeatedReplayObservation
    {
        /// <summary>Gets or sets the original input.</summary>
        public object? Input { get; set; }

        /// <summary>Gets or sets the converter context.</summary>
        public ITypeDescriptorContext? Context { get; set; }

        /// <summary>Gets or sets the conversion target.</summary>
        public object? Target { get; set; }

        /// <summary>Gets or sets the conversion target property.</summary>
        public MemberInfo? Property { get; set; }

        /// <summary>Gets or sets the saved root object.</summary>
        public object? Root { get; set; }

        /// <summary>Gets or sets the captured namespace.</summary>
        public string? Namespace { get; set; }

        /// <summary>Gets or sets the first resolved object.</summary>
        public object? First { get; set; }

        /// <summary>Gets or sets the second resolved object.</summary>
        public object? Second { get; set; }

        /// <summary>Gets or sets whether another token can be requested.</summary>
        public bool Available { get; set; }
    }

    /// <summary>Requests two successive names before returning the converted value.</summary>
    public sealed class RepeatedReplayConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var target = (IProvideValueTarget)context!.GetService(typeof(IProvideValueTarget))!;
            var root = (RepeatedReplayRoot)target.TargetObject;
            var resolver = (IXamlNameResolver)context.GetService(typeof(IXamlNameResolver))!;
            var rootProvider = (IRootObjectProvider)context.GetService(typeof(IRootObjectProvider))!;
            var namespaces = (IXamlNamespaceResolver)context.GetService(typeof(IXamlNamespaceResolver))!;
            var observation = new RepeatedReplayObservation
            {
                Input = value,
                Context = context,
                Target = target.TargetObject,
                Property = (MemberInfo?)target.TargetProperty,
                Root = rootProvider.RootObject,
                Namespace = namespaces.GetNamespace("repeat"),
                First = resolver.Resolve(RepeatedFirstName),
                Second = resolver.Resolve(RepeatedSecondName),
                Available = resolver.IsFixupTokenAvailable,
            };
            root.Observations.Add(observation);
            if (root.Observations.Count == root.FailureCall)
            {
                throw root.Failure;
            }

            if (root.Observations.Count == 1)
            {
                return resolver.GetFixupToken([RepeatedFirstName], false);
            }

            return root.Observations.Count == RepeatedFirstReplayCall
                ? resolver.GetFixupToken([RepeatedSecondName], false)
                : new RepeatedReplayValue { First = observation.First, Second = observation.Second };
        }
    }
}
