# RPF.Ribbon

This package is the ribbon, the tabbed toolbar in `System.Windows.Controls.Ribbon`.

## When you need it

Add it by hand. The SDK does not include it.

```xml
<ItemGroup>
  <RPFPortablePackageReference Include="RPF.Ribbon" Version="VERSION" />
</ItemGroup>
```

`RPFPortablePackageReference` adds the package only for portable builds. Microsoft's WPF already has a ribbon. `VERSION` is your RPF package version.

## Build a ribbon in code

```csharp
using System.Windows.Controls.Ribbon;

var group = new RibbonGroup { Header = "File" };
group.Items.Add(new RibbonButton { Label = "Save" });
var tab = new RibbonTab { Header = "Home" };
tab.Items.Add(group);
var ribbon = new Ribbon();
ribbon.Items.Add(tab);
```

## Documentation

- [Ribbon](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/controls/ribbon.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.
