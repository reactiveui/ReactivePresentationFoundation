// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Independently authored native navigation body streams inside Servo's request module.
use super::{BodyChunkRequest, BodyChunkResponse, BodySource, RequestBody};
use ipc_channel::ipc::{self, IpcReceiver, IpcSender};
use servo_base::generic_channel::GenericSharedMemory;
use std::sync::Arc;

/// Serializes retained bytes without requiring serde's reference-counted pointer feature.
pub fn serialize_bytes<S: serde::Serializer>(bytes: &Option<Arc<Vec<u8>>>, serializer: S) -> Result<S::Ok, S::Error> {
    serde::Serialize::serialize(&bytes.as_deref(), serializer)
}

/// Restores independently owned retained bytes from navigation metadata.
pub fn deserialize_bytes<'de, D: serde::Deserializer<'de>>(deserializer: D) -> Result<Option<Arc<Vec<u8>>>, D::Error> {
    let bytes: Option<Vec<u8>> = serde::Deserialize::deserialize(deserializer)?;
    Ok(bytes.map(Arc::new))
}

/// Creates a fresh request-body channel backed by independently retained bytes.
pub fn body_stream(bytes: Arc<Vec<u8>>) -> Result<RequestBody, String> {
    let length = bytes.len();
    let (sender, receiver) = ipc::channel().map_err(|error| error.to_string())?;
    std::thread::Builder::new().name("rpf-navigation-body".into()).spawn(move || {
        transmit_body(receiver, bytes);
    }).map_err(|error| error.to_string())?;
    Ok(RequestBody::new(sender, BodySource::Object, Some(length)))
}

/// Retains the owned source until all request-body channel references are released.
fn transmit_body(receiver: IpcReceiver<BodyChunkRequest>, bytes: Arc<Vec<u8>>) {
    let mut destination: Option<IpcSender<BodyChunkResponse>> = None;
    let mut transmitted = false;
    while let Ok(request) = receiver.recv() {
        match request {
            BodyChunkRequest::Connect(sender) => { destination = Some(sender); transmitted = false; }
            BodyChunkRequest::Extract(replay_receiver) => {
                let replay_bytes = bytes.clone();
                let _ = std::thread::Builder::new().name("rpf-navigation-replay".into()).spawn(move || {
                    transmit_body(replay_receiver, replay_bytes);
                });
            }
            BodyChunkRequest::Chunk => {
                let Some(destination) = &destination else { continue; };
                if !transmitted && !bytes.is_empty() {
                    if destination.send(BodyChunkResponse::Chunk(GenericSharedMemory::from_bytes(&bytes))).is_err() { continue; }
                }
                transmitted = true;
                let _ = destination.send(BodyChunkResponse::Done);
            }
            BodyChunkRequest::Done => { destination = None; }
            BodyChunkRequest::Error => { destination = None; }
        }
    }
}
