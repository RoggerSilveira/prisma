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
1. Build it: run `pc\compilar.cmd`.
2. Copy the resulting `PRISMA.exe` to a folder of its own, for example `C:\prisma\pc`. It must hold nothing else, or step 5 refuses.
3. Run it. On first use it opens the settings. Steam games appear by themselves; for others use **Adicionar pasta** (add folder) or **Adicionar um jogo** (add a game). Click a cover to hide it. Then **Salvar e começar** (save and start).
4. Open the settings again (gear icon) and go to **Este PC** (this PC).
5. Use the three buttons, approving the Windows prompts:
   - **Trancar** (lock): the game list replaces Sunshine's list, the desktop entry is gone, the panel only opens on the PC, and only your home network and Tailscale can connect.
   - **Proteger** (protect): only an administrator can replace PRISMA!.
   - **Ligar** (turn on): new games are picked up when you sign in to Windows.

After a Sunshine update, check this screen again.

## 3. Your phone, at home
1. Install **Moonlight** from the App Store or Google Play (iPhone tested; Android not yet).
2. With the phone on the same Wi-Fi, pick your PC (or add its local address).
3. Moonlight shows a PIN. Type it at `https://localhost:47990/pin` on the PC.
4. Choose a game. To go back to the menu, hold **Back + Start**. To finish, close the game or use *Quit session* in Moonlight.

## 4. Away from home (Tailscale)
Tailscale makes a private network between your devices, with no open ports.
1. Turn on two-step verification on the account you will sign in with (Google, Microsoft, GitHub or Apple).
2. Install [Tailscale](https://tailscale.com/download) on the PC and the phone, with the same account.
3. In the [admin console](https://login.tailscale.com/admin):
   - **Access controls**: paste [`vpn/tailscale-regras.hujson`](../vpn/tailscale-regras.hujson), replacing everything, with your two Tailscale addresses (listed under *Machines*). Save.
   - **Settings → Device management**: turn on *Device approval*.
   - **Machines → your PC**: *Disable key expiry*, so it does not drop off the network while you are away.
4. On the phone, turn Wi-Fi off, add the PC in Moonlight using its Tailscale address, and play.
5. Check: `https://<PC Tailscale address>:47990` must **not** load on the phone.

Start at 720p and 10 Mbps, roughly 4.5 GB of mobile data per hour. The PC must be on and awake.

## 5. Nintendo Switch (unlocked console)
**The app is not published yet and has not been tested on a console.** What is here today are the SD card files:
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
