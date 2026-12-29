# Pippin for Windows 11

[Download Pippin for Windows 11 x64](https://github.com/vardhan-U/demo-repo/raw/refs/heads/main/downloads/Pippin-Windows-x64.zip) · [Save the offline animation preview](https://github.com/vardhan-U/demo-repo/blob/main/downloads/Pippin-preview.html)

A slate-grey and white pixel kitten with a rust-red neckerchief. Pippin uses a transparent WPF window, follows visible window edges, and runs entirely on your computer. This is an unsigned x64 development build. The Windows app was cross-compiled on Linux. Native window behavior, package registration and sign-in still need Windows testing.

## Install once

1. Extract the **entire** Pippin-Windows-x64.zip archive to a normal folder.
2. Run **Setup.cmd** as your ordinary Windows user. The archive includes the .NET runtime. No administrator account, Python or development tools are needed to run this build.
3. Look for Pippin above the taskbar and in the tray overflow. Setup copies files to `%LOCALAPPDATA%\Programs\Pippin` and creates Start Menu and Startup shortcuts. Windows runs the shortcut at user sign-in, including after a restart. Exit stops the current session. Use Windows Settings → Apps → Startup to disable launch at sign-in.

The files are unsigned. Windows may block scripts or unknown publishers. Only run code you trust. Setup leaves Windows security settings unchanged. If a managed PC blocks installation, ask its administrator.

## Controls

- Drag the kitten with the left button. Release to drop onto an exposed window or the desktop floor. You can drag between monitors. Pippin reads window geometry and never sends input or commands to other apps.
- Right-click Pippin or the tray icon for Feed, Pet, Bonk, Play, Give a box, Snooze and settings. Only the kitten intercepts mouse input. Speech bubbles are transparent to clicks.
- **Snooze** freezes Pippin. Drag to park anywhere. Stay here means indefinite snooze. Right-click → Wake Pippin to resume. Regular naps can be interrupted by notifications. Snooze ignores alerts and messages and saves position and wake time across restarts.
- **Settings** changes size, climbing, goofy actions, fullscreen hiding and message timing. Edit messages accepts one line per message. Use `{name}` for Vardhan and `{time}` for local time. Settings are stored under `%LOCALAPPDATA%\Pippin` for the standard install. Windows may redirect packaged app data.
- To update, exit from the menu and run the new Setup.cmd. To remove, exit first and run **Uninstall.cmd** from the extracted archive. It removes the installation directory, shortcuts and any local Pippin package registered from that folder. Keep personal files outside the install directory.

### Notifications

Choose **Notifications → Test pointing** to try the animation without granting access. Live alerts are off by default. Windows requires app identity and user permission for notification listener access. On a Windows development machine with Developer Mode already enabled, Setup tries to register the included loose package manifest. A standard unpackaged installation does not provide this capability. This release does not include a signed MSIX. Setup does not change Developer Mode or install a certificate.

On a registered installation, choose **Notifications → Request access** and allow access in Windows. **Choose apps** accepts comma-separated parts of sender display names, defaulting to Antigravity. An asterisk selects all senders. Pippin checks for new Windows toast notifications every two seconds when enabled, compares sender names locally, and doesn't read message text or save notification history. The optional sound uses a system chime.

Pippin points toward the usual bottom-right notification area of the primary display. Any matching toast can trigger it. It cannot tell whether an app has finished working, detect an in-app-only ping or guarantee a banner is still visible. Very short-lived toasts may be missed. Fullscreen and quiet-state checks are best effort.

## Messages and actions

Pippin cycles through 12 short lines, with your name appearing every sixth scheduled message. Alerts and right-click reactions stay brief and name-free. The compact bubble fits up to two lines. Keep custom text short to avoid truncation. Updating replaces the original stock message list and keeps edited lists.

The 27 poses include six everyday actions, seven for exploring and falling, five goofy ones, two for rest and seven interactions. The three goofy routines are a wiggle and pounce, a sprint followed by a sit, and a tail chase followed by a box break.

## Activity budget

Every shuffled cycle contains 20 equal 12-second slots. Six are goofy, two are rest, five explore, three observe, two climb and two groom. Alerts, falling, dragging, feeding, manual snooze, hidden time and other interruptions can change observed wall-clock percentages. Disabling goofy actions or climbing redirects future slots to exploration. Window tracking uses the longest exposed top segment of eligible windows on the current monitor. Some custom borderless windows are excluded.

## Development

Open index.html to browse the actual sprites in a browser. This page only previews the art. The desktop app lives in src/Pippin. Platform-independent logic lives in src/Core.

With .NET 10 SDK and Python 3 installed, run these commands at the repository root.

```sh
dotnet build Pippin.slnx -c Release
dotnet run --project tests
python packaging/build.py
```

The last command creates dist/Pippin-Windows-x64.zip. Only sprite regeneration needs Pillow. Run `python art/draw.py` after changing artwork. The generator also writes src/Core/Pose.cs to keep the sprite row numbers synchronized.

### Windows acceptance checks

1. Start twice and confirm a single cat and tray icon. Check that typing in another program continues while Pippin moves.
2. Drop Pippin on a restored Notepad window. Move, maximize, minimize and close the supporting window. Check the fall and landing each time.
3. Test feeding, bonking, dragging across screens with different scale settings and hiding in fullscreen.
4. Test pointing, then on a registered installation send a real matching notification and a nonmatching one. Confirm that only the matching one triggers a reaction.
5. Snooze indefinitely, drag to a corner, then sign out and back in. Check position, silence and lack of missed alerts on wake. Finally verify uninstall.
