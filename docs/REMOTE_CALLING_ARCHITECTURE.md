# JPGStudios Voice — Remote calling architecture

## Product requirement
Employees must use JPGStudios Voice over normal internet service, without requiring Tailscale on each employee device. Employees authenticate with the existing JPGStudios employee portal first. SIP registration and incoming/outgoing calls remain disabled until authentication and telephone configuration are verified.

## Intended topology
Windows desktop (SIPSorcery client) → encrypted SIP signaling and protected audio → internet-facing **SBC / VoIP edge** → private FreePBX 17 (VM 101). The edge must authenticate and rate-limit clients, shield the PBX's management network, route registration and media properly, and enforce TLS signaling and SRTP media where supported.

**Do not forward FreePBX admin, AMI, ARI or unauthenticated SIP endpoints to the public internet. Do not reuse an HTTPS-only application port for raw SIP/RTP without a purpose-built gateway.**

## Steps before enabling live calling
1. Inspect actual FreePBX PJSIP transport, extension 1001, TLS/SRTP, external address, and firewall/NAT configuration; collect no SIP passwords in GitHub.
2. Decide on the SBC/edge endpoint, public DNS, TLS certificate, signaling port and negotiated media route (RTP/SRTP).
3. Configure least-privilege SIP credentials for each employee and server-side rate limits, abuse monitoring, registration limits and extension permissions.
4. Implement SIP registration lifecycle with SIPSorcery, authenticated portal session checks, reliable unregister on sign-out, timeout/reconnect, and detailed connection errors.
5. Implement outgoing/incoming calls, microphone/speaker integration, DTMF and device selection, then test two-way audio from an external network.
6. Implement contacts, voicemail and CDR through separate, authenticated FreePBX APIs; SMS uses the independently verified messaging gateway. SIP does not synchronize them automatically.

## Current status
Design/planning only: No SBC configured, no FreePBX network changes, no verified live calling. Keep UI offline until tested.

## Relevant upstream documentation
- https://github.com/sipsorcery-org/sipsorcery
- https://docs.asterisk.org/Configuration/Channel-Drivers/SIP/Configuring-res_pjsip/Configuring-res_pjsip-to-work-through-NAT/
- https://sangomakb.atlassian.net/wiki/spaces/FP/pages/12091689/FreePBX+Open+Source+-+Using+a+Remote+Extension+with+FreePBX+Asterisk
