# Shared content fixture

The shared window, custom views and theme dictionary that both SDK projects compile.
It checks that content has the right logical and visual parent, order, size and name.
It also checks inherited resources, `DataContext` coercion and a `DynamicResource` theme change.

## Run it

Build it with RPF:

```sh
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=Portable
```

Build it with Microsoft WPF, in a separate output folder:

```sh
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -p:ArtifactsPath="$PWD/artifacts/decorator-wpf" -p:UseArtifactsOutput=true
```

A build failure means the shared XAML no longer compiles on one side.
`DecoratorContent.csproj.before` is the original Microsoft SDK project.
