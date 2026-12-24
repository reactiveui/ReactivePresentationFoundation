# GIF fixture

`random16.gif` is a 128 by 128 image for the GIF decoder tests.
Windows GDI+ saved it from opaque pixels made with `Random(1234)`.

Each sampled value `v` from 0 to 15 gives these source colors:

- red is `17*v`
- green is `17*((7*v)%16)`
- blue is `17*((11*v)%16)`

The varied colors make the decoder grow and reset its LZW code table.
**LZW** is the compression method that GIF uses.

## Run it

Run the parent project's tests. See [BitmapSourcePixelOracle](../README.md).

A failure means the decoded pixels differ from the WPF pixels.
