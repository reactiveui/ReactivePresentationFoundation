# Centered Floater native observation

On 23 December 2026 a focused STA console probe used the genuine installed
Microsoft.WindowsDesktop.App 11.0.0 PresentationFramework.dll, not RPF. A
FlowDocument paginator produced a 198 by 600 DIP page, no padding, 10 DIP font,
14 DIP line height, and a centered Floater with zero margin/padding containing
one paragraph `ab`. Character rectangles were read from the page's ITextView
service using reflection, because unattached TextPointer.GetCharacterRect
returned Empty. This is diagnostic native evidence, not a public API oracle.
No native window was opened.

With Consolas and space-separated single-character words, 60 DIP Floater width
placed its content at X=69 and surrounding text on both sides at Y=0. With
strips of 1 through 5 DIP, surrounding text started at Y=13.9966667. Strips of
5.5 through 10 DIP allowed text at Y=0. Both `x` and `W` produced the same
transition with this monospaced font. With Arial and four-letter `iiii` words,
strips from 5 through 8 DIP moved the text below; a 10 DIP strip admitted text
at Y=0. Individual Arial `i` advances were 2.2233333 DIP. The native minimum
therefore depends on text shaping or word fit; these cases do not establish a
general replacement rule. Exact narrow-strip parity is unverified.

RPF retains the owner-approved fallback: use both strips when each has at
least one line height, otherwise neither. This differs from the observed
native narrow-strip cases. No production behavior changed in this verification.

The existing FlowFloaterTests and FlowFloaterPieceTests passed 21/21, zero
failed/skipped, on Windows and Fedora 45 WSL using the Release net11.0 test
assembly from RPF-layout167 (unchanged source baseline 51137aa8). Fedora ran
with TMPDIR=/tmp. The Mtpunittestmcp coverage query found no coverage data;
no coverage percentage is claimed. macOS was not rerun. No timing or allocation
claim is made, and no benchmarks were needed for this evidence-only change.
