# CharacterMetricsDictionary genuine metadata capture

Root ran unchanged ColorSharedMetadataGate full extract for the exact public/protected type. No Microsoft assembly was executed: MetadataLoadContext reads metadata.

Runtime input: /tmp/genuine-wpf-runtime-v2169/PresentationCore.dll, with its four genuine WPF runtime companions pinned in runtime-inputs.sha256. OFFICIAL_DESKTOP_REF was explicitly set to that genuine directory for this capture; OFFICIAL_CORE_REF selected microsoft.netcore.app.ref/10.0.13/ref/net10.0. This selects the tool's genuine-directory branch; no RPF actor or fallback directory was supplied.

Reference input: microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll, with OFFICIAL_DESKTOP_REF set to that exact reference directory and the same core reference directory.

Tool: /tmp/color-converter-metadata-v2251/bin/Release/net11.0/ColorSharedMetadataGate.dll, command arguments `full extract INPUT System.Windows.Media.CharacterMetricsDictionary`. Standard output was redirected separately to CharacterMetricsDictionary-runtime.json and CharacterMetricsDictionary-reference.json. Both commands returned zero. Their actual JSON records input path, SHA-256, MVID, assembly identity and complete selected contract.

CharacterMetricsDictionary.json is an empty failed earlier output: its invocation rejected a genuine runtime directory while configured in candidate mode because it lacked the mandatory eight RPF actor files. That failure is preserved and is not an oracle.

The scope is metadata only; no Windows behavior or candidate equality follows from capture.
