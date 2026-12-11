<div align="center">
  <img src="Assets/HamedVPNs.ico" width="128" height="128" alt="HamedVPNs Logo">
  
  # HamedVPNs

  **A GUI VPN client that fetches, tests and load-balances multiple xray configs suited for your network.**  
  *Automated config scraping, intelligent load-balancing, and seamless tunneling for Windows.*
</div>

---

##  Overview

**HamedVPNs** is an advanced proxy/vpn client for Windows built with C# and Avalonia UI. It takes advantage of the powerful **Xray-core** and **sing-box** engines under the hood, wrapping them in a beautiful, highly animated, and user-friendly interface.

Unlike standard clients, HamedVPNs features a **dynamic pipeline** that constantly pulls, tests, and caches the fastest configurations in the background. It automatically load-balances traffic across multiple nodes to ensure uninterrupted, high-speed connectivity.

##  Key Features

-  **Seamless Proxy and VPN integration:** Uses `Xray-core` for proxying and load-balancing, and `sing-box` for seamless system-wide VPN Mode (TUN).
-  **Seamless Swapping mechanism:** Actively checking and swapping dead configs for healthy ones.
-  **Intelligent Load Balancing:** Distribute traffic using multiple policies:
      - Round Robin: Evenly distributes connections across all active nodes.
      - Least Ping: Routes traffic through the node with the lowest latency.
      - Least Load: Dynamically selects the node with the fewest active connections.
      - Random: Picks a node at random for statistical distribution.
-  **Dynamic Config Pipeline:** Automatically scrapes, background-tests, and caches working proxy configurations from remote workers, prioritizing cached configs on the next startup.
-  **Advanced Split Tunneling:** Fine-tune your routing rules:
      - Exclude specific continents (Geo-IP based routing).
      - Enable Ad-Blocker to filter malicious and tracking requests.
      - Bypass proxy for specific apps or IPs (Direct UDP support).
-  **Apps & Games Routing:** A dedicated hub to manage TCP/UDP routing, adapter binding, and region matching for specific applications and games.
-  **LAN Sharing:** Share your VPN connection over the local network, with optional Username/Password authentication.
-  **DNS Control:** Built-in support for secure DNS-over-HTTPS (DoH) and customizable System DNS fallbacks. Name resolution follows the traffic path - proxied apps resolve through the node, direct/bypassed apps resolve directly, so a dead node cannot take down DNS for the traffic that was never proxied.

##  Screenshots

<img width="696" height="554" alt="Screenshot 2026-10-04 155541" src="https://github.com/user-attachments/assets/7b093fdb-5d37-4ee0-a75c-efadf7aa86b9" />


##  Installation

1. Go to the [Releases](https://github.com/hamedvpns/HamedVPNs/releases) page.
2. Download the latest `HamedVPNs.zip`.
3. Extract the folder to your preferred location.
4. Run `HamedVPNs.exe`.

*Note: HamedVPNs requires Windows 10 or newer.*

###  Building from source
Private worker URLs and a built-in encryption key live in a **gitignored** file (`Services/AppSecrets.cs`) so they never end up in the public repository. After cloning, create it from the template before building:

```
copy Services\AppSecrets.cs.example Services\AppSecrets.cs
```

Then open `Services/AppSecrets.cs` and fill in your own worker URLs plus a freshly generated 32-byte cache key and 16-byte IV.

At runtime the stores in `Data\cache\*.bin` are encrypted with a 32-byte key that is generated on first use, wrapped with Windows DPAPI for the current Windows user, and kept in `Data\cache\data.key`. The key in `AppSecrets.cs` is only used to read stores written by older builds and as the fallback when DPAPI is unavailable, so an upgrade keeps your settings and saved credentials.

###  Latest engines (stronger core)

The release zip bundles the engine binaries under `Data\`. To package a release with the **latest** engine versions (newer cores = better censorship resistance, XHTTP/REALITY support and speed), run:

```powershell
powershell -ExecutionPolicy Bypass -File tools\download-engines.ps1
```

The script downloads the latest stable **Xray-core**, **sing-box** and **amnezia-box** from their official GitHub releases and installs them into `Data\Xray`, `Data\sing_box` and `Data\awg`. The IKEv2 engine (`Data\ipsec\hamedvpnsipsec.exe`) has no public repository - step 4 of the script output explains how to take it from an existing CrimsonX v3.3.3 release zip and rename it.

##  Configuration & Usage

### 1. Connection Modes
- **VPN Mode:** Uses sing-box to create a virtual network interface (TUN), forcing all system traffic through the proxy.
- **Proxy Mode:** Sets the Windows System Proxy settings to route standard web traffic.
- **Clear Proxy Mode:** Disables the system proxy settings, allowing direct connection to the internet. while exposing the proxy to apps that support manual proxy configuration.

### 2. Custom Configs
If you don't want to rely on the automated scrapers, you can inject up to 2 of your own configs directly in the Settings tab: VLESS/VMESS/Shadowsocks/Socks share links, xray/sing-box outbound JSON, or full **OpenVPN** (`.ovpn`, with inline `<ca>`/`<tls-crypt>`/`<tls-auth>` blocks), **WireGuard** configs (`.conf`, `wireguard://` share links, sing-box endpoint JSON or xray `wireguard` outbound JSON) and **IKEv2** profiles (profile JSON, `ikev2://` share links, `.mobileconfig` files, or the **IKEV2** button under the custom configs).

Just paste them in (**Ctrl+V**), press the **+** button to import a file, or pick one of your saved configs.

Every entry in **SAVED CONFIGS** can be copied back out - the copy icon on its row, or a click on the row itself - and you get the config exactly as you imported it, `.ovpn` comments and `.conf` keys included. A remembered OpenVPN username and password are never part of that text: they are kept separately in the app's encrypted credential store and only attached to the endpoint when the tunnel starts.
The same configs can also be used per app in the **Apps & Games** tab (custom proxy per rule). 

The **CUSTOM CONFIGS** section also carries a **PER-CONFIG ADAPTER** switch. With it on, each of the two boxes gets its own adapter picker and each config leaves through the adapter it was given.

The panel's third switch, **OBFUSCATION**, sends a burst of decoy datagrams before every OpenVPN / WireGuard handshake so the tunnel never opens with a recognisable first packet (UDP only, TCP configs are left alone; the server drops the decoys). Like its two neighbours it is staged and waits for **SUBMIT**.

**AmneziaWG** configs (`.conf` or a sing-box `awg` endpoint JSON, with `Jc`/`Jmin`/`Jmax`, `S1`-`S4`, `H1`-`H4`, `I1`-`I5`, `Hpk`, `Cpa`, the AWG 3 timings and `RandomTrailers`/`DisableCookies`) run on a second engine, `Data\awg\amnezia-box.exe` - Amnezia's sing-box fork - while every other config keeps using the bundled sing-box. They work in the custom config boxes and in the Apps & Games rules, and they are refused as an exit node. A `DNS =` line in an AmneziaWG config is honoured inside that tunnel (names it resolves go to the config's resolver, through the tunnel); plain WireGuard and OpenVPN configs still leave DNS to HamedVPNs.

### 3. Load Balance Policies
Head to the **Settings** tab to adjust how HamedVPNs distributes connections. If you're downloading large files, **Least Ping** or **Round Robin** is recommended.  

### 4. Seamless Swap
The app constantly checks if your current configs are working and if they are not it will seamlessly replace them with working configs without disconnecting you from the internet.

### 5. Apps & Games Profile Routing
The **Apps & Games** tab provides pre-configured routing profiles for popular games (Valorant, CS2, League of Legends, etc.) and applications (Discord, Telegram). You can seamlessly route TCP and UDP traffic independently, bind them to specific network adapters, or force regional matchmaking without affecting your global system VPN.

### TROUBLESHOOTING:
- Check the [Documentation file](https://github.com/hamedvpns/HamedVPNs/blob/main/Documentation.md) for detailed instructions.

##  License

This program is free software: you can redistribute it and/or modify it under the terms of the **GNU General Public License (v3)** as published by the Free Software Foundation.

See the [LICENSE](LICENSE) file for more details.

> **HamedVPNs** is a fork of [CrimsonX](https://github.com/RichTiTAN/CrimsonX) v3.3.3 by RichTiTAN, released under the GNU GPL v3. The original copyright notice is preserved in the source file headers as the license requires.

---
<div align="center">
  <i>Developed with ❤️ by HAJMETI</i>
</div>

# Credits and Support  
**Creator & Maintainer:** [HAJMETI](https://t.me/hamedvpns)  
Based on **CrimsonX v3.3.3** by RichTiTAN (GNU GPL v3).  

__Credits:__  
xray: https://github.com/xtls/xray-core  
Sing_Box: https://github.com/SagerNet/sing-box  
Avalonia: https://github.com/avaloniaui

__Support:__  
- For support, questions and the latest updates, join the Telegram channel: [@hamedvpns](https://t.me/hamedvpns)
