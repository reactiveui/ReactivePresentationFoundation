// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Windows.Markup;

namespace EventSetterConverterOracle;

/// <summary>Trusted parser context probes.</summary>
public sealed class TrustedContextContracts
{
    /// <summary>Checks non-string sources and non-setter targets.</summary>
    /// <param name="nonString">Whether to pass an integer source.</param>
    /// <param name="setterTarget">Whether the target is an event setter.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(true, false)]
    [Arguments(false, false)]
    public async Task TrustedContext(bool nonString, bool setterTarget)
    {
        var extension = $"{{local:Probe NonString={nonString}}}";
        const string Opening = "<local:Root xmlns:local='clr-namespace:EventSetterConverterOracle;assembly=EventSetterConverterOracle' "
            + "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' ";
        var xml = setterTarget
            ? Opening + "><local:Root.Style><Style TargetType='{x:Type Button}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>"
                + "<EventSetter Event='Click' Handler='" + extension + "'/></Style></local:Root.Style></local:Root>"
            : $"{Opening}Probe='{extension}'/>";
        Root? root = null;
        Exception? parsingError = null;
        var thread = new Thread(() =>
        {
            try
            {
                root = (Root)XamlReader.Parse(xml);
            }
            catch (Exception exception)
            {
                parsingError = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        await Assert.That(parsingError).IsNull();
        await Assert.That(root!.ProviderType).IsEqualTo("MS.Internal.Xaml.ServiceProviderContext");
        await Assert.That(root.TargetType).IsEqualTo(setterTarget ? "System.Windows.EventSetter" : typeof(Root).FullName);
        var result = root.Probe as Exception;
        var report = $"Context: {root.ProviderType}\nTarget: {root.TargetType}\nSourceInteger: {nonString}\nResult: {root.Probe}";
        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, $"trusted-{nonString}-{setterTarget}.txt"), report);
        await Assert.That(result?.GetType()).IsEqualTo(typeof(NotSupportedException));
    }
}
