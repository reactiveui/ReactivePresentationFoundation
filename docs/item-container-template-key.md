# ItemContainerTemplateKey

`System.Windows.Controls.ItemContainerTemplateKey` identifies an item-container template resource by a CLR type or an XML element-name string. It derives from `TemplateKey` and exposes a parameterless constructor and an `object dataType` constructor.

```csharp
using System.Windows;
using System.Windows.Controls;

var key = new ItemContainerTemplateKey(typeof(string));
var resources = new ResourceDictionary { [key] = "resource value" };
var value = resources[new ItemContainerTemplateKey(typeof(string))];
```

Both constructors intentionally use the inherited `TableTemplate` category, matching canonical WPF source. This affects equality and hashing: the key compares equal to a `TemplateKey` subclass constructed with `TableTemplate` and the same data type, and differs from a `DataTemplateKey` for that data type. The empty key hashes to 1; a populated key adds 1 to its data type's hash code. This category is compatibility behavior, not a claim that the key implements table rendering.

The object constructor retains the supplied type or string, including an empty string. Null throws `ArgumentNullException`; `typeof(object)` and values other than types or strings throw `ArgumentException`. Constructor validation reports parameter `dataType`.

For parameterless construction, assign `DataType` between `ISupportInitialize.BeginInit()` and `EndInit()`. A missing data type makes `EndInit()` fail; it can still be supplied before retrying. Invalid assignments report parameter `value` and allow recovery. Assigning outside initialization or changing an established data type throws `InvalidOperationException`. `Assembly` follows a CLR type's assembly and is null for string data types or an uninitialized key. `ProvideValue` returns the key itself.

The [validation record](validation/item-container-template-key-2026-10-17/README.md) retains raw exact WindowsDesktop 10.0.13 reference metadata agreement, 25 rejected metadata mutation controls, one passing focused test and a passing genuine-reference-compiled caller replay against the product on .NET 10.0.13. Whole-file coverage is 4/4 executable lines (100%); the file has no branches. The evidence establishes this key's managed contract and resource-dictionary reception. It does not establish the full `ItemContainerTemplate`/`ItemsControl` selection or rendering pipeline, genuine Windows WPF execution, or whole-framework parity.
