# Gray8 conversion reference

The Gray8 converter uses values measured from WPF 10.0.13 on Windows x86 and
x64. For each byte channel, the corresponding table contains the WPF
`Gray32Float` result when the other channels are zero. Add red and green as
single-precision values, then add blue. The threshold table contains the first
positive IEEE-754 single-precision value that WPF converts to each Gray8 value
from 1 through 255. The thresholds were located by binary search over the
ordered floating-point bit patterns using a `Gray32Float` source.

The shared `Gray8RgbCubeMatchesWpf` TUnit case enumerates all 16,777,216
opaque Bgra32 colors with blue changing fastest. WPF and RPF produce SHA-256
`41f729169cecb1a2bbfccf7e72770c30ca442a24b5ace0862604d1a7869c843a`.
Set `RPF_WPF_GRAY8_GRID_REFERENCE=1` to enable this memory-intensive test.
Premultiplied input is tested separately across alpha and channel values and
several row widths. Other architectures and WPF runtime versions may differ.

WPF converts Gray8 to packed grayscale using serpentine Floyd–Steinberg error
diffusion, beginning each full image at the right edge. For a rectangle, its
diffusion context has the requested width and starts at source row zero. Rows
before the rectangle use the source's leftmost columns; rows inside it use the
requested columns. The error state is retained between rows. WPF quantizes the
alpha threshold to a byte and masks the final packed output after diffusion.
The converter preserves unused destination bits and stride padding. These
observations were tested against WPF 10.0.13 on Windows x64; other architectures
and runtime versions remain unverified.
