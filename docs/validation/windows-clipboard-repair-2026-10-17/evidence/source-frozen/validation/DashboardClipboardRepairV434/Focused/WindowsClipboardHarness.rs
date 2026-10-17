//! The canonical run is `cargo test --locked clipboard::` in native/rpf-window.
//! A standalone rustc --test run must pass the real clipboard_rs and image rlibs
//! with --extern and their dependency directory with -L dependency=... .
//! This includes actual packet preparation, codecs, adapter and policy; test
//! doubles replace only Win32 syscall addresses.
#![deny(warnings)]

#[path = "../../../native/rpf-window/src/clipboard/windows_transaction.rs"]
mod windows_transaction;
#[path = "../../../native/rpf-window/src/clipboard/windows_api.rs"]
mod windows_api;
#[path = "../../../native/rpf-window/src/clipboard/windows_packet.rs"]
mod windows_packet;
