# Dispatcher shutdown

Portable `System.Windows.Threading.Dispatcher` exposes `ShutdownStarted` and `ShutdownFinished` for resources owned by its thread. Call `InvokeShutdown()` on that owner thread. A foreign-thread call throws `InvalidOperationException` before changing shutdown state or invoking lifecycle handlers.

Shutdown runs synchronously in this order:

1. Set `HasShutdownStarted` and reject new queued work.
2. Invoke the captured `ShutdownStarted` handlers on the owner thread. `HasShutdownFinished` is still false.
3. Abort pending immediate and delayed operations, release their callbacks, cancel their tasks, and stop registered timers.
4. Set `HasShutdownFinished`, then invoke the captured `ShutdownFinished` handlers on the owner thread.
5. Clear both lifecycle event subscriptions, releasing their captured owners.

Use `ShutdownStarted` for synchronous owner-resource cleanup. Queuing more work from that handler already throws because shutdown has started. Use `ShutdownFinished` when cleanup must observe completed shutdown state.

Each phase attempts every captured handler in registration order. A handler exception does not skip another owner's cleanup or the later shutdown phase. After cleanup and subscription retirement, `InvokeShutdown()` rethrows the first original handler exception; later handler failures do not replace it. If the call throws a handler exception, `HasShutdownFinished` is still true and pending work has already been reclaimed.

Repeated and reentrant `InvokeShutdown()` calls return once shutdown has started, so the two phases run once. References to aborted operations can outlive shutdown; lifecycle delegates and pending operation callbacks are released by shutdown. Explicit references held by application code retain their normal lifetime.

This guide covers portable lifecycle events and synchronous `InvokeShutdown()`. Applications selecting the `WindowsWpf` backend continue to use Microsoft WPF.
