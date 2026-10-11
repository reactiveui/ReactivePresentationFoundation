// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks that validation publishes a shareable template metadata default.</summary>
public sealed class ValidationDefaultTemplateTests
{
    /// <summary>The default is shared, immutable, and accessible independently of its creating dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ErrorTemplateDefaultIsSealedAndDispatcherIndependent()
    {
        var template = Validation.GetErrorTemplate(new Control());
        var secondTemplate = Validation.GetErrorTemplate(new Control());
        var metadataDefault = Validation.ErrorTemplateProperty.GetMetadata(typeof(Control)).DefaultValue;
        var backgroundTargetType = await Task.Run(() => template.TargetType);

        await Assert.That(template).IsSameReferenceAs(secondTemplate);
        await Assert.That(template).IsSameReferenceAs(metadataDefault);
        await Assert.That(template.IsSealed).IsTrue();
        await Assert.That(template.Dispatcher).IsNull();
        await Assert.That(backgroundTargetType).IsEqualTo(typeof(Control));
        await Assert.That(() => template.TargetType = typeof(Button)).Throws<InvalidOperationException>();
    }
}
