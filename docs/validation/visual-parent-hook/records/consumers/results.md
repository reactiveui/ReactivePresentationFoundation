# Parent-hook consumer replay

All three fresh processes exited 0 using unchanged published Decorator sample, dashboard and validation actors. No consumer or product compilation occurred. These checks cover actual Linux software Skia rendering, dashboard binding, and the instrumented consumer's generated native startup/shutdown; they do not establish Microsoft WPF pixel or native-runtime parity.

The source parent was cc1e33ba396962ff155760245128860b5e0f306a. New runtime closures were copied from the guarded final Decorator closures. Exactly PresentationCore and PresentationFramework DLL/PDB/XML were replaced in each closure (12 paths total); all other files and all four actor DLLs remain byte-identical. Approved product bytes are recorded in `evidence/products.sha256`: PC DLL e30ef79e022fae0a96221c6ffe572e47bdab13ff2cbe6e80397bcc454a9177ec, PF DLL 33787be919c92275e3519eda433615aa32583af4df9d31374f5c524cac6c7553.

| Process | Result |
| --- | --- |
| sample | Content verification passed; owner thread 1; 720×480 raster, 344482 painted pixels. |
| dashboard | Real DashboardViewModel(8,3); OperatorSummary edit propagated with one notification on owner thread 1; 934 focused changed pixels; 900×1700 raster. |
| native | Actual generated startup and RustWpfWindow; visible/loaded before capture; close count 1; invisible/unloaded and shutdown started/finished after close. Owner, tick, close and shutdown callback threads all 1. Supervisor exit 0 in 300 ms; no deadline expiry or failure. |

All five output PNGs are byte-identical to their corresponding previous Decorator outputs; pairs and hashes are in `evidence/same-raster-guarantee.sha256`. The native observer is extra validation-only source in the instrumented consumer, while normal sample and dashboard CPU actors remain separate unchanged binaries.

Exact commands, logs and exit statuses are `evidence/{sample,dashboard,native}-command.txt`, `.log`, and `.exit.txt`. Receipts and PNGs are under `runs/sample`, `runs/dashboard`, and `runs/native`. Native receipts include actual ALC identities, loaded actor paths/hashes, host type, owner/close/shutdown observations and bounded supervisor status.

Before/after hash checks passed for 94 runtime files, 52 consumer source/config inputs, 5 native/provenance inputs, 4 product source files, 6 immutable product files and 8 original/new actor entries. Original 94-file Decorator runtime closure also remains unchanged. Inventories and corresponding `*-after.txt` checks are in `evidence`. Both before/after X display checks passed on the retained owned :104 server. No display or native assets were replaced for this replay.
