# Converter localization

The bitmap rotation error (`Image_SizeOptionsAngle`) and request cache policy conversion error (`General_BadType`) have neutral resources and thirteen satellite cultures: `cs`, `de`, `es`, `fr`, `it`, `ja`, `ko`, `pl`, `pt-BR`, `ru`, `tr`, `zh-Hans`, and `zh-Hant`. These resources are published with the combined cache-converter and localization change. The expansion adds twenty-two resource files alongside the existing neutral, French, and Turkish resources.

Messages are selected through `CurrentUICulture`, independently of formatting through `CurrentCulture`. ResourceManager parent lookup and neutral fallback apply; for example, `tr-CY` uses Turkish, while `pt-PT` falls back to neutral rather than Brazilian Portuguese.

## Validation boundary

The .NET 10.0.13 actor passes 132 source-authority cases covering both keys, all thirteen satellites, parent lookup, neutral fallback, and mixed formatting/UI cultures. Wrong-language expectations and a missing-key control are rejected. Expected text comes from exact two-key excerpts of official WPF v10.0.0 neutral and localized sources, retained with the upstream license and SHA256 manifest. The exception comparison constructs `new ArgumentException(upstreamTemplate, parameter).Message` to include the CoreLib parameter suffix; it compares the full message, exception type, and parameter name.

Resource-only additions have no executable source-line denominator; their line and branch coverage is N/A. The separate cache converter has measured executable coverage. This is source-complete localization evidence for the two keys, not a native runtime oracle for every language. The older genuine Windows .NET 10.0.13 bitmap captures cover French and Turkish only and remain unchanged.

The [evidence record](validation/request-cache-localization-2026-10-17/README.md) also retains the rejected harness attempts. Their failures came from an incorrect message-prefix assumption and a relative DLL path; the product resources were already correct.
