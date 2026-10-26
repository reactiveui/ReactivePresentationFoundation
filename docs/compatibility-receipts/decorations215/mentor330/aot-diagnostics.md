# Strict Native AOT diagnostic follow-up

The new strict Linux .NET10 mentor publish failed. TreatWarningsAsErrors remained true. Expanding TrimmerSingleWarn=false exposes 20 diagnostics behind three assembly-level IL2104 summaries; no native execution success is claimed for this publish. The second planned document native publish did not run after the first failed.

| Code | Count | Area |
|---|---:|---|
| IL2026 | 3 | Component-model provider/converter calls and style literal conversion |
| IL2046 | 10 | Internal component-model overrides missing inherited RUC contracts |
| IL2059 | 1 | Lazy dependency-property owner class initialization |
| IL2067 | 3 | Dependency-property default construction, type descriptor and style converter type flow |
| IL2070 | 1 | Custom routed-handler invoker reflection |
| IL2092 | 1 | TypeDescriptionProvider override type-parameter annotation mismatch |
| IL2122 | 1 | Unqualified ExpressionConverter attribute type name |

Reproduce by copying mentor-public/Program.cs and Rpf.csproj to isolated scratch, supplying the fresh FrameworkDllDirectory and SupportingDllDirectory, then running dotnet publish -c Release -f net10.0 -r linux-x64 -p:PublishAot=true -p:TrimmerSingleWarn=false. The project retains TreatWarningsAsErrors=true. Parent artifacts mentor330-linux-aot-mentor-public-publish.txt and mentor330-linux-aot-detailed-mentor-public-publish.txt preserve the original summary and detailed failed results.

The aot-native-constraints folder contains the exact native C# reflection/default-value probe and both WindowsDesktop outputs. Native WPF invokes an explicit value-type parameterless constructor when registering an omitted dependency-property default (123, one constructor call). Zero initialization would change behavior. Native Register overloads and their Type parameters do not carry DAM/RUC attributes in these probes; adding such public annotations changes the compared contract. Native Expression uses a typed ExpressionConverter attribute.

The bounded next repair can fix the typed converter attribute and match internal inherited component-model RUC/DAM contracts. Default factories, lazy owner initialization, custom converter discovery and custom routed-handler adapters require native-preserving static/generated metadata paths rather than suppressed diagnostics, omitted constructors/converters, or new public annotation requirements. The user has already directed exact native API behavior and C# implementation. Preserve those constraints when designing the generated path; do not infer that fixing these 20 diagnostics proves all reachable AOT scenarios.
