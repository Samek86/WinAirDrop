# WinAirDrop

WinAirDrop is a Windows program for bidirectional AirDrop with a stock iPhone or iPad. The phone runs no extra app. The only protocols on the wire are the ones AirDrop itself uses: Bluetooth LE for the wake advertisement, AWDL (Apple Wireless Direct Link) for the Wi-Fi link, and HTTPS for the file transfer (`/Discover`, `/Ask`, `/Upload`).

This repository is at Gate 0. It holds the scope, the license, and the test gates. It does not yet contain protocol code.

## Goal

A Windows 10 (2004 or later) or Windows 11 x64 PC exchanges files in both directions with a real iPhone or iPad:

1. The PC shows up in the iPhone's AirDrop sheet, and a file sent from the phone lands on the PC only after the person at the PC accepts it.
2. A file sent from the PC shows up on the iPhone, and the phone accepts or declines it.

The first target mode is **Everyone for 10 Minutes**. Contacts Only needs an Apple-issued identity and is a later gate.

AirDrop's file transfer is bound to the AWDL interface (`awdl0`), a link-local IPv6 network. mDNS for `_airdrop._tcp` and the HTTPS listener run on that interface.

## Proposed architecture

User-mode code owns the protocol. A kernel Wi-Fi driver is not part of the plan.

```
iPhone / iPad
  BLE manufacturer advertisement (Apple company ID 0x004C, type 5)
  AWDL on 802.11 channels 6, 44, or 149
  HTTPS on awdl0
        |
        v
user session, C# on .NET 8
  BLE advertise + scan     Windows.Devices.Bluetooth.Advertisement
  AirDrop engine           mDNS and HTTPS, a C# port of the MIT engine
        |  pipe
        v
awdld.exe                  separate process, GPL-3.0-or-later (OWL via winawdl)
  Wintun interface awdl0   prebuilt DLL, Wintun's own license
        |  pipe / shared memory  (radio_link.h is MIT; this is the native boundary)
        v
radio process              GPL-2.0 C/C++, not linked into the C# assembly
  Intel iwx | MediaTek mt76 port | Realtek devourer
        |  IOCTL
        v
UMDF register proxy        MIT. Maps the NIC's PCI BAR into the radio process.
        |
        v
built-in PCIe / CNVi Wi-Fi card
```

The first working mode is **on demand**. The program takes the built-in card from the inbox driver, runs AirDrop, and gives the card back when it exits. Infrastructure Wi-Fi on that card is down during the transfer. A second adapter or Ethernet can keep the PC online. Concurrent mode (the same card stays associated to an access point while AWDL runs) is a later, optional gate. nekodrop already does concurrent mode in user space, with a TAP adapter for the station traffic. That code stays unused until on-demand AirDrop is reliable.

### Why a small UMDF driver, and why not a kernel driver

An ordinary Win32 process cannot map the Wi-Fi function's registers while Windows' inbox miniport owns it. The UMDF register proxy does only that job: it binds the PCI function and relays register reads and writes. The firmware boot, the AWDL listener, and frame injection run in the user-mode radio process. nekodrop and winawdl both ship this proxy. It does not require test signing, and it does not require Secure Boot to be off; the installer signs the UMDF driver on the PC.

nekodrop's `kdriver/` is a shelved KMDF + WiFiCx miniport. Its purpose is to keep a Windows Wi-Fi UI while the card is also doing AWDL. Development builds of that driver need test signing and Secure Boot off. AirDrop does not need it. WinAirDrop does not import `kdriver/`.

### Why the AWDL daemon is a separate process

The radio code we plan to reuse is GPL-2.0-only. OWL is GPL-3.0-or-later. Those two licenses cannot be combined in one binary. winawdl and nekodrop already keep `awdld` as its own process and talk to the radio over a pipe. WinAirDrop will do the same. The shared header `radio_link.h` is MIT so each process may include it.

This split is the same one those projects publish. It is not a ruling that a pipe always makes two programs "mere aggregation." If a later review treats the pair as one work, we stop copying and either rewrite the AWDL side or change the license plan. We will not link OWL into the radio executable in the meantime.

## Language

Confirmed 2026-12-01. C# on .NET 8 owns BLE, mDNS, the HTTPS receiver and sender, the transfer, the Windows service, and the UI.

winawdl `airdrop/` is MIT Python and is the behavior reference for that engine. We port it to C#. The product does not ship Python and does not require a Python install.

The radio stays C and C++ under GPL-2.0-only, in its own process. The C# service does not link those objects. The boundary is the MIT pipe header `radio_link.h`: frames, channel, and link status. `awdld` stays a separate GPL-3.0-or-later process.

## Target Wi-Fi cards

The goal is every built-in Intel, MediaTek, and Realtek card that already has a user-mode AWDL backend upstream. Each card is its own gate, in the order below. WinAirDrop has not re-measured any of them. Status is the upstream report at the commits in [docs/UPSTREAM.md](docs/UPSTREAM.md).

Gate 2 on the test PC (DESKTOP-CCHBDMT) is the TP-Link USB adapter `USB\VID_2357&PID_012E`. The installed Realtek driver names it U2_RTL8812bu (RTL8812BU). The internal Qualcomm QCA9377 on that PC is broken and stays out. Built-in AX201 is still the first built-in card we would bring up, renumbered to gate 14 so gates 7–13 do not move. Protocol gates 3–6 run on whichever radio passes Gate 2.

| Gate | Card | ID | Upstream report | Backend |
|---|---|---|---|---|
| 2 | TP-Link USB, RTL8812BU | `USB\VID_2357&PID_012E` | Not run by us. OpenIPC devourer (`bb801c340697`, GPL-2.0) lists RTL8812BU as an unbenchmarked 1T1R cut of RTL8822B and drives it in user mode over libusb, including on Windows. The measured sibling is RTL8822BU (Archer T3U, `2357:012d`) on channels 6, 36, and 149. Verdict: risky. See [docs/GATES.md](docs/GATES.md) | devourer Jaguar2, not written yet |
| 14 | Intel Wi-Fi 6 AX201 | `8086:02F0` `06F0` `34F0` `3DF0` `4DF0` `43F0` `A0F0` | nekodrop author, two-way | `iwxradio` |
| 7 | Intel Wi-Fi 6 AX200 | `8086:2723` | nekodrop user reports | `iwxradio` |
| 8 | Intel Wi-Fi 6E AX210 | `8086:2725` | nekodrop user reports | `iwxradio` |
| 9 | Intel Wi-Fi 6E AX211 | `8086:7AF0` `7A70` `51F0` `51F1` `54F0` `7F70` | nekodrop user reports | `iwxradio` |
| 10 | Realtek RTL8852CE | `10EC:C852` | winawdl author; nekodrop community report of about 24.5 MB/s | devourer. No station MAC |
| 11 | MediaTek MT7902 | `14C3:7902` | nekodrop author, two-way | `mtradio` |
| 12 | MediaTek MT7925 | `14C3:7925` | nekodrop, tested with an iPad | `mtradio` |
| 13 | MediaTek MT7922 / AMD RZ616 | `14C3:7922` `0616` | nekodrop, on-demand two-way reported | `mtkradio` |

A card is supported in WinAirDrop only after its gate passes. None have started.

Later gates, not numbered until a backend is in the tree: Intel AX203 and 9560/9462 on the AX201-class IDs (nekodrop: built-in, untested), Intel BE200 (experimental upstream), Realtek RTL8852BE / RTL8851BE (planned upstream, not done), MediaTek MT7921 / RZ608 (experimental, untested on hardware). Qualcomm (WCN6855, WCN7850) and Broadcom built-in cards have no user-mode AWDL path in the projects we reviewed. They stay out. Intel Wireless-AC 9260 and the older `iwm` 9560 IDs (`9DF0`, `A370`) stay out.

Known limits, carried over from those reports:

- MediaTek concurrent mode, where it exists, is 5 GHz only. Card gates are on-demand. Concurrent mode is a later gate of its own.
- On demand, the radio in use leaves its inbox driver for the duration. Every card gate checks that the original driver is bound again on exit.
- On DESKTOP-CCHBDMT the TP-Link is the only working Wi-Fi. While Gate 2 owns it, that PC has no Wi-Fi internet. A second USB adapter is the way to keep internet up during AirDrop. See the Gate 2 note in [docs/GATES.md](docs/GATES.md).
- WirDrop's MIT Apple ID flow remains a Contacts Only reference, later. Its USB radios (ipTIME BE6500UA, Archer T3U Nano) are a different stack.

Firmware for Intel and MediaTek is not open source. A later gate may ship a blob beside its own license and a hash. Firmware is not covered by the GPL grant in this repository.

## Build and test

Gate 0 has nothing to compile.

```
git clone https://github.com/Samek86/WinAirDrop.git
cd WinAirDrop
```

Review `README.md`, `docs/UPSTREAM.md`, and `docs/GATES.md`. The pass condition for Gate 0 is that review, not a device run.

Gate 1 builds and tests locally. There is no GitHub Actions run.

```
dotnet test
dotnet run -f net8.0 --project src/WinAirDrop.Beacon -- show
```

`watch` and `advertise` need Windows and a Bluetooth radio. The device checklist is in [docs/GATES.md](docs/GATES.md).

Later gates build and test on the Windows PC. There is no GitHub Actions workflow, no hosted runner, and no updater that calls out to the network. Each gate's pass criterion is a checklist in [docs/GATES.md](docs/GATES.md) that Jun runs with the PC and an iPhone.

Tools a later gate will need, installed locally, and only once that gate's code exists:

- The .NET 8 SDK, for BLE, the AirDrop engine, the service, and the UI. Tests are `dotnet test` on the machine. No GitHub Actions.
- Visual Studio 2022 Build Tools with the C++ workload, CMake, and the Windows SDK, for the UMDF proxy and the radio.
- The WDK as the NuGet package those projects already use. A full WDK install is not required for the UMDF proxy.
- Bluetooth enabled, for the BLE gate. The test phone is an iPhone on iOS 27.2.1.
- The card named by the card gate under test.

## Non-goals

- Android Mutual Transmission Alliance, Google Quick Share, Huawei Share, LocalSend, or any other sharing protocol.
- A relay or bridge that accepts a file on one protocol and sends it on another.
- AirPlay, screen mirroring, or Continuity features that are not the AirDrop file transfer.
- Telemetry, crash upload, phone-home, or an auto-updater. nekodrop's `Updater.cs` calls `api.github.com`; we do not copy it.
- GitHub Actions, anything under `.github/workflows`, and paid GitHub features.
- A kernel Wi-Fi miniport.
- Contacts Only, Apple ID sign-in, and the Windows 11 Explorer context menu, until Everyone-mode send and receive both pass.
- USB-dongle AirDrop as the primary path.
- Support for a phone that has an extra app installed. The peer is a stock iPhone or iPad.

## License

WinAirDrop is **GPL-2.0-only**. The text is [LICENSE](LICENSE). There is no "or any later version" grant.

That is the license of the radio code the built-in-card path needs:

- `iwxradio/` in nekodrop is SPDX `GPL-2.0-only`. It is a user-mode port of itlwm / ForbiddenItlwm (`GPL-2.0`), which is a port of OpenBSD `if_iwx`.
- `mtradio/src` and `mtkradio/src` are SPDX `GPL-2.0-only` (a port of Linux mt76). The BSD-3-Clause text in `mtradio/LICENSE.mt76` does not match those source headers. We treat the module as GPL-2.0-only.
- The Realtek RTL8852CE radio in winawdl `radio/` and OpenIPC devourer is GPL-2.0-only.

GPL-3.0-or-later code (OWL, OpenDrop) cannot be linked into a GPL-2.0-only program. OWL stays a separate process. OpenDrop is a protocol reference and is not copied. MIT code we do copy (the UMDF proxy, `radio_link.h`, the winawdl AirDrop engine) keeps its MIT notice; the combined work we distribute is still GPL-2.0-only.

Jun confirmed GPL-2.0-only on 2026-12-01. The choice comes from the SPDX headers and license files reviewed on 30 November 2026. It is not a legal opinion.

## Credits

Reviewed 30 November 2026. Pins are the commits we read. Re-check the pin before copying any file.

| Project | Commit | License | What we use it for |
|---|---|---|---|
| [zheznanohana/nekodrop](https://github.com/zheznanohana/nekodrop) | `0e1dbd809b76` | GPL-2.0-only, plus MIT and GPL-3.0-or-later parts kept in separate programs | The user-mode Windows path for built-in Intel, RTL8852CE, and MT7902 cards. Module map: [docs/UPSTREAM.md](docs/UPSTREAM.md) |
| [raph559/winawdl](https://github.com/raph559/winawdl) | `0db7031589dc` | MIT, except `radio/` GPL-2.0-only and `awdl/` GPL-3.0-or-later | UMDF proxy, RTL8852CE radio, AWDL daemon, MIT AirDrop engine, BLE advertiser |
| [seemoo-lab/owl](https://github.com/seemoo-lab/owl) | `0ee3263f944e` | GPL-3.0-or-later | AWDL state machine inside `awdld`. Papers: Stute, Kreitschmann, Hollick, MobiCom 2018 |
| [seemoo-lab/opendrop](https://github.com/seemoo-lab/opendrop) | `11fe7ba78610` | GPL-3.0-or-later | Protocol reference for Discover / Ask / Upload. Not copied |
| [OpenIntelWireless/itlwm](https://github.com/OpenIntelWireless/itlwm) | `53c51c2cdd6e` | GPL-2.0 | Intel `hal_iwx`, via nekodrop's port |
| [retropineaple/ForbiddenItlwm](https://github.com/retropineaple/ForbiddenItlwm) | `11a7a84880cb` | GPL-2.0 | AWDL behavior on the Intel 22000 family, via nekodrop's port |
| [OpenIPC/devourer](https://github.com/OpenIPC/devourer) | `bb801c340697` | GPL-2.0 | RTL8852CE user-mode radio, via winawdl |
| [omdrop](https://github.com/netmojo-systems/omdrop-plugin) | — | MIT | AirDrop engine that winawdl adapted (upstream of winawdl `airdrop/`). Keep its notice |
| [JungyoKim/WirDrop](https://github.com/JungyoKim/WirDrop) | `f226a1ba63a7` | MIT; radio is BSD-3-Clause from dual-licensed rtw88/rtw89, plus Realtek firmware terms | Proof that a user-mode WinUSB radio can do AirDrop. USB adapters only. Apple ID flow is a Contacts Only reference, later |
| [t4t5/owly](https://github.com/t4t5/owly) | `c237b2e2cee6` | MIT | Linux AirDrop on inbox drivers (`iwlwifi`, `mt76`). Card behavior reference, not a Windows port |
| [UvejsGj/Windfall](https://github.com/UvejsGj/Windfall) | `61922d5c876a` | MIT | iOS 26 measurements: the BLE beacon wakes AWDL and does not name another transport; Windows NDIS cannot drive AWDL; receive works on Linux+OWL. Reference, not vendored |
| [businessbaum/AirDrop-Windows](https://github.com/businessbaum/AirDrop-Windows) | `ac53b2d09bfc` | MIT | Negative result: a correct LAN announcement is still not AirDrop. Reference |
| [seregonwar/AirWin](https://github.com/seregonwar/AirWin) | `82131c75b5a3` | GPL-2.0-only | LAN mDNS plus AirPlay. Wrong link layer, and AirPlay is out of scope. Not copied |
| [parsakhaz/open-airdrop-windows](https://github.com/parsakhaz/open-airdrop-windows) | README only | README says GPL-3.0; no `LICENSE` file was present | AirPlay is in that project. Built-in AirDrop is marked parked. Not copied |
| [gsl0001/windows-airdrop](https://github.com/gsl0001/windows-airdrop) | — | GPL-3.0-or-later, with an unlinked GPL-2.0-only devourer bridge | Precedent for the process split. Mock-radio harness. Not vendored |
| [WireGuard/wintun](https://www.wintun.net/) | prebuilt DLL | Wintun license for the signed binary | `awdl0`, when Gate 2 needs it |

WinAirDrop is not affiliated with or endorsed by Apple, Intel, MediaTek, Realtek, or the authors of the projects above. AirDrop, iPhone, and iPad are trademarks of Apple Inc.

## Layout

```
LICENSE                         GPL-2.0, verbatim
README.md                       this file
docs/UPSTREAM.md                what we plan to take, what we drop, and why
docs/GATES.md                   ordered gates and the device checklists
src/WinAirDrop.Ble/             AirDrop BLE record, parse and build
src/WinAirDrop.Beacon/          .NET 8 console tool (watch, advertise, show)
tests/WinAirDrop.Ble.Tests/     dotnet test
```

The radio, the UMDF proxy, and the service UI come with the gates that need them.
