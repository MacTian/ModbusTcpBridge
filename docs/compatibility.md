# Compatibility

## Tested In This Repository

- FluentModbus TCP server and client on loopback.
- FC03 holding-register reads.
- FC16 holding-register batch writes.
- 125-register reads split into 123 + 2 writes.
- Connection refusal, request timeout, retry, and status transitions in core tests.
- Runner lifecycle and reconnect-cache reset through deterministic fakes.

## What To Verify On Real Hardware

| Item | Why it matters |
| --- | --- |
| Address base | Manual values such as `40001` may correspond to protocol address 0 |
| Unit identifier | Direct TCP devices often use 0 or 255; gateways may use serial slave IDs |
| FC16 support | Some devices implement FC03 but reject FC16 |
| Maximum batch | A device may accept fewer than the protocol maximum of 123 |
| Request timeout | Slow PLC scans may need more than the default 3 seconds |
| Target ownership | Other controllers must not write the reserved target block |
| Exception codes | Illegal address, illegal value, and device busy require different responses |
| Network path | VLAN, firewall, NAT, and VPN devices can alter disconnect behavior |

## Reporting A Device

Open a compatibility issue with the vendor/model, firmware, Unit ID, supported
function codes, maximum batch size, address convention, and a redacted symptom
description. Never publish customer network information.
