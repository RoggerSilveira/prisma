# PRISMA! security

[Português](SEGURANCA.md) · [Back to the project](README.md)

PRISMA! lets a device (Switch or phone) open games on a PC. The obvious risk is someone using that to reach the rest of the computer. This is what was done about it, how it was tested, and what is still missing.

## Goals
1. Only authorised devices connect.
2. An authorised device only reaches games, never Windows.
3. An ordinary program on the PC cannot replace PRISMA!.

## Layers
| Layer | What it does |
|---|---|
| Sunshine and firewall | Panel on the PC only, game ports only, home network (and the Tailscale range) only, no router ports |
| Games-only list | No desktop, no programs; the device sends an id that never becomes a command |
| Cover screen | Hides everything that is not the game and blocks the device's input outside it |
| Protected folder | Only an administrator can replace the program |
| App | Pins the PC's key at pairing and refuses any other; validates names and sizes of everything it receives |

Guest mode (optional) also limits which games open and for how long. It is checked on the PC when a game is opened. The rules have automated tests. On 2026-12-28, in a real stream from an iPhone, the game was closed when the time limit ran out; **refusing a blocked game has not been confirmed in a real stream yet**. Guest mode does not restrict someone sitting at the PC.

## Tests (2026-12-28)
One Windows 11 PC, with the app in its Windows build. Unless noted, tests were run from the PC itself.

| Test | Result |
|---|---|
| Leaving the game: Windows key, Alt+Tab, Task Manager, window on top, game minimised or crashed, taskbar | 29 attempts, none got through (with a stand-in game) |
| Invalid game id or name, including embedded commands | Refused, nothing run |
| Sunshine panel from the network / without login | Refused |
| Listing and launching without pairing | Refused |
| Corrupted catalogue and settings on the PC | No crash, catalogue rebuilt |
| Impostor PC with another certificate against the app | Refused, no protected request reached it |
| "Compromised" PC sending path traversal, executable names, fake sizes, truncated packets, bad JSON and XML | App stayed up and wrote nothing outside its folder |
| Replacing the program, planting files, renaming the folder, restoring own permissions (no admin) | Blocked |
| Tampered list trying to run a command as administrator while locking | Refused or cleaned |
| From an iPhone on mobile data, with VPN and access rules | Game opened; Sunshine panel did not load |

## What testing found
- A program could sit on top of the game, and a click on another monitor did not return focus. Fixed.
- Any program could rewrite the program folder. Fixed.
- The first fix for that was weak (the user still owned the files). Caught in review before being applied.
- Second code review: the app connected even when it could not pin the PC's key; the "This PC" screen said "locked" without checking the firewall and could reuse a list from an earlier attempt. All three fixed.

## Known limits
- Games run as the player's Windows user. A separate user without admin rights would be stronger.
- A Windows notification showed for 0.3 s during loading.
- The Steam overlay browser runs inside the game, and the protection does not see it.
- Sunshine's HTTP port shows the PC name and local address to the network.
- None of this stops a program that already has administrator rights.

## Not tested yet
- The app tests on a real Switch, including key pinning.
- Attacks from a second device: only checked that the panel does not open over the VPN.
- Pairing without the PIN, and PIN guessing (we currently rely on Sunshine).
- Anti-cheat games together with the protection.

## Who tested
Code and tests were made with the help of AI (Claude). This is not an independent audit. If you find a flaw, please open an issue.
