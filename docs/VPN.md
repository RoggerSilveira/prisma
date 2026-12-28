# Playing away from home (Tailscale)

[Português](VPN.pt-BR.md) · [Installation guide](INSTALL.md)

[Tailscale](https://tailscale.com) creates a private network between your own devices. Nothing is opened on your router, and the rules below let the phone reach **only the game** on the PC. Menu names on Tailscale's site may change over time.

## 1. Account
Tailscale signs you in with an account you already have (Google, Microsoft, GitHub or Apple). **Turn on two-step verification on that account first** and keep the recovery codes somewhere other than your phone.

## 2. PC
1. Download it from <https://tailscale.com/download> and install.
2. Click the Tailscale icon near the clock (it may be under `^`), choose **Log in** and sign in.

## 3. Phone
Install **Tailscale** from the App Store or Google Play, sign in with the **same account** and allow the VPN. Leave it connected.

## 4. Find your two addresses
Open <https://login.tailscale.com/admin/machines>. Note the address starting with `100.` of the PC and of the phone.

## 5. Paste the access rules
1. Open <https://login.tailscale.com/admin/acls> and switch to the **JSON editor**.
2. Keep a copy of what is there, in case you want it back.
3. Select everything (`Ctrl+A`), paste the text below, **replace `100.0.0.1` with your PC's address and `100.0.0.2` with your phone's**, and click **Save**.

```json
// PRISMA!: the phone only reaches the game on the PC. Everything else is blocked.
{
  "hosts": {
    "pc":    "100.0.0.1",
    "phone": "100.0.0.2",
  },
  "grants": [
    {
      "src": ["phone"],
      "dst": ["pc"],
      "ip":  ["tcp:47984", "tcp:47989", "tcp:48010", "udp:47998-48010"],
    },
  ],
  // If a later change opens what it should not, Tailscale refuses to save it.
  "tests": [
    {
      "src":    "phone",
      "proto":  "tcp",
      "accept": ["pc:47984", "pc:47989", "pc:48010"],
      "deny":   ["pc:47990", "pc:445", "pc:135", "pc:3389"],
    },
    { "src": "pc", "proto": "tcp", "deny": ["phone:80", "phone:443"] },
  ],
}
```

These rules replace the default "everything can talk to everything". If you use Tailscale for other things, add their rules too. A second phone needs its own line under `hosts` and its name in `src`.

## 6. Two more settings
- **Settings → Device management → Device approval:** a new device only joins after you approve it.
- **Machines → your PC → `...` → Disable key expiry:** otherwise the PC drops off the network after some months, maybe while you are away.

## 7. Test it
1. Leave the PC on and awake.
2. On the phone, **turn Wi-Fi off** and check Tailscale is connected.
3. In Moonlight, add a PC with its `100.` address and open a light game. If it asks for a PIN, type it at `https://localhost:47990/pin` on the PC.
4. In the phone's browser, open `https://<PC 100. address>:47990`. **It must not load.**

Start at 720p and 10 Mbps, roughly 4.5 GB of mobile data per hour.

## Problems
| What happens | What to try |
|---|---|
| Red message when saving | Check both addresses and that nothing was cut when pasting |
| Moonlight does not connect | Tailscale connected on both? PC awake? Sunshine running? Addresses in the rules correct? |
| It connected before and stopped | See whether the PC's key expired (step 6) |
