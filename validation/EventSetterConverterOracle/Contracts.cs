// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;

namespace EventSetterConverterOracle;

/// <summary>Genuine WPF converter contracts.</summary>
public sealed class Contracts
{
    /// <summary>Checks capability and argument precedence.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DirectCalls()
    {
        var converter = new EventSetterHandlerConverter();
        await Assert.That(typeof(EventSetterHandlerConverter).IsSealed).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(object))).IsFalse();
        await Assert.That(converter.CanConvertFrom(null!)).IsFalse();
        await Assert.That(converter.CanConvertTo(typeof(string))).IsFalse();
        var exception = await Assert.That(() => converter.ConvertFrom(null!, CultureInfo.InvariantCulture, null!)).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("typeDescriptorContext");
        var sourceException = await Assert.That(() => converter.ConvertFrom(new Context(), CultureInfo.InvariantCulture, null!)).Throws<ArgumentNullException>();
        await Assert.That(sourceException!.ParamName).IsEqualTo("source");
        var contextException = await Assert.That(() => converter.ConvertFrom(new Context(), CultureInfo.InvariantCulture, "Handler")).Throws<ArgumentException>();
        await Assert.That(contextException!.ParamName).IsEqualTo("typeDescriptorContext");
        await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, null!)).Throws<NullReferenceException>();
        await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, typeof(string))).Throws<NotSupportedException>();
    }

    /// <summary>Reports XAML handler resolution.</summary>
    /// <param name="method">The requested handler.</param>
    /// <param name="eventFirst">Whether Event precedes Handler.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("Handler", true)]
    [Arguments("Handler", false)]
    [Arguments("Private", true)]
    [Arguments("ProtectedInherited", true)]
    [Arguments("PrivateInherited", true)]
    [Arguments(" Handler ", true)]
    [Arguments("Inherited", true)]
    [Arguments("StaticHandler", true)]
    [Arguments("Missing", true)]
    [Arguments("Wrong", true)]
    [Arguments("handler", true)]
    [Arguments("", true)]
    public async Task XamlConversion(string method, bool eventFirst)
    {
        var attributes = eventFirst ? $"Event='Click' Handler='{method}'" : $"Handler='{method}' Event='Click'";
        var xml = "<local:Root xmlns:local='clr-namespace:EventSetterConverterOracle;assembly=EventSetterConverterOracle' "
            + "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><local:Root.Style>"
            + "<Style TargetType='{x:Type Button}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>"
            + "<EventSetter " + attributes + "/></Style></local:Root.Style></local:Root>";
        string? resolvedMethod = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var result = (Root)System.Windows.Markup.XamlReader.Parse(xml);
                resolvedMethod = ((EventSetter)result.Style!.Setters[0]).Handler.Method.Name;
            }
            catch (Exception exception)
            {
                error = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        var report = error?.ToString() ?? resolvedMethod;
        var name = method.Replace(' ', '_');
        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, $"handler-{name}-{eventFirst}.txt"), report);
        if (!eventFirst)
        {
            await Assert.That(error?.GetType()).IsEqualTo(typeof(NullReferenceException));
        }
        else if (IsInstanceMethod(method.Trim()))
        {
            await Assert.That(error).IsNull();
            await Assert.That(resolvedMethod).IsEqualTo(method.Trim());
        }
        else
        {
            await Assert.That(error?.GetType()).IsEqualTo(typeof(XamlParseException));
            await Assert.That(error?.InnerException?.GetType()).IsEqualTo(typeof(ArgumentException));
        }
    }

    /// <summary>Identifies handlers expected to bind.</summary>
    /// <param name="method">The trimmed name.</param>
    /// <returns>Whether an instance method exists.</returns>
    private static bool IsInstanceMethod(string method) => method is "Handler" or "Inherited" or "Private" or "ProtectedInherited" or "PrivateInherited";

    /// <summary>Untrusted context that must never receive service queries.</summary>
    private sealed class Context : ITypeDescriptorContext
    {
        /// <inheritdoc />
        public IContainer? Container => null;

        /// <inheritdoc />
        public object? Instance => null;

        /// <inheritdoc />
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc />
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Must not query provider.");

        /// <inheritdoc />
        public bool OnComponentChanging() => true;

        /// <inheritdoc />
        public void OnComponentChanged()
        {
            // Intentionally empty: this context rejects all conversion requests.
        }
    }
}
