# Gates

Ordered work after Gate 0. Each gate is one small change, tested on Jun's Windows PC and a stock iPhone or iPad before the next gate starts. A gate passes only when every box in its checklist is true and the notes are written down (iOS version, Windows build, and, from Gate 2 on, the Wi-Fi PCI ID).

Nothing here is automated in GitHub. There is no Actions workflow. Logs stay on the PC.

Everyone-mode AirDrop is the target through Gate 6. Contacts Only is not part of these gates.

## Gate 0 — Scope and license

This repository. No device test.

Pass: a reviewer can point at the license (GPL-2.0-only), the list of nekodrop modules we will copy, the modules we will not copy, and the Gate 1 checklist below.

## Gate 1 — BLE advertisement

Windows Bluetooth LE only. The Wi-Fi driver is not touched. The iPhone is not expected to list the PC. Windfall's iOS 26 capture and nekodrop's beacon script agree on the shape: Apple company ID `0x004C`, type `0x05`, 18-byte payload. The advertisement wakes AWDL. It does not carry the file, and it does not name a different network.

### Checklist

- [ ] Record Windows version (`winver`), the Bluetooth adapter name from Device Manager, and the iPhone model and iOS version.
- [ ] Bluetooth is on. The PC and the phone are a few meters apart.
- [ ] Start the watcher before opening the phone's sheet. It logs BLE manufacturer advertisements and nothing else.
- [ ] On the iPhone: Share, AirDrop, **Everyone for 10 Minutes**.
- [ ] Within 30 seconds the log shows at least one advertisement with company ID `0x004C`, first payload byte `0x05`, and payload length 18.
- [ ] Close the AirDrop sheet. Within 30 seconds that advertisement stops, or its payload changes, and the log says so.
- [ ] Start the PC advertiser. The log shows the PC transmitting company ID `0x004C`, type `0x05`, length 18. Stop it. The transmission stops.
- [ ] While both programs run, Resource Monitor or `Get-NetTCPConnection` shows no TCP connection owned by them. Wi-Fi still uses the inbox driver (`Get-NetAdapter` before and after).
- [ ] Write the log excerpt and the three version strings into the gate's notes.

Fail the gate if the only matching advertisements are ones the tool itself just transmitted, or if identifying the phone's advertisement requires joining a Wi-Fi network.

## Gate 2 — AWDL on one supported card

One card from the table in the README, whichever is in Jun's PC. On demand: take the card, bring up `awdl0`, see the phone as an AWDL peer, give the card back.

The radio process is GPL-2.0-only. `awdld` is a separate GPL-3.0-or-later process. They talk over the MIT pipe header.

### Checklist

- [ ] Record the PCI vendor and device ID (`VEN_xxxx&DEV_xxxx` in Device Manager) and confirm it is one row of the README table. Stop if it is not.
- [ ] Record `Get-NetAdapter` and the bound driver name before the run.
- [ ] If this card is the PC's only path to the network, plug in Ethernet or accept that the network is down until restore. Write down which.
- [ ] Start the proxy and the radio. Firmware loads. The log shows a listener on channel 6, 44, or 149.
- [ ] `awdld` creates `awdl0` with a link-local IPv6 address. `Get-NetIPAddress -InterfaceAlias awdl0` shows it.
- [ ] Open the iPhone AirDrop sheet, Everyone for 10 Minutes. The log shows an AWDL peer while the sheet is open, and drops it after the sheet has been closed for about a minute.
- [ ] Exit the program. The inbox driver is bound to the card again. `Get-NetAdapter` matches the "before" notes, aside from a new DHCP lease if the link bounced. Wi-Fi reconnects, or the documented restore command brings it back. Run this stop/start twice.
- [ ] If the card does not come back, stop and fix restore before any later gate. Do not leave the machine on the proxy driver.

Pass does not include a file transfer, and it does not include the PC appearing in the phone's sheet.

## Gate 3 — mDNS on awdl0

Browse and announce `_airdrop._tcp.local` on `awdl0` only.

### Checklist

- [ ] Gate 2 is up: `awdl0` has a link-local IPv6 address and an AWDL peer while the iPhone sheet is open.
- [ ] The browser is bound to `awdl0`. It resolves the phone's `_airdrop._tcp` service to an IPv6 address on `awdl0`. The log includes the instance name and the port.
- [ ] The same browse bound to the infrastructure Wi-Fi adapter does not return that service. This is the check that we are not talking to the phone through the access point.
- [ ] The PC announces its own `_airdrop._tcp` service on `awdl0`, with the computer name we chose. A capture or the engine log shows the PTR, SRV, and TXT on `awdl0`.
- [ ] Stop the stack. The card returns to the inbox driver, as in Gate 2.

The iPhone sheet still does not have to list the PC. Listing the PC is Gate 4, because the phone asks `/Discover` over HTTPS before it draws a row.

## Gate 4 — Receive from the iPhone

The phone sends a file to the PC. The PC asks first.

### Checklist

- [ ] AirDrop on the phone is Everyone for 10 Minutes. The PC is receiving, with a prompt. There is no "accept everything" switch.
- [ ] The phone's AirDrop sheet shows the PC under the name configured in Gate 3.
- [ ] Send one photo. The PC shows a prompt naming the sender. Accept. The file is in the chosen folder, the byte size matches, and the photo opens.
- [ ] Decline a second send. No new file appears in the folder.
- [ ] Send one file of about 5 MB. Accept. Size matches, and a copy back to the phone or a hash written down before sending matches.
- [ ] The engine log shows `/Discover`, `/Ask`, and `/Upload` from an address on `awdl0`.
- [ ] Disconnect Ethernet and any other adapter that reaches the internet. Repeat the small photo once. It still completes. Reconnect afterwards.
- [ ] Stop the stack. The inbox Wi-Fi driver is back.

## Gate 5 — Send to the iPhone

### Checklist

- [ ] The PC lists the phone by the name in Settings, General, About.
- [ ] Send one JPEG. The phone prompts. Accept. The photo is intact.
- [ ] Send one file of about 5 MB. Accept. Size matches.
- [ ] Send one small file and decline it on the phone. The PC reports the decline and returns to idle. It does not need a reboot or a radio restart.
- [ ] Receive one photo (Gate 4), then send one JPEG, without restarting the radio between them.
- [ ] Stop the stack. The inbox Wi-Fi driver is back.

## Gate 6 — Hardening

The transfer already works. This gate locks the behavior we will keep.

### Checklist

- [ ] Ten start/stop cycles. After each stop the inbox driver is bound and Wi-Fi reconnects. Any cycle that fails the restore fails the gate.
- [ ] The HTTPS listener accepts connections on `awdl0` link-local addresses only. A connection to that port on the infrastructure IPv4 address is refused. Windows Firewall shows the rule.
- [ ] A send from a phone set to Everyone requires the prompt. Nothing is written before Accept.
- [ ] The process list and a packet capture during an idle minute show no connection to GitHub, Apple, or any other host on the internet. Bluetooth and AWDL to the phone are the traffic.
- [ ] The tree contains no `.github/workflows` and no updater.
- [ ] README limitations match what this PC actually did: card, on-demand only, Everyone mode only.

Contacts Only, the Explorer context menu, and concurrent Wi-Fi (station MAC plus TAP, staying on the access point during AirDrop) are separate later gates. They are not required for Gate 6, and they do not start until Gate 6 has passed.

## What Jun writes down each time

- Date, Windows build, iPhone model, iOS version.
- From Gate 2: PCI ID, inbox driver name before and after, whether Ethernet was connected.
- Pass or fail, and the log lines that show the pass condition (one advertisement, one peer, one `/Upload`, one restore).
- Anything the checklist did not mention, in one paragraph. That paragraph is the input to the next gate, not a reason to skip a failed box.
