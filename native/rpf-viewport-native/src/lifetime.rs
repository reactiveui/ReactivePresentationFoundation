use crate::abi::{Status, BUDGET_EXCEEDED, INTERNAL_ERROR};
use std::sync::{
    atomic::{AtomicU32, AtomicU64, Ordering},
    Arc,
};

static NEXT_EPOCH: AtomicU32 = AtomicU32::new(1);
pub fn next_epoch() -> Result<u16, Status> {
    let mut epoch = NEXT_EPOCH.load(Ordering::Acquire);
    loop {
        if epoch > u16::MAX as u32 {
            return Err(INTERNAL_ERROR);
        }
        match NEXT_EPOCH.compare_exchange_weak(
            epoch,
            epoch + 1,
            Ordering::AcqRel,
            Ordering::Acquire,
        ) {
            Ok(_) => return Ok(epoch as u16),
            Err(current) => epoch = current,
        }
    }
}
pub struct Handles {
    pub epoch: u16,
    next: u64,
}
impl Handles {
    pub fn new(epoch: u16) -> Self {
        Self { epoch, next: 1 }
    }
    pub fn mint(&mut self, kind: u8) -> Result<u64, Status> {
        if self.next >= (1u64 << 44) {
            return Err(INTERNAL_ERROR);
        }
        let h = ((kind as u64) << 60) | ((self.epoch as u64) << 44) | self.next;
        self.next += 1;
        Ok(h)
    }
    pub fn accepts(&self, h: u64, kind: u8) -> bool {
        h >> 60 == kind as u64 && ((h >> 44) & 0xffff) == self.epoch as u64
    }
}
pub struct Budget {
    used: AtomicU64,
    limit: u64,
}
impl Budget {
    pub fn new(limit: u64) -> Arc<Self> {
        Arc::new(Self {
            used: AtomicU64::new(0),
            limit,
        })
    }
    pub fn used(&self) -> u64 {
        self.used.load(Ordering::Acquire)
    }
    pub fn reserve(self: &Arc<Self>, bytes: u64) -> Result<Charge, Status> {
        let mut used = self.used.load(Ordering::Acquire);
        loop {
            let next = used
                .checked_add(bytes)
                .filter(|n| *n <= self.limit)
                .ok_or(BUDGET_EXCEEDED)?;
            match self
                .used
                .compare_exchange_weak(used, next, Ordering::AcqRel, Ordering::Acquire)
            {
                Ok(_) => break,
                Err(current) => used = current,
            }
        }
        Ok(Charge {
            budget: self.clone(),
            bytes,
        })
    }
}
pub struct Charge {
    budget: Arc<Budget>,
    bytes: u64,
}
impl Drop for Charge {
    fn drop(&mut self) {
        self.budget.used.fetch_sub(self.bytes, Ordering::AcqRel);
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn generations_never_alias_other_contexts_or_retired_handles() {
        let mut a = Handles::new(next_epoch().unwrap());
        let mut b = Handles::new(next_epoch().unwrap());
        let old = a.mint(1).unwrap();
        let next = a.mint(1).unwrap();
        assert_ne!(old, next);
        assert!(!b.accepts(old, 1));
        assert!(!a.accepts(old, 2));
        assert_ne!(old, b.mint(1).unwrap());
    }
    #[test]
    fn retired_arcs_remain_budgeted_until_last_owner_releases() {
        let budget = Budget::new(32);
        let old = Arc::new(budget.reserve(24).unwrap());
        let frame = old.clone();
        drop(old);
        assert_eq!(budget.used(), 24);
        assert!(matches!(budget.reserve(16), Err(BUDGET_EXCEEDED)));
        drop(frame);
        assert_eq!(budget.used(), 0);
        assert!(budget.reserve(32).is_ok());
    }
}
