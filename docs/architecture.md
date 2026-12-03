# Architecture

## Runtime Components

```text
WinForms App / Worker
        |
        v
  BridgeRunner
   |    |    |
   |    |    +--> BridgeStatus / counters
   |    +-------> BridgePoller
   |                  |
   |                  +--> source IBridgeClient (FC03)
   |                  +--> target IBridgeClient (FC16)
   |
   +--> BridgeOptionsStore + IBridgeLogger
```

## Cycle

1. Ensure source and target are connected.
2. Read `RegisterCount` holding registers from the source.
3. Compare the source snapshot with the last fully written snapshot.
4. If unchanged and `WriteOnChange` is enabled, complete without a write.
5. Split the snapshot into `WriteBatchSize` batches, capped by validation at 123.
6. Write each batch using FC16.
7. Advance the snapshot only after every batch succeeds.
8. Publish status and counters.

## Failure Handling

- Connection and protocol exceptions are retried `RetryCount` times after the
  initial attempt.
- Retry delay is `RetryBackoffMs * attempt`.
- After a failed cycle, both clients disconnect and the write cache resets.
- A reconnect or periodic `FullResyncIntervalMs` interval resets the write cache
  so a restarted target cannot remain stale when source values are static.
- The outer loop applies capped exponential delay between failed cycles.
- Cancellation stops the loop without abandoning request timeout handling.

## Concurrency

- `BridgeRunner` serializes cycles with a semaphore.
- Start/stop transitions are serialized by a lifecycle semaphore.
- `FluentModbusBridgeClient` serializes connect/read/write/disconnect.
- UI events marshal status and log callbacks back to the WinForms thread.

## Ownership

The target register block is exclusive to this bridge during operation. The
project intentionally does not resolve competing controller writes. Deployments
that require shared ownership must add an external arbitration protocol.
