# Independent complex Menu validation

The orchestrator reran the full Skia suite: **159 passed, zero failed or skipped**, then executed the actual RPF.Sdk-generated shared sample through its separately built probe. [replay.sh.txt](replay.sh.txt) records the exact commands. All 829 source/build inputs, eight complete runtime inventories, two native targets, fourteen canonical shared files and twelve generated Page/BAML-related files pass before/after guards. Each runtime's complete file list is identical after execution.

The SDK sample confirms real generated Page execution, nested popup ownership, an in-place checked-state pixel change (36 pixels), exactly one collapsed activity visual, and all hosts closed. Its 256 worker notifications coalesce to one owner-thread query; one click executes on that same owner. Owner, item and popup weak references collect after teardown with zero retained subscriptions. Measurements and explicit limits are in sdk-probe/measurement.json.

The orchestrator visually inspected all five original sample images: the closed two-column control lab, Lab popup with Run arrow and separator, nested Run popup, and checked/unchecked View popups. The independent SDK replay reproduces those same five PNG hashes. These are deterministic CPU Skia renders of real sample roots, not native desktop screenshots or a Microsoft pixel oracle.

This replay validates the current feature against its exact frozen Binding prerequisites. It makes no speedup claim and does not establish full WPF Menu behavior or Windows/macOS execution.
