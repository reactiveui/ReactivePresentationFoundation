# Portable replay of the actual capture Session Git guards

This harness loads the root-built capture runner by reflection and invokes its actual `Session.Execute`. It bypasses the executable's Windows platform entrypoint for portable guard testing. It does not copy the guard implementation, execute WPF, or establish platform parity or product coverage.

The actual V2341 root run used the **native `GuardTests` apphost**, fresh fixtures, and `DOTNET_ROOT=/tmp/recovery-v1201-runtime13`; all six cases passed. The root-run receipt and stdout are retained at `../records/guards-v2341/` in the public tree. The earlier V2339 `dotnet GuardTests.dll` invocation passed four of six: a hosted muxer selected its own private dotnet before the PATH shim in the two allowed cases. The C# source was unchanged between those runs. Use the native apphost for this replay.

Root reproduction from the reviewed public tree (adjust `capture_dir` to its absolute path):

```sh
capture_dir=/ABSOLUTE/CHECKOUT/validation/PixelFormatWindowsCaptureV2320
cases_json=$(sh "$capture_dir/GuardReplay/setup.sh")
dotnet build "$capture_dir/GuardReplay/GuardTests.csproj" -c Release --configfile "$capture_dir/GuardReplay/NuGet.Config" -warnaserror
DOTNET_ROOT=/tmp/recovery-v1201-runtime13 "$capture_dir/GuardReplay/bin/Release/net10.0/GuardTests" "$capture_dir/bin/Release/net10.0/PixelFormatWindowsCapture.dll" "$cases_json"
```

The runner DLL must first be root-built and reviewed. The displayed DOTNET_ROOT is the actual Linux replay runtime location, not a Windows prerequisite; use a genuine local 10.0.13 runtime location when reproducing elsewhere. Rerun setup before every host run: evidence destinations must be fresh. This project pins core runtime 10.0.13 with roll-forward disabled and has no package references.

Fixtures use fresh `/tmp` repositories with real Git and synthetic seed commits, never the product checkout. Signing and hooks are disabled for fixture commits. The literal scope `validation/Capture source [literal]` exercises path handling. The six cases are an exact clean pin; a newer descendant with unrelated committed, local tracked and untracked changes; a committed capture change; a local tracked capture change; a local untracked capture file; and a known commit that is not an ancestor.

The only shim is dotnet. Its zero-version SDK/runtime inventories are explicitly **SYNTHETIC TEST DATA**, causing a deliberate runtime HOLD after successful Git gates. It never builds or invokes an oracle. The two allowed cases must reach that HOLD; the four rejected cases must stop at the expected source gate. The harness checks command argv/results, scoped receipts, HOLD reasons, absence of build/native output, shim call counts, and actual archive checksums. Its result hashes the runner DLL actually loaded. Session console logs are separate from finalized Session evidence.

The published source checksum manifest binds these helper inputs. Retained receipts describe the original `/tmp` run paths and are historical records, not instructions to execute evidence attachments.
