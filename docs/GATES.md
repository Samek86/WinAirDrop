# Gates

Ordered work after Gate 0. Each gate is one small change, tested on Jun's Windows PC and an iPhone on iOS 27.2.1 before the next gate starts. A gate passes only when every box in its checklist is true and the notes are written down (Windows build, iOS version, and, from Gate 2 on, the Wi-Fi PCI ID).

Decisions from 2026-12-01: the license stays GPL-2.0-only. BLE, mDNS, HTTPS, the transfer, the service, and the UI are C# on .NET 8. The radio stays C/C++ behind the MIT `radio_link.h` pipe. Python is not shipped. Built-in Intel, MediaTek, and Realtek cards are in scope, one card per gate.

Nothing here is automated in GitHub. There is no Actions workflow. Logs stay on the PC.

Everyone-mode AirDrop is the target through Gate 6. Contacts Only is not part of these gates. The test phone is iOS 27.2.1.

## Gate 0 — Scope and license

This repository. No device test.

Pass: a reviewer can point at the license (GPL-2.0-only), the list of nekodrop modules we will copy, the modules we will not copy, and the Gate 1 checklist below.

## Gate 1 — BLE advertisement

Windows Bluetooth LE only, in the .NET 8 console tool. The Wi-Fi driver is not touched. The tool opens no TCP socket. The iPhone is not expected to list the PC.

Apple manufacturer data (company ID `0x004C`) is a sequence of records: `type`, `length`, `value`. AirDrop is type `0x05` and the measured value length is `0x12` (18). The value has no channel, address, or other transport. It wakes AWDL.

What iOS 27 may change, from Windfall's notes at `61922d5c876a` and the device notes below:

- iOS 26.6 measured an 18-byte value, version `0x03`, and a 4-byte prefix. winawdl's advertiser still sends version `0x01` and eight zero prefix bytes. Both are the same record type.
- iOS 27.2.1 on the test iPhone uses that same layout and version `0x03`. See the device notes.
- On iOS 27.0 the `/Ask` preview grew to about 127–215 KB, from about 30–70 KB on iOS 26.6. That matters at Gate 4, not here.
- A report that iOS 27 makes AirDrop much faster was not reproduced on Windfall's monitor-mode AX211. Card gates measure speed on our radios. We do not assume that number.

### Checklist

Run from a clone of this branch, with the .NET 8 SDK installed. Bluetooth on. Phone on iOS 27.2.1, a few meters away. Record `winver` and the Bluetooth adapter name from Device Manager.

```
dotnet test
dotnet run -f net8.0-windows10.0.19041.0 --project src/WinAirDrop.Beacon -- watch
```

`dotnet test` passes before the phone is involved. Leave `watch` running. Every 10 seconds it prints `stats apple_records=<n> airdrop_records=<n>`. Other Apple records can arrive while `airdrop_records` stays 0. Type `05` is the AirDrop count.

Control Center **Everyone for 10 Minutes** does not emit type `05`. The beacon starts when the share sheet's AirDrop picker (the target grid) is on screen, and it stops when that picker is dismissed.

- [ ] Set AirDrop to Everyone for 10 Minutes in Control Center. With the share sheet closed, confirm type `05` stays at 0.
- [ ] Open the share sheet and leave the AirDrop picker on screen.
- [ ] Within 30 seconds a line like this appears. RSSI, `prefix`, and `hashes` will differ. Write down `version`:

```
2026-12-01T15:04:12.018Z rx company=004C type=05 declared_length=18 rssi=-62 truncated=0 version=03 prefix=aabbccdd00000000 hashes=1122334455667788 tail=00 raw=0512aabbccdd0000000003112233445566778800
```

- [ ] Dismiss the share sheet. Within 30 seconds the `rx` lines stop, or a later `rx` line has a different `version`, `prefix`, or `hashes`.
- [ ] Stop `watch` with Ctrl+C. It prints `watch stop`. Then:

```
dotnet run -f net8.0-windows10.0.19041.0 --project src/WinAirDrop.Beacon -- advertise --seconds 30
```

- [ ] The PC prints `adv start company=004C type=05 declared_length=18` and `adv status=Started`. `raw` begins with `0512`. Default `version` is `03` (the iOS 26.6 measurement). `--version 01` is the older winawdl bytes.
- [ ] On the iPhone, nRF Connect (Scanner) shows a device whose manufacturer data is Apple `0x004C` and whose data bytes equal the `raw` hex. They begin `05 12`.
- [ ] After 30 seconds the tool prints `adv stop`. nRF Connect stops seeing that record.
- [ ] Resource Monitor or `Get-NetTCPConnection -OwningProcess <pid>` shows no TCP connection owned by `winairdrop-beacon`. `Get-NetAdapter` is unchanged and the inbox Wi-Fi driver is still bound.
- [ ] Paste `dotnet test` result, one `rx` line, and one `adv start` line into the gate notes, including the phone's `version` byte.

`raw` is the manufacturer data after the company ID, which is what nRF Connect lists under Apple (`0x004C`).

Fail the gate if the only type `05` lines are the tool's own advertisement, or if seeing the phone requires joining a Wi-Fi network. Control Center alone producing zero type `05` records is the expected negative check, not a failure.

### Device notes (2026-12-01, ~02:40 JST)

DESKTOP-CCHBDMT, Windows 10 19045, Bluetooth Qualcomm Atheros QCA9377, .NET SDK 8.0.427. iPhone 14 Pro, iOS 27.2.1. Not a pass: nRF Connect has not seen the PC advertisement.

- `dotnet test`: 10 passed.
- `advertise --seconds 10`: `adv start company=004C type=05 declared_length=18 version=03 prefix=0000000000000000 hashes=3efb3abf7d006d37 tail=00 raw=05120000000000000000033efb3abf7d006d3700`, then `adv status=Started error=Success`, then `adv stop`.
- Control Center Everyone for 10 Minutes, picker closed: 0 type `05`, 66 other Apple records in about 90 seconds.
- Picker open: first `rx` at 17:41:25Z, `rx company=004C type=05 declared_length=18 rssi=-40 truncated=0 version=03 prefix=4039489600000000 hashes=b4b7011bd36fccdb tail=00 raw=0512403948960000000003b4b7011bd36fccdb00`. 127 records, all that shape. iOS 27.2.1 is version `03`, same layout as iOS 26.6.
- Picker closed: last `rx` 17:42:26Z. `airdrop_records` stayed 127 for 40 seconds after that.
- The iPhone showed no share targets. Expected until an AWDL gate.

## Gate 2 — AWDL on the test PC's card

Not started. The Wi-Fi adapter in DESKTOP-CCHBDMT is unknown. Do not write radio code until Jun reports the adapter name and PCI ID (`VEN_` / `DEV_` from Device Manager).

Proposed scope once that ID is known: on-demand AWDL for that card only, against the same iPhone 14 Pro on iOS 27.2.1, with the share-sheet AirDrop picker open. If the ID is a row in the README matrix, that row is the first card gate. AX201 (`8086:02F0` `06F0` `34F0` `3DF0` `4DF0` `43F0` `A0F0`) stays a later gate when the PC is a different row. If the ID is not in the matrix, stop.

The radio process is GPL-2.0-only. `awdld` is a separate GPL-3.0-or-later process. They talk over the MIT pipe header. Pass is an AWDL peer on `awdl0` and the inbox driver restored. No file transfer, and the phone is not expected to list the PC.

### Checklist

- [ ] Record the PCI vendor and device ID (`VEN_xxxx&DEV_xxxx` in Device Manager) and confirm it is one row of the README table. Stop if it is not.
- [ ] Record `Get-NetAdapter` and the bound driver name before the run.
- [ ] If this card is the PC's only path to the network, plug in Ethernet or accept that the network is down until restore. Write down which.
- [ ] Start the proxy and the radio. Firmware loads. The log shows a listener on channel 6, 44, or 149.
- [ ] `awdld` creates `awdl0` with a link-local IPv6 address. `Get-NetIPAddress -InterfaceAlias awdl0` shows it.
- [ ] Set AirDrop to Everyone for 10 Minutes, then open the share sheet and leave the AirDrop picker on screen. Control Center alone does not send the beacon. The log shows an AWDL peer while the picker is open, and drops it after the picker has been closed for about a minute.
- [ ] Exit the program. The inbox driver is bound to the card again. `Get-NetAdapter` matches the "before" notes, aside from a new DHCP lease if the link bounced. Wi-Fi reconnects, or the documented restore command brings it back. Run this stop/start twice.
- [ ] If the card does not come back, stop and fix restore before any later gate. Do not leave the machine on the proxy driver.

Pass does not include a file transfer, and it does not include the PC appearing in the phone's sheet.

## Card gates 7–13

Each gate is one card, after Gates 3–6 have passed on the first card. The pass criterion is the Gate 2 checklist on that PCI ID, then one photo received and one JPEG sent, on iOS 27.2.1.

| Gate | Card | PCI IDs |
|---|---|---|
| 7 | Intel AX200 | `8086:2723` |
| 8 | Intel AX210 | `8086:2725` |
| 9 | Intel AX211 | `8086:7AF0` `7A70` `51F0` `51F1` `54F0` `7F70` |
| 10 | Realtek RTL8852CE | `10EC:C852` |
| 11 | MediaTek MT7902 | `14C3:7902` |
| 12 | MediaTek MT7925 | `14C3:7925` |
| 13 | MediaTek MT7922 / AMD RZ616 | `14C3:7922` `0616` |

Intel AX203, 9560/9462, BE200, Realtek RTL8852BE / RTL8851BE, and MediaTek MT7921 get a gate each when their backend is in the tree. Qualcomm and Broadcom stay out.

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
