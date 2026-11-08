# Indexed bitmap conversion reference

WPF 10.0.13 on Windows x64 was probed with supplied palettes and raw bitmap
sources. Before choosing a palette entry, its diffusion path maps each corrected
RGB byte to the corresponding 4-bit value expanded back to a byte. It chooses
the first palette entry with minimum squared ARGB distance from that lookup
color and an opaque alpha. It diffuses the difference between the corrected
RGB bytes and the chosen palette color, using the same serpentine row context
as packed grayscale conversion.

An alpha value below WPF's quantized threshold emits the entry nearest
transparent black. Diffusion still uses the opaque RGB lookup result. The
palette entries retain their original alpha values. A per-copy cache is keyed
by the 12-bit RGB lookup value, and does not change the matching calculation.

Same-format indexed conversion preserves source indices and palette even when
a different destination palette is supplied. The WPF convenience constructor
accepts an oversized palette and truncates the output palette; `EndInit`
rejects it. Automatic palette generation when no palette is supplied remains
unimplemented. Other WPF versions, architectures and uncommon source formats
may differ and have not been exhaustively verified.
