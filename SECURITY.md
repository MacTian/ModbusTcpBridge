# Security Policy

## Supported Versions

Security fixes are applied to the latest release on `main`.

## Reporting

Please report vulnerabilities privately through GitHub Security Advisories.
Do not open a public issue containing exploit details, credentials, customer
network data, or unredacted packet captures.

## Deployment Guidance

Standard Modbus TCP has no authentication, encryption, or anti-replay
protection. Treat every Modbus TCP port as a trusted-network protocol.

- Place the bridge in a dedicated OT VLAN.
- Restrict outbound access to the configured source and target endpoints.
- Do not expose port 502 to the Internet.
- Use industrial VPN or a managed secure gateway for remote support.
- Run the Windows Service under a least-privilege account.
- Protect the JSON config and log directory with filesystem ACLs.
- Review dependency and container image updates regularly.

The project targets standard Modbus TCP. Modbus/TCP Security uses TLS on port
802 and is a separate deployment profile.
