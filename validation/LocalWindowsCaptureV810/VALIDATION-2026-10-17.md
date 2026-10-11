# Local runner validation — 2026-10-17

The root agent compiled the C# runner on Linux with the strict repository analyzer settings and .NET 10 SDK: **0 warnings, 0 errors**. The retained raw log is [records/v817-build.log](records/v817-build.log). This proves compilation only.

The root agent then executed the compiled runner on Linux. It exited **2** and printed `HOLD: Run this validation runner on native Windows x64 with the x64 .NET 10 SDK. No native evidence was collected.` The [exit status](records/v817-os-guard.exit), [stdout](records/v817-os-guard.stdout), and [stderr](records/v817-os-guard.stderr) are retained unchanged. This is a negative platform-guard check, not native WPF capture.

The earlier strict compile failed with CA1505 and SYSLIB1045; its [original log](records/v813-build.log) is retained. The later build followed helper extraction and use of generated regular expressions. No new build or execution was performed for this documentation update.

Actual Windows execution, exact native 10.0.13 runtime evidence, and independent review are still pending. All 13 bitmap rows remain **HOLD**. No Windows code coverage percentage or parity acceptance is established by these checks.
