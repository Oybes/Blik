# Blik

[Dansk](README.da.md)

Blik is a Windows app for screenshots, MP4 screen recordings and scrolling capture. Download **Blik.exe** for Windows x64 from [GitHub Releases](https://github.com/Oybes/Blik/releases). Blik saves screenshots and recordings in **Documents → Blik**.

Use **Shortcuts…** to customize the global shortcuts. Click a field and press your preferred combination with Ctrl or Alt. For example, Ctrl+Shift+5 adds a capture without using a function key.

| Default shortcut | Action |
| --- | --- |
| Ctrl+Shift+F1 | Select an area and save it as a PNG |
| Ctrl+Shift+F2 | Capture the selected screen or the one under the pointer |
| Ctrl+Shift+F3 | Start or stop screen recording |
| Ctrl+Shift+F4 | Select an area for a scrolling screenshot |
| Ctrl+Shift+F5 | Add another capture after scrolling |
| Ctrl+Shift+F6 | Save the scrolling screenshot |

To use **Print Screen** for area capture, select it in **Shortcuts…** and save. If Print Screen opens Windows screen snipping, turn off that behavior under **Windows Settings → Accessibility → Keyboard**. Windows keeps **Win+Shift+S** for its own screen snipping.

## Scrolling screenshots

Select the part of the window that scrolls. Leave fixed headers, scrollbars and input fields outside the selection where possible. Move about half a viewport at a time and use **Add capture** after each move. Keep some overlap and scroll in only one direction between captures.

For a wide table, move right, then down, then back left. Cover the full rectangle before saving. Blik combines the captures into a single PNG. With automatic copying enabled, you can paste the result with Ctrl+V in apps that accept images.

## Video and audio

Choose an area or screen, a frame rate and whether to include the pointer. Blik saves MP4 files. The first time you record video or open the audio settings, Blik can download FFmpeg from GyanD with your approval. You can also place a compatible ffmpeg.exe next to Blik.exe.

Select **Audio off** to choose a microphone or another audio input such as Stereo Mix if Windows provides one. Audio starts off each time you open Blik. During video recording, the tray icon turns red. Right-click it to stop recording.

## Language, startup and background mode

Open **Settings → App** to choose English, Danish or the Windows display language. Restart Blik to apply a language change.

In the same dialog, you can enable startup at Windows sign-in and minimize to the tray. Both options are off by default. Global shortcuts remain active while the dashboard is hidden. Double-click the tray icon to restore Blik or right-click and choose **Exit Blik** to quit.

## Updates

Select **Updates** to check the latest release in `Oybes/Blik`. If you approve an update, Blik downloads the new executable, verifies its SHA-256 against the GitHub release metadata, and restarts. The previous binary is saved as `Blik.exe.previous`. Keep Blik in a folder your Windows account can write to.

Screenshots, recordings and settings stay on your device. Blik contacts GitHub when you check for updates or ask it to download FFmpeg.

## Build from source

Use the .NET SDK on Windows to publish a self-contained x64 executable.

```powershell
dotnet publish src -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o app
```

## Licenses

Blik's code is available under the [MIT license](LICENSE). See the [third-party notices](THIRD-PARTY-NOTICES.md) for .NET and FFmpeg.
