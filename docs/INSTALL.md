# Installation guide

[Português](INSTALL.pt-BR.md) · [Back to the project](../README.md)

The PC app is in Portuguese for now, so button names are shown as they appear, with the meaning in parentheses.

## What you need
- A Windows 10 or 11 PC that can run your games
- [Sunshine](https://github.com/LizardByte/Sunshine/releases) (does the streaming)
- A phone with the Moonlight app, or an unlocked Switch

## 1. Sunshine
1. Install it from the link above. If it offers a virtual gamepad driver, install it: without it, controllers do not work.
2. Open `https://localhost:47990` on the PC and create a user and a strong password. The browser warns about the certificate; on this local address that is expected.
3. Do **not** open ports on your router.

## 2. PRISMA! on the PC
1. Build it: run `pc\compilar.cmd`. (`compilar.cmd teste` builds `PRISMA-teste.exe`, with shortcuts used only for testing.)
2. Copy the resulting `PRISMA.exe` to a folder of its own, for example `C:\prisma\pc`. It must hold nothing else, or step 5 refuses.
3. Run it. On first use it opens the settings. Steam games appear by themselves; for others use **Adicionar pasta** (add folder) or **Adicionar um jogo** (add a game). Click a cover to hide it. Then **Salvar e começar** (save and start).
4. Open the settings again (gear icon) and go to **Este PC** (this PC).
5. Use the three buttons, approving the Windows prompts:
   - **Trancar** (lock): the game list replaces Sunshine's list, the desktop entry is gone, the panel only opens on the PC, and only your home network and Tailscale can connect.
   - **Proteger** (protect): only an administrator can replace PRISMA!.
   - **Ligar** (turn on): new games are picked up when you sign in to Windows.

After a Sunshine update, check this screen again.

### Guest mode (optional)
Lock the PC first (step 2.5). In the settings open **Visitante** (guest), press **Ligar** (turn on), choose the time, click the games that are allowed and **Salvar**.
- Moonlight still shows every name; a game that is not allowed does not open.
- Time counts only while someone is streaming a game, adds up across games, and stays used until **Recomeçar o tempo** (restart the time).
- When it runs out the game is closed, so unsaved progress can be lost. Warnings appear at 5 minutes, 1 minute and 10 seconds; a game in exclusive full screen may hide them.

## 3. Your phone, at home
1. Install **Moonlight** from the App Store or Google Play (iPhone tested; Android not yet).
2. With the phone on the same Wi-Fi, pick your PC (or add its local address).
3. Moonlight shows a PIN. Type it at `https://localhost:47990/pin` on the PC.
4. Choose a game. To go back to the menu, hold **Back + Start**. To finish, close the game or use *Quit session* in Moonlight.

## 4. Away from home (Tailscale)
No router ports are opened. Follow the **[VPN tutorial](VPN.md)**: account, PC, phone, the exact text to paste, and how to test it.

## 5. Nintendo Switch (unlocked console)
The [app's source code](https://github.com/RoggerSilveira/PRISMA-Switch) is published, but **there is no ready-made download and it has not been tested on a console**. Also here are the SD card files:
- `cartao-sd/atmosphere/hosts/` → `atmosphere/hosts/` on the card: blocks Nintendo servers.
- `cartao-sd/exosphere.ini` → root of the card: hides the console's serial data from online services.

Back up your card first. These are for Atmosphère.

## Problems
| What happens | What to try |
|---|---|
| Phone does not find the PC | Same Wi-Fi, Sunshine running, or add the address by hand |
| Buttons do nothing in the game | Install Sunshine's gamepad driver; in Moonlight, turn on on-screen controls |
| "Already running" or the screen stays covered | A session is still open: use *Quit session* in Moonlight or close the game |
| "Protect" refuses the folder | PRISMA! is not alone in its folder (see step 2.2) |
| Browser warns on the Sunshine panel | Expected on `localhost` |

## Undo
- **Este PC → Desfazer** (undo) restores Sunshine and the folder permissions; **Desligar** turns off the automatic list.
- Tailscale and Sunshine are removed from Windows *Installed apps*.
