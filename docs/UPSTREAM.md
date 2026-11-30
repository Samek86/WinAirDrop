# Upstream map

What WinAirDrop plans to copy, what it will not copy, and why. Gate 0 copies none of it. Re-read the pinned commit in [README](../README.md) before the first import, and keep each file's copyright and SPDX header.

Pins were read on 30 November 2026. nekodrop's pin is `0e1dbd809b76`.

## Rules for the first import

1. The WinAirDrop tree we ship is GPL-2.0-only. A file marked `GPL-2.0-only` may be copied in. A file marked MIT may be copied in if its MIT notice stays. A file marked GPL-3.0-or-later may be built only as a separate executable (`awdld`), never linked into the radio or into the C# program.
2. OpenDrop (GPL-3.0-or-later) is a reference for the HTTPS and mDNS behavior. We do not copy it. The engine we port is winawdl `airdrop/` (MIT, omdrop's notice kept in the C# sources that come from it). The port is C# on .NET 8. We do not vendor the Python files and we do not ship a Python runtime.
3. The C# assembly does not link GPL-2.0 radio objects or the GPL-3.0 `awdld`. The native boundary is the MIT header `radio_link.h`, spoken over a pipe.
4. Do not relicense a file because a neighboring `LICENSE` text disagrees with its SPDX header. The header on the source file wins. Where they disagree, this document says so.
5. Drop every path that implements a protocol other than AirDrop, and every path that phones home.

## nekodrop

Repository: https://github.com/zheznanohana/nekodrop (`0e1dbd809b76`).

nekodrop is one Windows app for five sharing protocols plus a relay. Only the AirDrop column is in scope. Its own architecture document describes four layers: a WPF client, an AirDrop engine, `awdld` on Wintun, and a user-mode radio behind a UMDF register proxy. The kernel driver `kdriver/` is documented as shelved and is not installed by its setup.

### Take, starting at the gate that needs it

| Module | Files | License | Gate | Why |
|---|---|---|---|---|
| UMDF register proxy | `driver/regproxy/regproxy.c`, `regproxy_ioctl.h`, `winawdl_regproxy.inf`, `build.ps1` | MIT (winawdl). nekodrop extended the PCI ID list to Intel, RTL8852CE, and MediaTek | 14, then 7–13 | Binds a built-in PCIe Wi-Fi function and maps its BAR. Gate 2's USB stick uses libusb instead |
| Radio wire header | `iwxradio/src/radio_link.h` (same header under `mtradio/src/`) | MIT | 2 | Native boundary. The C# service and `awdld` speak this pipe. MIT so the GPL-3.0 daemon and the GPL-2.0 radio may both include it. The C# assembly does not link either one |
| Intel AWDL radio | `iwxradio/src/iwx.cpp`, `iwx.h`, `fw.cpp`, `fw.h`, `dma.cpp`, `dma.h`, `dma_runs.h`, `proxy.cpp`, `proxy.h`, `plat_win.cpp`, `plat.h`, `radio_main.cpp`, `radio_backend.h`, `pipe_server.h`, `radio_shm.h`, `awdl_fcs.h`, `awdl_policy.h`, `awdl_schedule.h`, `iwx_rx_ba.h`, `rx_reorder.cpp`, `rx_reorder.h`, `cards.h`, `compat.h`, `kdev.cpp`, `kdev.h`, `iwxreg.h`, `iwx_channel.h`, `iwx_mld.h`, `crypto.cpp`, `crypto.h`, plus the offline tests that do not need a card | SPDX `GPL-2.0-only` on the C++ sources | 14 (AX201), reused by 7–9 | User-mode port of itlwm `hal_iwx` / ForbiddenItlwm. One backend, one gate per PCI family because firmware and device IDs differ. `dma_runs.h` is the DMA page helper the boot path uses |
| Intel register layout | `iwxradio/third_party/iwx/if_iwxreg.h` | Dual BSD/GPLv2 body (Intel iwlwifi / OpenBSD `if_iwxreg.h`). Outer wrapper from the itlwm author is GPL-2.0-or-later. Keep both notices | 2 | Firmware register layout. The dual-licensed body may be used under the BSD terms; the rest of `iwxradio` may not |
| MediaTek MT7902 / MT7925 radio | `mtradio/src/mt7902.cpp`, `mt7902.h`, `mt7902_radio.cpp`, `mt7925_radio.cpp`, `mt7925_nic_reply.h`, `dma.cpp`, `dma.h`, `proxy.cpp`, `proxy.h`, `radio_mt_main.cpp`, `probe_main.cpp`, `awdl_policy.h`, `radio_link.h`, `mt_regs.h`, and the offline tests `tests/test_awdl_policy.cpp`, `tests/test_mt7925_nic_reply.cpp` | SPDX `GPL-2.0-only` | 11 (MT7902), 12 (MT7925) | User-mode port of Linux mt76 (`mt7921`, `mt7925`, commit cited in nekodrop as `41d5d1d`). Sniffer RX, cut-through TX, firmware boot |
| MediaTek MT7922 / MT7921 radio | `mtkradio/src/*` except `third_party` | SPDX `GPL-2.0-only` on `mtk_dev.cpp` | 13 for MT7922. MT7921 waits for its own gate | Second MediaTek backend |
| Connac3 headers | `mtkradio/third_party/connac3/` | Clear BSD, file `LICENSE` (Felix Fietkau, MediaTek) | 12 | Keep that license on those files only |
| Realtek build notes | `scripts/build-radio-rtl.ps1`, `scripts/patch-radio-rtl.py` | GPL-2.0-only, as part of nekodrop | 10 | The driver source is not in nekodrop. These scripts say how nekodrop builds winawdl `radio/` + devourer. Read them; do not treat a built `nekodrop-radio-rtl.exe` as source |
| Card take / give-back | `app/service/Card.cs`, `CardBindings.cs`, `CardCatalog.cs`, `RadioBackends.cs`, `Supervisor.cs` | SPDX `GPL-2.0-only` | 2, then each card gate | Which PCI ID maps to which backend, and how the inbox driver is displaced and restored. Copy the catalog data and the restore sequence. Leave the Wi-Fi manager behind. The service around it is new C# |
| BLE record layout | `installer/airdrop-beacon.ps1` | MIT, nekodrop's copy of winawdl's script | 1, as a reference | Apple company ID `0x004C`, type `0x05`, value length `0x12`. Gate 1 reimplements that record in C#. We do not ship the PowerShell script |

`mtradio/LICENSE.mt76` is a BSD-3-Clause text. The `.cpp` and `.h` files next to it are `GPL-2.0-only`. Do not import the module under the BSD file.

### Inside the Intel and MediaTek trees, defer

These files are the concurrent station: a second MAC joined to an access point, host CCMP, and a TAP bridge so Windows keeps internet on that card. On-demand AirDrop does not use them.

- `iwxradio/src/iwx_sta.cpp`, `iwx_scan.cpp`, `wifi_sta.cpp`, `wifi_sta.h`, `tap.cpp`, `tap.h`, `wpa3.cpp`, `wpa3.h`, `sta_device.h`, `sta_he.h`, `sta_mac_nat.h`, `sta_tx_policy.h`, `sta_yield.h`, `coex_plan.h` (`coex_plan.h` rewrites AWDL channel-sequence TLVs so a station on another 5 GHz channel can share the radio; on-demand mode has no station)
- `mtradio/src/mt7902_sta.cpp`, `mt_station.cpp`, `mt_station.h`, `ccmp.cpp`, `ccmp.h`, `tests/ccmp_test.cpp`
- `mtkradio/src/mtk_station.cpp`, `mtk_station.h`
- `app/service/StationTap.cs`, `TapNet.cs`, `TapMac.cs`, `Wlan.cs`, `WlanBackup.cs`, `KnownNetworks.cs`, `WifiSelection.cs`, `Icmp.cs`
- `installer/setup-tap.ps1`

TAP-Windows6 (GPL-2.0) is what nekodrop uses for that bridge. We do not need it for Gates 1–6.

### Drop

| Module | Representative files | Why |
|---|---|---|
| Android MTA | `app/client/MtaEngine.cs` | Different protocol. Out of scope |
| LocalSend | `app/client/LocalSendEngine.cs` | Different protocol. Out of scope |
| Quick Share | `app/client/QuickShareEngine.cs`, `installer/quickshare-bridge.py`, `scripts/patch-quickshare.py`, `scripts/stage-quickshare.ps1`, `scripts/quickshare-wheels.txt` | Different protocol. The worker is MIT upstream (`quickshare-cli-py`) and still out of scope |
| Huawei Share | `installer/huaweishare/`, `scripts/stage-huawei.ps1`, `scripts/huaweishare-wheels.txt` | anDrop, GPL-3.0-only, different protocol. Also cannot be linked with GPL-2.0-only code |
| Relay | `app/client/Relay.cs`, `SendRules.cs` | Cross-protocol bridge. Out of scope |
| Python engine host | `app/client/Engine.cs` | Starts the Python AirDrop engine. The engine is a C# port. Do not copy this host |
| Updater | `app/client/Updater.cs` | Calls `https://api.github.com/repos/zheznanohana/nekodrop/releases`. Phone-home. Do not copy |
| Product UI | `app/client/*.xaml`, `Radar.cs`, `TrayMenu.*`, `History.*`, `SettingsWindow.*`, `WifiWindow.*`, `Locales/`, `app/assets/`, `app/shellext/` | Five-protocol shell, Explorer menu, Wi-Fi window. We write the smallest UI that can accept or send a file, after the transfer works |
| Apple ID | `app/client/AppleId.cs`, `AppleIdWindow.*`, `installer/nekodrop_identity.py`, `scripts/patch-appleid.py` | Contacts Only. The implementation comes from WirDrop (MIT). Not before Everyone-mode send and receive pass |
| Kernel driver | `kdriver/` (all 19 files), `scripts/build-kdriver.ps1`, `scripts/kdriver-install.ps1`, `scripts/kdriver-restore.ps1`, `driver/common/` | Shelved WiFiCx miniport. Needs test signing and Secure Boot off. `driver/common` is a KMDF DMA helper for that experiment, including an MT7927 lab. Not the plan |
| CI | `.github/workflows/build.yml`, `engine-test.yml`, `release.yml`, `report-test.yml` | WinAirDrop does not add GitHub Actions |
| Agent and product docs | `.claude/`, `docs/*.md`, `CHANGELOG.md`, README translations, screenshots | Their product manual. Our scope document is this repository |

`scripts/fetch-deps.ps1` downloads winawdl, devourer, firmware, and a WDK NuGet. When a later gate needs those, pin a commit and a hash in this file first. Do not run an unpinned fetch as part of a release build.

## winawdl

Repository: https://github.com/raph559/winawdl (`0db7031589dc`). One Realtek RTL8852CE on one Windows 11 PC. Two-way AirDrop reported by its author (receive about 16 MB/s, send about 9–14 MB/s). Wi-Fi on that card is off while the radio is on.

| Path | License | Plan |
|---|---|---|
| `driver/` UMDF proxy | MIT | Same proxy nekodrop carries. Prefer nekodrop's copy if Jun's card is Intel or MediaTek, because that copy's INF lists those PCI IDs. Prefer winawdl's copy for RTL8852CE if the two have diverged; diff them at import time |
| `radio/` | GPL-2.0-only, links devourer | The RTL8852CE user-mode driver. Take for that card only |
| `radio/radio_link.h` | MIT | The pipe header |
| `awdl/` | GPL-3.0-or-later, builds on OWL | The `awdld` process. Build as its own executable. Do not link it to `radio/` |
| `upstream/owl` | GPL-3.0-or-later submodule | Unmodified OWL. Stays inside the `awdl` build |
| `airdrop/` (`mdns.py`, `receiver.py`, `sender.py`, `transfer.py`, `cpio.py`, `identity.py`, `engine.py`, `netif.py`, `redact.py`, `tests/`) | MIT, adapted from omdrop | Behavior reference for the C# port used in Gates 3–5. Keep omdrop's MIT notice on the ported files. Do not ship the Python |
| BLE script that nekodrop vendors as `installer/airdrop-beacon.ps1` | MIT | Format reference for the C# Gate 1 tool. The script's value is eight zero bytes, version `0x01`, eight hash bytes, and a trailing zero. iOS 26.6 measured version `0x03` and a 4-byte prefix. See [docs/GATES.md](GATES.md) |
| `app/`, `installer/` product shell | MIT | Do not import the GUI. winawdl's own notes say a receiver left running can accept files from any nearby device set to Everyone. Our Gate 4 requires a prompt |

## OWL

Repository: https://github.com/seemoo-lab/owl (`0ee3263f944e`). GPL-3.0-or-later. User-space AWDL for Linux and macOS: election, peers, channel sequence, sync, action and data frames. It creates `awdl0`. It does not speak AirDrop by itself, and its README says it does not keep a concurrent AP connection.

We take it only through winawdl's Windows I/O layer (`awdl/`), as a separate process. We do not port `daemon/io.c` (libpcap / netlink) onto Windows a second time.

| OWL path | Role |
|---|---|
| `src/election`, `frame`, `peers`, `rx`, `schedule`, `state`, `sync`, `tx`, `channel`, `wire`, `version` | Protocol core inside `awdld` |
| `daemon/` | Linux/macOS I/O. Replaced by winawdl's Windows layer, not copied again |
| `radiotap/` | Frame metadata. Comes in with the OWL build |

## OpenDrop

Repository: https://github.com/seemoo-lab/opendrop (`11fe7ba78610`). GPL-3.0-or-later. Python AirDrop over an existing `awdl0` (macOS, or Linux with OWL). Package layout: `opendrop/cli.py`, `client.py`, `server.py`, `config.py`, `util.py`, `certs/`.

Use it to check behavior: service type `_airdrop._tcp`, the Discover / Ask / Upload order, and the fact that AirDrop does not run on infrastructure Wi-Fi. Do not copy the sources into this tree.

## devourer, itlwm, ForbiddenItlwm

| Project | Commit | License | Plan |
|---|---|---|---|
| OpenIPC/devourer | `bb801c340697` | GPL-2.0 (GPLv2 text, README says GPL-2.0). Compatible with this repo's GPL-2.0-only. Keep it a separate radio process; do not link it into the C# program | RTL8852CE, via winawdl, for the PCIe gate. Also the Gate 2 candidate for the test PC: Jaguar2 (`src/jaguar2/`) covers RTL8822BU and RTL8812BU (chip-id `0x0a`) over libusb on Windows. RTL8812BU is documented as unbenchmarked. Linux `rtw88` / `88x2bu` are kernel modules, not the Windows path |
| OpenIntelWireless/itlwm | `53c51c2cdd6e` | GPL-2.0 | Upstream of the Intel HAL. We import nekodrop's Windows port, not the macOS driver |
| retropineaple/ForbiddenItlwm | `11a7a84880cb` | GPL-2.0 | AWDL channel follow, Block Ack, and rate behavior that nekodrop ported into `iwxradio`. Already inside the files listed above |

Intel iwlwifi firmware that nekodrop ships under `licenses/iwlwifi-firmware.txt` is a separate redistribution license. Do not drop a firmware blob into this repo without that text and a recorded hash.

## WirDrop

Repository: https://github.com/JungyoKim/WirDrop (`f226a1ba63a7`). MIT for the application. The USB radio crate is BSD-3-Clause, using the BSD option of dual-licensed Linux rtw88 and rtw89, plus Realtek firmware under its own binary-redistribution terms (`crates/radio/NOTICE.md`).

WirDrop drives an ipTIME BE6500UA or a TP-Link Archer T3U Nano from user mode over WinUSB. No kernel driver. The built-in card stays on the inbox driver. That is a real AirDrop path, and it is the wrong primary path for this project: the target is the built-in card.

| Take later | Leave |
|---|---|
| Apple ID sign-in and the AirDrop certificate flow, MIT, for a Contacts Only gate after Everyone-mode works | `crates/radio` USB RTL stack. Different hardware. The BSD license would allow a copy; the scope does not |
| The observation that a prompt-less receiver is unsafe. Gate 4 requires a prompt | File Explorer integration, auto-update, tray UI |

## Reference only

These projects explain constraints. We do not vendor them. The C# engine has one ancestor, winawdl `airdrop/`.

| Project | Commit | License | What it contributes |
|---|---|---|---|
| UvejsGj/Windfall | `61922d5c876a` | MIT | Discover → Ask → Upload, checked against OpenDrop. iOS 26.6 AirDrop beacon: type `0x05`, value length 18, version byte `0x03`, 4-byte prefix, no channel field. iOS 27.0 / 27.0.1 transfer notes do not record a new beacon layout; `/Ask` previews grew to about 127–215 KB. Windows NDIS cannot drive the AWDL schedule. Receive from a real iPhone works on Linux with OWL, slowly, on an AX211 that cannot ACK. Sender-to-iPhone was untested there |
| businessbaum/AirDrop-Windows | `ac53b2d09bfc` | MIT | A normal Windows Wi-Fi driver cannot do monitor mode or injection. A correct mDNS announcement on the AP network is visible to Apple's LAN tools and is still not used by the iPhone for the file transfer |
| t4t5/owly | `c237b2e2cee6` | MIT | Linux userspace AirDrop on `iwlwifi` and `mt76`. Useful as a list of which chips can hear and ACK AWDL frames under Linux. Not a Windows driver |
| seregonwar/AirWin | `82131c75b5a3` | GPL-2.0-only | Claims AirDrop and AirPlay over LAN mDNS. No AWDL radio. AirPlay is out of scope. Not copied |
| parsakhaz/open-airdrop-windows | no `LICENSE` file in the repo; README says GPL-3.0 | README claim only | AirPlay is part of that app. Built-in-card AirDrop is described as parked. Not copied |
| gsl0001/windows-airdrop | not pinned; `LICENSE` is GPL-3.0-or-later | Mixed, process-split | `awdl_link` links OWL. A separate GPL-2.0-only devourer bridge owns the USB radio. Documents the same license split we are using. Mock radio. Not vendored |
| brentkearney/omdrop-awdl | `NOASSERTION` on the repo license API | Unclear from the API | Linux DKMS patches for a Broadcom BCM4387. Not our cards, not Windows |

## Wintun

A later AWDL link gate needs a virtual IPv6 interface named `awdl0`. Gate 2 stops at raw frame receive and does not create it. nekodrop and winawdl use the prebuilt signed `wintun.dll` under the Wintun license, not a private build of the driver. When we vendor that DLL we vendor its license next to it. We do not compile Wintun from source in this project.
