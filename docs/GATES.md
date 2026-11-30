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

## Gate 2 — RTL8812BU USB on DESKTOP-CCHBDMT

Feasibility only. No radio code in this change.

The only working Wi-Fi on the test PC is a TP-Link USB adapter, `USB\VID_2357&PID_012E`. Windows binds `netrtwlanu.inf` / `rtwlanu.sys` 1030.52.1216.2025 (01/09/2026) and names the device U2_RTL8812bu (RTL8812BU, 802.11ac). The internal Qualcomm Atheros QCA9377 is broken. Do not touch it.

**Verdict: risky.** OpenIPC devourer at `bb801c340697` is GPL-2.0 and already talks to this generation from user mode with libusb on Windows. Its README lists RTL8812BU as a 1T1R cut of the RTL8822B die that uses the RTL8822BU code (`src/jaguar2/`, chip-id `0x0a`). The factory selects that code from the chip-id, so PID `012E` does not have to be in a table if the chip reads as `0x0a`. The measured sibling is the Archer T3U, RTL8822BU, `2357:012d`, with on-air TX figures on channel 6 and channel 149. RTL8812BU itself is marked not benchmarked. Nobody has published an AWDL capture on `2357:012E`. Linux `rtw88` and `88x2bu` can do monitor mode in the kernel; they are not a Windows user-mode driver. kismet `userspace-wifi` ports `rtw88` onto libusb for Linux and macOS, not Windows, and its repo license is unset.

Gate 2 does not bring up `awdl0` and does not transfer a file. The iPhone is not expected to list the PC.

### Internet while AirDrop is running

(a) **One adapter, the first version.** Taking `2357:012E` off `rtwlanu.sys` drops Wi-Fi internet for the whole time the tool holds it. Give-back to the Realtek driver is what restores internet. That is the expected behaviour of the first version. The adapter has been seen Disconnected; a live association drops the same way. If the test needs a network, plug in Ethernet or phone USB tethering before the driver swap. The QCA9377 is not a backup.

(b) **Station and AWDL on this one chip.** Not the first version, and not something to wait on. The 8812BU has one radio. An access point sits on one channel; AWDL moves among channels 6, 44, and 149. devourer documents a fast retune of about 2.5 ms on the 8822BU sibling, which is in range of an AWDL slot, but it does not associate to an AP, hold WPA keys, and follow an AWDL schedule at the same time. Building that is a new scheduler plus a station stack, on a chip with no published measurement. Revisit only after raw receive works, and only if a second adapter is unacceptable.

(c) **Two adapters.** This is the honest daily-use answer. Leave the TP-Link on the Realtek driver for internet. Put WinUSB on a second stick and use only that stick for AirDrop. Buy a chip devourer has already measured, not another unbenchmarked 8812BU:

- TP-Link Archer T3U, RTL8822BU, USB `2357:012d`. Same Jaguar2 code as the 8812BU. Measured on channel 6 and channel 149.
- A generic RTL8812AU stick, USB `0bda:8812`. Older 2T2R part, also measured in devourer, often cheaper used.

**Recommendation.** Ship the first AirDrop as (a): this PC has only one working radio, so internet drops during AirDrop and returns on give-back. For daily use where the network must stay up, buy the Archer T3U (or an `0bda:8812`) and use (c). Do not build (b) in Gate 2.

### Checklist

Record, before any swap, from an elevated PowerShell:

```
Get-PnpDevice | Where-Object InstanceId -like 'USB\VID_2357&PID_012E*' | Format-List
Get-NetAdapter | Format-Table Name, Status, InterfaceDescription, DriverFileName
pnputil /enum-drivers
```

Write down the Published Name whose Original Name is `netrtwlanu.inf`. That file is the restore.

- [ ] Ethernet or phone USB tethering is up if the PC must stay online. Otherwise accept that Wi-Fi is gone until restore. The adapter may already show Disconnected.
- [ ] Install WinUSB for `2357:012E` only. Zadig: Options → List All Devices, select the device whose USB ID is `2357 012E`, target driver WinUSB, Install. The Realtek Wi-Fi entry leaves `Get-NetAdapter`. `Get-PnpDevice` shows WinUSB. The QCA9377 is untouched.
- [ ] The tool opens the device with libusb, prints chip-id `0x0a`, and receives raw 802.11 frames on channel 6, then 44 or 149. If the chip-id is not `0x0a`, stop and restore. Do not keep going on the wrong die.
- [ ] On the iPhone 14 Pro (iOS 27.2.1), set AirDrop to Everyone for 10 Minutes and leave the share-sheet AirDrop picker open. The log shows at least one received frame classified as an AWDL action frame, with channel and RSSI. Control Center alone must still show no such frame.
- [ ] Dismiss the picker. New AWDL action lines stop.
- [ ] Exit the tool so it releases the USB device.
- [ ] Put `rtwlanu.sys` back. Device Manager → the WinUSB device → Update driver → Browse → pick the saved `netrtwlanu.inf`. Or, elevated:

```
pnputil /delete-driver oem<WinUSB>.inf /uninstall /force
pnputil /add-driver <saved path>\netrtwlanu.inf /install
pnputil /scan-devices
```

- [ ] `Get-NetAdapter` shows the TP-Link again, driver file `rtwlanu.sys`. It returns to Disconnected, or it reconnects if a profile was active. Run swap and restore twice before any longer test. A failed restore stops the gate.

Pass is that receive line plus two clean give-backs. No file transfer. No `awdl0`.

## Card gates 7–13

These are built-in cards, after Gates 3–6 have passed on the radio that got through Gate 2. Gate 14 (Intel AX201) is the same kind of gate. The pass criterion is on-demand AWDL on that PCI ID: `awdl0` comes up, an AWDL peer appears while the iPhone's share-sheet AirDrop picker is open, the inbox driver is restored, then one photo is received and one JPEG is sent, on iOS 27.2.1. The USB WinUSB steps in Gate 2 do not apply here.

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
