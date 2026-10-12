# Reactive Presentation Foundation brand assets

The continuous waveform forms a stylised **R** over a rounded foundation block: reactive motion grounded in a stable cross-platform foundation. The mark uses flat fills and rounded strokes so it stays legible at small sizes.

The product name is **Reactive Presentation Foundation**; its short form is **RPF**. The tagline is **Build once. Run everywhere. Reactively.**

| Colour | Value | Use |
| --- | --- | --- |
| Electric blue | `#3A7BFF` | Waveform entry |
| Violet | `#7A3DFF` | Waveform centre |
| Light violet | `#C06CFF` | Waveform exit |
| Midnight | `#0C1226` | Dark header background |
| Ink | `#132044` | Light header typography |

SVGs are editable vector masters. PNGs are deterministic SkiaSharp exports of the same geometry. The header SVGs retain editable text with Segoe UI and Arial fallbacks; PNG typography uses the locally installed Segoe UI font. Use the supplied PNG when exact header typography matters.

| Asset | Use |
| --- | --- |
| `rpf-icon.png` | 128 × 128 NuGet package icon, transparent outer margin |
| `rpf-icon-32.png` | 32 × 32 small-size preview |
| `rpf-logo-light.*` | 512 × 512 transparent mark on light surfaces |
| `rpf-logo-dark.*` | 512 × 512 transparent mark on dark surfaces |
| `rpf-mono-black.*` | Single-colour black printing and light surfaces |
| `rpf-mono-white.*` | Single-colour white printing and dark surfaces |
| `rpf-header-light.*` | 1200 × 280 light README header |
| `rpf-header-dark.*` | 1200 × 280 dark README header |

Keep the outer margin when placing the mark. Use a header for the full product name and tagline; avoid shrinking header text to icon sizes. Use the monochrome mark when colour reproduction is unavailable.

Regenerate from the repository root with the pinned .NET SDK:

```powershell
dotnet run tools/Branding.cs
```

The SDK also packages a 32/128-pixel Windows application icon. Regenerate it from the existing PNG assets with `dotnet run tools/Branding.cs -- --icon-only`. SDK applications use this icon when `ApplicationIcon` is unset; a developer-supplied icon takes precedence. Native Windows portable windows also resolve the application apphost icon during DLL-based execution, including dashboard benchmarks. Linux desktop launchers and macOS application bundles require their platform icon metadata.

The C# generator uses the centrally pinned SkiaSharp 4 package for tooling only. It introduces no product dependency. To update the identity, edit `tools/Branding.cs`, regenerate, and inspect both theme headers plus the 32 px and 128 px icons.
