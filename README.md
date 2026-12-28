<p align="center"><img src="pc/prisma.png" width="128" alt="PRISMA! logo"></p>
<h1 align="center">PRISMA!</h1>
<h3 align="center">Play your PC games from anywhere without handing over your PC.</h3>
<p align="center">On a phone or a Nintendo Switch, from a console-style menu that only shows games.</p>
<p align="center"><a href="README.pt-BR.md">Português</a> · <a href="docs/INSTALL.md">Installation guide</a> · <a href="docs/VPN.md">Away from home (VPN)</a> · <a href="SECURITY.md">Security</a></p>

> Work in progress. The Switch app builds but **has not been tested on a console yet**. The interface is currently in Portuguese; English is the next step.

## Why
Streaming a PC game usually hands over the whole PC: when the game closes or crashes, whoever holds the device lands on the desktop, with your files, browser and accounts. PRISMA! is built to close that gap. The device only gets a list of games, the screen is covered when anything else would show, and away from home the phone can only reach the game ports. It is not independently audited; see the [known limits](SECURITY.md#known-limits).

## The PC app
A menu for the PC (C# / WPF). It finds Steam games and games in folders you choose, hands the list to [Sunshine](https://github.com/LizardByte/Sunshine), and covers the screen whenever something other than the game would show during a stream.

![Home on the PC](docs/img/pc-home.jpg)
![Library on the PC](docs/img/pc-library.jpg)

| Choose your games | Prepare the PC |
|---|---|
| ![Games settings](docs/img/pc-games.jpg) | ![This PC settings](docs/img/pc-this-pc.jpg) |

## Guest mode
Lending the device to a child or a friend? Pick which games open and for how long. Everything else is refused by the PC, and the player is warned before time runs out. Nothing changes for whoever sits at the PC.

![Guest mode settings](docs/img/pc-guest.jpg)

## The Switch app
A fork of [Moonlight-Switch](https://github.com/XITRIX/Moonlight-Switch) (GPL-3.0) with the same look. **[Source code](https://github.com/RoggerSilveira/PRISMA-Switch)**, not tested on a console yet. The images below come from its Windows test build.

![Switch app home](docs/img/app-home.jpg)
![Switch app library](docs/img/app-library.jpg)

## Status
| | |
|---|---|
| PC menu | Works |
| iPhone (Moonlight app), at home and on mobile data | Tested |
| Android (Moonlight app) | Same steps; expected to work, not tested yet |
| Switch app, Windows test build | Works in tests |
| Switch app, on a console | Builds; not tested yet |

## Get it
There is no ready-made download yet. You build the PC app yourself, which takes one command and needs nothing beyond Windows 10/11:

```
git clone https://github.com/RoggerSilveira/prisma.git
cd prisma\pc
compilar.cmd
```

No Git? Use **Code → Download ZIP** on GitHub. Then follow the [installation guide](docs/INSTALL.md): Sunshine, the PC app, your phone, playing away from home, and the Switch.

## Repository
| Folder | Contents |
|---|---|
| `pc/` | PC app and its protection rules, with tests |
| `vpn/` | Tailscale rules that limit the phone to the game ports |
| `cartao-sd/` | SD card files that stop an unlocked Switch from talking to Nintendo servers |
| `testes-app/` | Fake PC, to test the app against an impostor or broken answers |
| `docs/` | Guides, screenshots and third-party reviews |

## Built with AI
Code, tests and documents were written with the help of AI (Claude), from the maintainer's ideas, choices and testing. There has been no independent audit.

## License and credits
[MIT](LICENSE) for this repository. The Switch app remains GPL-3.0. PRISMA! relies on [Sunshine](https://github.com/LizardByte/Sunshine), [Moonlight](https://moonlight-stream.org) and [Tailscale](https://tailscale.com), and is not affiliated with them or with Nintendo. Game covers and art in the screenshots belong to their publishers.
