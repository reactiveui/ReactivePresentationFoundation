//! Win32 publication policy, independent of FFI so contention and failures are reproducible.

pub(super) const OPEN_RETRIES: usize = 10;
pub(super) const RETRY_DELAY_MS: u64 = 10;

pub(super) enum Format {
    Standard(u32),
    Registered(String),
}

pub(super) struct Representation {
    pub format: Format,
    pub bytes: Vec<u8>,
    pub html: bool,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
#[repr(i32)]
pub(super) enum Stage {
    Register = -4,
    Owner = -5,
    Open = -6,
    Empty = -7,
    Write = -8,
    Close = -9,
}

#[derive(Debug, PartialEq, Eq)]
pub(super) struct Failure {
    pub stage: Stage,
    pub os_error: u32,
    pub format: Option<u32>,
    pub close_error: Option<u32>,
}

impl Failure {
    fn new(stage: Stage, os_error: u32, format: Option<u32>) -> Self {
        Self { stage, os_error, format, close_error: None }
    }
}

pub(super) trait ClipboardApi {
    fn register(&mut self, name: &str) -> Result<u32, u32>;
    fn owner(&mut self) -> Result<(), u32>;
    fn open(&mut self) -> Result<(), u32>;
    fn wait(&mut self, milliseconds: u64);
    fn empty(&mut self) -> Result<(), u32>;
    fn write(&mut self, format: u32, bytes: &[u8], html: bool) -> Result<(), u32>;
    fn close(&mut self) -> Result<(), u32>;
}

pub(super) fn publish(api: &mut impl ClipboardApi, records: &[Representation]) -> Result<(), Failure> {
    // Complete registration before changing existing clipboard contents.
    let mut formats = Vec::with_capacity(records.len());
    for record in records {
        formats.push(match &record.format {
            Format::Standard(format) => *format,
            Format::Registered(name) => api.register(name)
                .map_err(|error| Failure::new(Stage::Register, error, None))?,
        });
    }
    api.owner().map_err(|error| Failure::new(Stage::Owner, error, None))?;
    for attempt in 0..=OPEN_RETRIES {
        match api.open() {
            Ok(()) => break,
            Err(error) => {
                if attempt == OPEN_RETRIES {
                    return Err(Failure::new(Stage::Open, error, None));
                }
                api.wait(RETRY_DELAY_MS);
            }
        }
    }

    // One open, one empty, all formats, one close. Never retry destructive writes.
    let mut result = api.empty().map_err(|error| Failure::new(Stage::Empty, error, None));
    if result.is_ok() {
        for (record, format) in records.iter().zip(formats) {
            if let Err(error) = api.write(format, &record.bytes, record.html) {
                result = Err(Failure::new(Stage::Write, error, Some(format)));
                break;
            }
        }
    }
    if let Err(error) = api.close() {
        match &mut result {
            Ok(()) => result = Err(Failure::new(Stage::Close, error, None)),
            Err(failure) => failure.close_error = Some(error),
        }
    }
    result
}

#[cfg(test)]
mod tests {
    use super::*;

    #[derive(Default)]
    struct Fake {
        calls: Vec<String>,
        fail: Option<&'static str>,
        busy: usize,
        write_failure: Option<u32>,
        close_failure: bool,
    }

    impl Fake {
        fn call(&mut self, operation: &'static str) -> Result<(), u32> {
            self.calls.push(operation.to_owned());
            if self.fail == Some(operation) { Err(123) } else { Ok(()) }
        }
    }

    impl ClipboardApi for Fake {
        fn register(&mut self, name: &str) -> Result<u32, u32> {
            assert_eq!(name, "Rich Text Format");
            self.call("register").map(|()| 0xc001)
        }
        fn owner(&mut self) -> Result<(), u32> { self.call("owner") }
        fn open(&mut self) -> Result<(), u32> {
            self.calls.push("open".to_owned());
            if self.busy > 0 { self.busy -= 1; Err(5) } else { Ok(()) }
        }
        fn wait(&mut self, milliseconds: u64) {
            assert_eq!(milliseconds, 10);
            self.calls.push("wait".to_owned());
        }
        fn empty(&mut self) -> Result<(), u32> { self.call("empty") }
        fn write(&mut self, format: u32, bytes: &[u8], html: bool) -> Result<(), u32> {
            self.calls.push(format!("write:{format}"));
            assert_eq!(bytes, b"payload");
            assert_eq!(html, format == 0xc001);
            if self.write_failure == Some(format) { Err(8) } else { Ok(()) }
        }
        fn close(&mut self) -> Result<(), u32> {
            self.calls.push("close".to_owned());
            if self.close_failure { Err(6) } else { Ok(()) }
        }
    }

    fn records() -> Vec<Representation> {
        vec![
            Representation { format: Format::Standard(13), bytes: b"payload".to_vec(), html: false },
            Representation { format: Format::Registered("Rich Text Format".to_owned()), bytes: b"payload".to_vec(), html: true },
            Representation { format: Format::Standard(17), bytes: b"payload".to_vec(), html: false },
        ]
    }

    #[test]
    fn success_publishes_every_format_under_one_owned_open() {
        let mut api = Fake::default();
        assert_eq!(publish(&mut api, &records()), Ok(()));
        assert_eq!(api.calls, ["register", "owner", "open", "empty", "write:13", "write:49153", "write:17", "close"]);
    }

    #[test]
    fn pre_open_failures_preserve_contents_and_never_close_an_unopened_clipboard() {
        for (operation, stage, calls) in [
            ("register", Stage::Register, vec!["register"]),
            ("owner", Stage::Owner, vec!["register", "owner"]),
        ] {
            let mut api = Fake { fail: Some(operation), ..Fake::default() };
            assert_eq!(publish(&mut api, &records()), Err(Failure::new(stage, 123, None)));
            assert_eq!(api.calls, calls);
        }
    }

    #[test]
    fn contention_waits_and_succeeds_even_on_last_attempt() {
        for busy in [1, OPEN_RETRIES] {
            let mut api = Fake { busy, ..Fake::default() };
            assert_eq!(publish(&mut api, &records()), Ok(()));
            assert_eq!(api.calls.iter().filter(|call| *call == "open").count(), busy + 1);
            assert_eq!(api.calls.iter().filter(|call| *call == "wait").count(), busy);
            assert_eq!(&api.calls[2..2 + busy * 2], ["open", "wait"].repeat(busy));
            assert_eq!(api.calls.last().unwrap(), "close");
        }
    }

    #[test]
    fn exhausted_contention_is_bounded_and_never_empties_or_closes() {
        let mut api = Fake { busy: OPEN_RETRIES + 1, ..Fake::default() };
        assert_eq!(publish(&mut api, &records()), Err(Failure::new(Stage::Open, 5, None)));
        assert_eq!(api.calls.len(), 2 + OPEN_RETRIES * 2 + 1);
        assert_eq!(&api.calls[2..2 + OPEN_RETRIES * 2], ["open", "wait"].repeat(OPEN_RETRIES));
        assert_eq!(api.calls.last().unwrap(), "open");
    }

    #[test]
    fn empty_failure_stops_writes_and_closes_once_with_primary_error_preserved() {
        for close_failure in [false, true] {
            let mut api = Fake { fail: Some("empty"), close_failure, ..Fake::default() };
            let mut expected = Failure::new(Stage::Empty, 123, None);
            expected.close_error = close_failure.then_some(6);
            assert_eq!(publish(&mut api, &records()), Err(expected));
            assert_eq!(api.calls, ["register", "owner", "open", "empty", "close"]);
        }
    }

    #[test]
    fn each_write_failure_stops_later_formats_and_preserves_cleanup_failure() {
        for (index, format) in [13, 0xc001, 17].into_iter().enumerate() {
            for close_failure in [false, true] {
                let mut api = Fake { write_failure: Some(format), close_failure, ..Fake::default() };
                let mut expected = Failure::new(Stage::Write, 8, Some(format));
                expected.close_error = close_failure.then_some(6);
                assert_eq!(publish(&mut api, &records()), Err(expected));
                assert_eq!(api.calls.len(), 6 + index);
                assert_eq!(api.calls.last().unwrap(), "close");
                assert_eq!(api.calls[4 + index], format!("write:{format}"));
            }
        }
    }

    #[test]
    fn close_failure_is_reported_after_successful_publication() {
        let mut api = Fake { close_failure: true, ..Fake::default() };
        assert_eq!(publish(&mut api, &records()), Err(Failure::new(Stage::Close, 6, None)));
        assert_eq!(api.calls.len(), 8);
    }

    #[test]
    fn empty_packet_performs_an_owned_clear_without_registration_or_write() {
        let mut api = Fake::default();
        assert_eq!(publish(&mut api, &[]), Ok(()));
        assert_eq!(api.calls, ["owner", "open", "empty", "close"]);
    }
}
