# Independent Separator sizing replay

Root replayed the same Skia test binary (`de71f3ff87eab4cef3ef32bc14de63059168afbb5ca094be6bf071730d943489`) against the final candidate PresentationFramework (`9db172dfecec3a7c44850a999870341d4c07684d3bb9b5ee24fb712fac56a8ec`) on Linux. The actual owned popup test passed: width is 152.28125 pixels both with and without the default Separator. The line adds one pixel of height; the separator reports desired size 0 by 1 when offered 120 by 24 and stretches across the arranged row. Root inspected the captured raster image. This is a CPU Skia/owned-host check, not native Windows execution or a Microsoft-theme pixel comparison.

All 750 recorded source/build hashes and all 117 final managed/native runtime hashes passed before and after replay. The worker's unchanged negative fixture previously produced width 1280 with the separator, versus 152.28125 without it. The independent replay changes no product or fixture bytes.

An earlier root attempt, retained separately in `artifacts/separator-24b-root-verification`, failed before rendering because generated-output cleanup had removed the native-library links. After the worker restored and hash-verified the same required Linux assets following the final build, this replay passed. This was a test environment setup correction; no product source change was made for that failure.
