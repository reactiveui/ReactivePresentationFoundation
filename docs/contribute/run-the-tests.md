# Run the tests

Every new or changed behavior needs a test. The tests use TUnit, a test framework for .NET. Each test project builds for .NET 10 and .NET 11.

## Run one test project

Name the project with `--project`. Run the command from the repository root.

```sh
dotnet test --project tests/RPF.Core.Tests/RPF.Core.Tests.csproj
```

To run one target framework, add `-f`:

```sh
dotnet test --project tests/RPF.Core.Tests/RPF.Core.Tests.csproj -f net11.0
```

## Run some of the tests

Options for the test runner go after `--`. A tree filter chooses tests by assembly, namespace, class and test name. This command runs every test in one class:

```sh
dotnet test --project tests/RPF.Core.Tests/RPF.Core.Tests.csproj -- --treenode-filter "/*/*/ReactivePropertyCommitTests/*"
```

## Find the right test project

| Project | What it tests |
| --- | --- |
| `RPF.WindowsBase.Tests` | The dispatcher, dependency properties and base types |
| `RPF.Presentation.Tests` | Controls, layout, data binding, documents and input |
| `RPF.Reactive.Tests` | The generated observables |
| `RPF.Rendering.Skia.Tests` and `RPF.Wpf.Skia.Tests` | Drawing |
| `RPF.Sdk.Tests` | The project SDK and the XAML compiler |
| `RPF.Platform.Tests` and `RPF.Platform.Linux.Tests` | Windows and operating system services |
| `RPF.Wayland.Tests` | The Wayland client |

The `tests` folder holds more projects. Each is named after the package it tests.

## Write a test

- Use TUnit, and use only TUnit assertions.
- Name the test after the behavior it checks.
- Use `async` tests and `await` each assertion. Do not block a thread with `.Result`, `.Wait()` or `Thread.Sleep`.
- Wait for a condition, such as a window closing. Do not wait for a fixed time.

```csharp
[Test]
public async Task SetValueStoresTheNewWidth()
{
    var width = new ReactiveProperty<float>("Width", 80);
    var store = new ReactivePropertyStore();

    store.SetValue(width, 220);

    await Assert.That(store.GetValue(width)).IsEqualTo(220f);
}
```

## Test on each operating system

RPF must work on Windows, Linux and macOS. Run the tests for your change on Linux and on Windows. Build the macOS targets where you have a macOS machine or the macOS workload. Say in your commit message which operating systems you tested on.

## See also

- [Build from source](build-from-source.md)
- [Measure performance](measure-performance.md)
