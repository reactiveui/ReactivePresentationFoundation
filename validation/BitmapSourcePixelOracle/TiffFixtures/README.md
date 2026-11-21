# TIFF LZW fixtures

`lzw-rgb-predictor.tiff` was generated with ImageMagick's libtiff encoder from a 64 × 32, 8-bit RGB PPM. For pixel index `i`, its red, green and blue bytes are `(17*i) & 255`, `(37*i+9) & 255` and `(71*i+23) & 255`. It uses LZW compression and horizontal predictor 2.

The showcase asset `samples/OperationsDashboard/OperationsDashboard.App/Assets/lzw-reference.tiff` was generated the same way from a 128 × 64, 8-bit grayscale PGM. Its byte at index `i` is `((73*i) ^ (i >> 3) ^ (i >> 7)) & 255`. It uses LZW compression and predictor 1. Both decoded source images were checked against their PNM input with ImageMagick.
