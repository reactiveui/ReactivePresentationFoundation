# Resource dictionary source cycles

These RPF-only tests run in a separate process because WPF 10.0.13 does not provide a catchable result for every cycle: an independent read-only package probe terminated with a stack overflow for a two-part cycle. A read/write package instead raised a ZIP update-mode error before unbounded recursion.

The user selected explicit cycle rejection for RPF. The tests cover direct and two-part cycles, recovery after a rejected cycle, and repeated loading of a non-cyclic chain. They are isolated from the normal test assembly so a missing or regressed guard cannot terminate unrelated tests. All three analyzer-enabled tests pass on Windows and Linux; macOS has not been verified.
