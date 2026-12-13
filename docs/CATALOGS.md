# The Pantry Catalog Contract

## Authority

`tool_catalog.json` is the canonical catalog for the maintained native app and
all new tool metadata.

Formal contract: `schemas/tool-catalog-v2.schema.json` (JSON Schema 2020-12).
Runtime contract: `CatalogValidator`, enforced by `CatalogService` for external
and embedded catalogs.

`tool-catalog.json` is a legacy CLI compatibility catalog. It remains separate
because the PowerShell installer needs manager-specific fields that are not
yet represented by the native schema, and it contains legacy tools not exposed
by the curated native UI.

This split is intentional compatibility, not two equal sources of truth.

## Required invariants

- Schema version is exactly `2.0`.
- IDs are unique within each catalog.
- Both files parse successfully.
- At least 40 IDs overlap.
- Every canonical tool has identity, explanation, goal, installer, fallback,
  and detection metadata accepted by the runtime validator.
- Scores, tiers, install methods, URLs, detection commands, and references are
  validated before a catalog can be used.
- Native-only IDs remain explicitly listed in the native regression test.
- Adding or changing a shared tool starts in `tool_catalog.json`.
- Any installer behavior needed by `setup-devtools.ps1` is mirrored into
  `tool-catalog.json` in the same change.
- Release builds embed and ship only `tool_catalog.json`.

## Current compatibility boundary

Known native-only IDs:

- `1password`
- `adb`
- `amd-adrenalin`
- `android-sdk`
- `android-studio`
- `anydesk`
- `anythingllm`
- `apple-music`
- `apple-tv`
- `asus-armoury-crate`
- `audacity`
- `balenaetcher`
- `battlenet`
- `bitwarden`
- `brave`
- `calibre`
- `cdisplayex`
- `chatgpt`
- `cherry-studio`
- `chrome`
- `claude`
- `corsair-icue`
- `cpu-z`
- `crystaldiskinfo`
- `cursor`
- `dbeaver`
- `deezer`
- `deluge`
- `discord`
- `disney-plus`
- `dotnet-format`
- `dropbox`
- `duplicati`
- `ea-app`
- `edge`
- `emudeck`
- `epic-games-launcher`
- `fan-control`
- `fedora-media-writer`
- `firefox`
- `flow-launcher`
- `gemini`
- `gigabyte-control-center`
- `gog-galaxy`
- `google-drive`
- `gpu-z`
- `handbrake`
- `hbo-max`
- `hermes-agent`
- `heroic-games-launcher`
- `hulu`
- `hwinfo`
- `hyper-v`
- `insomnia`
- `intel-graphics-software`
- `itch`
- `jan`
- `jetbrains-toolbox`
- `keepassxc`
- `kindle`
- `koodo-reader`
- `kopia`
- `le-chat`
- `libreoffice`
- `lm-studio`
- `localsend`
- `logitech-g-hub`
- `mega`
- `microsoft-365`
- `microsoft-copilot`
- `moonlight`
- `mpv-net`
- `msi-center`
- `mullvad`
- `multipass`
- `musicbee`
- `neovim`
- `netflix`
- `nodejs-lts`
- `nomachine`
- `nordvpn`
- `notebooklm`
- `notepad-plus-plus`
- `nvidia-app`
- `obs-studio`
- `obsidian`
- `occt`
- `ollama`
- `onedrive`
- `onlyoffice`
- `openclaw`
- `openrgb`
- `opera`
- `paint-net`
- `pandora`
- `paramount-plus`
- `parsec`
- `pdf24`
- `peacock`
- `perplexity`
- `picotorrent`
- `playnite`
- `plex`
- `pluto-tv`
- `podman-desktop`
- `postman`
- `prime-video`
- `proton-drive`
- `proton-vpn`
- `py-launcher`
- `python3`
- `qbittorrent`
- `qemu`
- `raspberry-pi-imager`
- `razer-chroma`
- `razer-synapse`
- `readera`
- `readest`
- `realvnc-viewer`
- `rockstar-games-launcher`
- `roku-channel`
- `rufus`
- `rustdesk`
- `sharex`
- `signal`
- `signalrgb`
- `slack`
- `sling-tv`
- `soundcloud`
- `spotify`
- `steam`
- `steelseries-gg`
- `sumatrapdf`
- `surfshark`
- `syncthing`
- `tailscale`
- `teams`
- `teamviewer`
- `telegram`
- `thorium-reader`
- `thunderbird`
- `tidal`
- `tightvnc`
- `transmission`
- `tubi`
- `twitch`
- `ubisoft-connect`
- `vagrant`
- `ventoy`
- `virtualbox`
- `vivaldi`
- `vizio-watchfree-plus`
- `vlc`
- `vmware-workstation`
- `whatsapp`
- `winaero-tweaker`
- `windirstat`
- `windows-app`
- `windows-sandbox`
- `winhanced`
- `winscp`
- `wireguard`
- `wiztree`
- `wsl2`
- `xbox-app`
- `yacreader`
- `youtube`
- `youtube-music`
- `youtube-tv`
- `zoom`

The legacy catalog has broader package/extension coverage. Those entries remain
supported by the CLI but are not automatically promoted into the curated native
UI.

## Schema v2 coverage

Current v2 contract covers:

- Stable tool identity, display metadata, and optional desktop app classification
- Goal tags and curated stack membership
- Install method, tier, WinGet package IDs and source, fallback URLs, weight, and heavy
  install classification
- PATH/common-path/registry/environment/winget detection
- Link entries for official websites and companion platforms, with no package or local detection
- Version command definitions

Legacy manager-specific fields remain in the compatibility catalog. They must
be normalized before migration: package/module/extension IDs, config flags,
admin/reboot flags, fallback installer behavior, and manager overrides.

## Migration target

Migration completes when:

1. One catalog drives both frontends.
2. Legacy-only entries are either migrated or explicitly deprecated.
3. `tool-catalog.json` and compatibility code are removed.
4. Contract tests reject any second catalog.
