# TIFF fixtures

Small TIFF files for the decoder tests. ImageMagick and libtiff made them.
Source pixels come from an index `i`, so the tests can rebuild the expected values.

- RGB: `(17*i)`, `(37*i+9)` and `(71*i+23)`, each masked to one byte.
- Gray: `((73*i) ^ (i >> 3) ^ (i >> 7))`, masked to one byte.
- `lzw-rgb-predictor.tiff` uses LZW with horizontal predictor 2.
- `palette-lzw-big.tiff` uses a 256 color palette and big-endian byte order.
- `palette1`, `palette2` and `palette4` files use 1, 2 and 4 bit indexes.
- Names with `raw`, `packbits`, `lzw` or `deflate` give the compression.
- Names with `-low-` store the lowest bit first.

A **predictor** stores each pixel as the change from the pixel before it.

## Run it

Run the parent project's tests. See [BitmapSourcePixelOracle](../README.md).

A failure means the decoded bytes differ from the source pixels.
