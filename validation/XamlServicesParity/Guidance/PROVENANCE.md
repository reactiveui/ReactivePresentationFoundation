# Public source guidance

Retrieved on 2026-10-17 from the public dotnet/wpf repository. These files are source/resource guidance only; no Microsoft executable implementation, IL, private members, or method bodies from assemblies were inspected or executed for this draft.

| Retained file | Public URL | SHA-256 |
| --- | --- | --- |
| XamlServices.upstream.cs.txt | https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/System.Xaml/System/Xaml/XamlServices.cs | 096beb9377ea4be3066722fedf524daf35dc32c0ce5ea47ee2b4476bc6914ca0 |
| Strings.upstream.resx | https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/System.Xaml/Resources/Strings.resx | b4606bda783d255fc7686ef4017360da9ec72784206b9c7918cf942642027b2a |
| LICENSE.TXT | https://raw.githubusercontent.com/dotnet/wpf/main/LICENSE.TXT | ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b |

The exact retrieved bytes are retained because the URLs use a moving branch. LICENSE.TXT carries the MIT notice and terms. Strings.upstream.resx supplies only the English StringIsNullOrEmpty message, `The string is null or empty.` The draft preserves the public source's wrapper ownership, XML settings, success-only Transform closing, callback order, and filename validation. It uses repository formatting, documentation, a private XML-settings factory, and a scoped CA2000 pragma instead of adding a metadata-visible suppression attribute.

The frozen 10.0.12 managed observations remain the behavior authority; main-branch public source is supplementary guidance. This task made no new genuine-runtime observations.
