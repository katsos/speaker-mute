<p align="center"><img src="docs/icon.png" width="96" alt=""></p>

<h1 align="center">Speaker Mute</h1>

<p align="center">
  <b>Never blast sound across the office again.</b><br>
  Your laptop speakers go to 0 the moment you join the office network. Your headphones stay exactly as they were.
</p>

<p align="center">
  <a href="https://github.com/katsos/speaker-mute/releases/latest"><b>⬇ Download for Windows</b></a>
  &nbsp;·&nbsp; free &nbsp;·&nbsp; under 50 KB &nbsp;·&nbsp; nothing to install
</p>

<p align="center"><img src="docs/settings.png" alt="Speaker Mute settings window: a network dropdown set to Office Wi-Fi, a checklist of audio outputs with Speakers checked, and a Run automatically checkbox"></p>

## Why

You open your laptop at work, a video autoplays, and the whole floor hears it. Speaker Mute fixes that once:
pick the network that means "I'm at the office", tick the speakers to silence, and forget about it.

- **Set it and forget it.** Choose once, click **Save**, and the window closes. Nothing sits in your taskbar or system tray.
- **Speakers only.** Pick exactly which outputs go to 0. Headphones, Bluetooth and monitors keep their volume.
- **Works when it matters.** Runs when you connect to a network, sign in, or unlock your PC.
- **Tiny and private.** One exe, under 50 KB. No internet access, no telemetry, no account. Your settings stay on your PC.
- **Easy to turn off.** Open it from the Start Menu, untick **Run automatically**, click **Save**.

## Get started

1. Download `SpeakerMute-vX.Y.Z.exe` from the [latest release](https://github.com/katsos/speaker-mute/releases/latest) and run it.
   > The exe isn't code-signed, so Windows SmartScreen may say "Windows protected your PC".
   > Click **More info → Run anyway**.
2. In **Network**, pick the network that means you're at that place. The one you're connected to now is shown underneath.
3. Under **Outputs to set to 0 there**, tick your speakers. Use **Set to 0 now** to check you picked the right ones.
4. Keep **Run automatically** ticked and click **Save**.

That's it. Speaker Mute copies itself to your user folder and adds **Speaker Mute** to the Start Menu so you can change your choices later.

<p align="center"><img src="docs/set-to-zero.png" alt="After clicking Set to 0 now, a message confirms Speakers were set to 0"></p>

## How it works

When you click **Save**, Speaker Mute registers a Windows scheduled task for your user only, with no admin rights needed.
Windows starts the task when a network connects, when you sign in, and when you unlock.
The task checks whether you're on your chosen network. If you are, it sets the outputs you picked to 0 and exits; if not, it does nothing.

It sets the volume to 0 once, when you arrive. If you turn the volume back up while you're there, it stays up until the next connect, sign-in or unlock.

| What | Where |
|---|---|
| App | `%LOCALAPPDATA%\Programs\SpeakerMute\SpeakerMute.exe` |
| Settings | `%APPDATA%\SpeakerMute\config.txt` |
| Scheduled task | `Speaker Mute` in Task Scheduler |
| Start Menu entry | `Speaker Mute` |

## Turn it off or uninstall

- **Pause:** open **Speaker Mute** from the Start Menu, untick **Run automatically**, click **Save**.
- **Uninstall:** pause it as above, then delete the two folders in the table and the Start Menu entry.

## Good to know

- "Where you are" means **which network you're connected to**, not GPS. Any network Windows lists works, including wired and work-domain networks.
- Outputs are matched by the name Windows gives them. If you rename a device in Sound settings, tick it again.
- Tested on Windows 11. It needs .NET Framework 4, which ships with Windows 10 and 11.

## Build from source

No SDK needed. Windows ships with the C# compiler this uses.

```powershell
.\build.ps1 -Version 1.0.0          # -> dist\SpeakerMute-v1.0.0.exe
```

To publish a release, run `gh release create v1.0.0 dist\SpeakerMute-v1.0.0.exe --title "Speaker Mute 1.0.0"`.

## License

[MIT](LICENSE)
