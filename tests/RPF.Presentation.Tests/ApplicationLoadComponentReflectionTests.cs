// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that <see cref="Application.LoadComponent(object, Uri)"/> calls the installed markup loader only while reflection discovery is enabled.</summary>
[NotInParallel]
public sealed class ApplicationLoadComponentReflectionTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>With reflection discovery on, the installed loader loads the component.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoaderLoadsTheComponentWhenReflectionIsOn()
    {
        var previous = RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        var loader = new RecordingLoader();
        var previousLoader = PresentationRuntime.ComponentLoader;
        PresentationRuntime.ComponentLoader = loader;
        try
        {
            var component = new object();
            Application.LoadComponent(component, new("/Aot2b.Missing;component/view.xaml", UriKind.Relative));

            await Assert.That(loader.Component).IsSameReferenceAs(component);
        }
        finally
        {
            PresentationRuntime.ComponentLoader = previousLoader;
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, the component is not loaded and the loader is not called.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoaderIsNotCalledWhenReflectionIsOff()
    {
        var previous = RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        var loader = new RecordingLoader();
        var previousLoader = PresentationRuntime.ComponentLoader;
        PresentationRuntime.ComponentLoader = loader;
        try
        {
            await Assert.That(static () => Application.LoadComponent(new(), new("/Aot2b.Missing;component/view.xaml", UriKind.Relative)))
                .Throws<NotSupportedException>();
            await Assert.That(loader.Component).IsNull();
        }
        finally
        {
            PresentationRuntime.ComponentLoader = previousLoader;
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A component loader that records the component it is given.</summary>
    private sealed class RecordingLoader : ICompiledComponentLoader
    {
        /// <summary>Gets the component that was loaded, or null.</summary>
        public object? Component { get; private set; }

        /// <inheritdoc/>
        public void LoadComponent(object component, Uri resourceLocator) => Component = component;
    }
}
