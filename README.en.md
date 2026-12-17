<p align="center">
  <img src="docs/banner.svg" alt="ClipHop — Clipboard history for PowerToys Run" width="100%">
</p>

<p align="center">
  <a href="https://github.com/ryoha000/ClipHop/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/ryoha000/ClipHop?style=flat-square&amp;logo=github&amp;label=release&amp;color=89eed2&amp;labelColor=182432"></a>
  <a href="https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip"><img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-82c7ff?style=flat-square&amp;labelColor=182432"></a>
  <a href="src/ClipHop"><img alt=".NET 10 with WPF" src="https://img.shields.io/badge/.NET_10-WPF-b9a7ff?style=flat-square&amp;logo=dotnet&amp;logoColor=white&amp;labelColor=182432"></a>
</p>

<p align="center">
  <strong>Find a previous copy and paste it right where you were typing.</strong><br>
  Open PowerToys Run, type <kbd>v:</kbd> and press <kbd>Enter</kbd>. Search saved text, links and words in images.
</p>

<p align="center">
  <a href="https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip"><strong>Download for Windows x64</strong></a>　·　
  <a href="#quick-start">Quick start</a>　·　
  <a href="https://github.com/ryoha000/ClipHop/releases">Releases</a>　·　
  <a href="README.md">日本語</a>
</p>

![ClipHop showing a coastal train illustration alongside the seven most recent clipboard entries](docs/preview.png)

## Pick a clip without leaving the keyboard

| **Read a longer note** | **Inspect a detail** |
| :--- | :--- |
| [![A multiline note with its original line breaks](docs/text.png)](docs/text.png) | [![A close-up of the train in the expanded preview](docs/zoom.png)](docs/zoom.png) |
| Use <kbd>↑</kbd> <kbd>↓</kbd> or <kbd>W</kbd> <kbd>S</kbd> to read each entry as you move through the list. | Press <kbd>Space</kbd> for a larger view. Zoom with the wheel or move straight to the next image. |

## Draw on a screenshot and paste it

Select an image and press <kbd>E</kbd>. The editor opens with the pen selected. Circle a detail and press <kbd>Enter</kbd> to paste the annotated image into your previous app.

[![The ClipHop pen tool with a circle and an arrow drawn around a train](docs/markup.png)](docs/markup.png)

- Press <kbd>1</kbd> for the pen, <kbd>2</kbd> for an arrow, <kbd>3</kbd> for a rectangle or <kbd>4</kbd> for an ellipse. Choose from six colors and three stroke widths. ClipHop remembers both until you quit.
- Undo with <kbd>Ctrl + Z</kbd>, redo with <kbd>Ctrl + Y</kbd> or discard your edits with <kbd>Esc</kbd>.
- Press <kbd>Ctrl + C</kbd> to copy at the original pixel dimensions. ClipHop keeps the original in history and does not save the edited copy there. The editor supports images up to 25 megapixels.

## Quick start

1. Review [how history works](#privacy-and-limits). Starting in v1.2, ClipHop runs in the tray and records text and images locally after installation. Windows clipboard history is optional.
2. [Download the ZIP](https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip) and extract it. Quit PowerToys and ClipHop, then run `Install.cmd`. The package includes the .NET runtime and installs for your account without administrator privileges.
3. Start PowerToys, enable PowerToys Run and place your cursor where you want to paste. Open Run, type `v:` or `ClipHop` and press <kbd>Enter</kbd>.
4. Select a clip and press <kbd>Enter</kbd> to paste it. Press <kbd>Ctrl</kbd> + <kbd>C</kbd> to copy it instead.

Tested on Windows 11 x64 with PowerToys Run 0.102.3290.0. The app interface is in Japanese.

<details>
<summary>Use ClipHop without PowerToys</summary>

Run this command in the extracted folder to install the app, its Start menu shortcut and automatic startup. It leaves any existing Run plugin in place.

```powershell
powershell.exe -NoProfile -File .\install.ps1 -AppOnly
```

</details>

<details>
<summary>Launch from the plugin hints list</summary>

Clear the Run search field, select ClipHop in the plugin hints and press Enter twice. If ClipHop is last, pressing ↑ once from the empty field selects it.

PowerToys Run 0.102.3290 [lists hints in plugin load order](https://github.com/microsoft/PowerToys/blob/v0.102.3290/src/modules/launcher/PowerLauncher/ViewModel/MainViewModel.cs). Manual reordering and pinning are unavailable. If ClipHop is missing, check that the plugin is enabled and review the [plugin hints setting](https://learn.microsoft.com/windows/powertoys/run).

</details>

## Shortcuts

Press `Ctrl + F` to search, including queries starting with W, S or E. Separate words with spaces to require every term. Search includes the full text, source application, image dimensions and available OCR text. A search with no matches never triggers a Windows history lookup.

| Keys | Action |
| --- | --- |
| `Ctrl + F` or `/` | Focus search. Use the arrow keys and Enter while typing |
| `Tab` | Switch between search and navigation |
| `E` | Open the pen tool from the list or expanded image preview |
| `Ctrl + P` | Cycle through all items, text, images and links |
| `Ctrl + Enter` | Copy the selected clip and close |
| `Ctrl + Delete` | Delete a local entry when navigating the list |
| `↑` / `↓` or `W` / `S` | Preview the previous or next clip |
| `Home` / `End` | Jump to the first or last entry |
| `Space` | Toggle the expanded preview |
| `+` / `−` or mouse wheel | Zoom up to 12× |
| `Ctrl` + arrow keys or drag | Pan across a zoomed image |
| `0` | Fit the image to the preview |
| `Page Up` / `Page Down` | Page through the list or scroll expanded text |
| `Enter` or double-click | Paste into the previous app |
| `Ctrl` + `C` | Copy and close |
| `Esc` | Clear search, return to the list or close the picker |

## Privacy and limits

**Right-click the tray icon** to pause recording, toggle Windows history fallback, clear local history or quit. You can still search local entries while paused.

- Text, images, timestamps, source app names and OCR results are protected with current-user Windows DPAPI under `%LOCALAPPDATA%\ClipHop\History`. ClipHop does not transmit these records. Other programs running as the same user can decrypt them.
- Retention is limited to 30 days, 500 entries, 512 MiB and 16,777,216 text characters in total. The newest copy of each duplicate is retained. Each entry can contain up to one million characters of plain text or a PNG up to 32 MiB and 25 megapixels. Text previews show the first 32,000 characters.
- The picker reads [Windows clipboard history](https://learn.microsoft.com/uwp/api/windows.applicationmodel.datatransfer.clipboard.gethistoryitemsasync) only when local history is empty. It does not bulk-import old items. Clearing all local data disables the fallback. Windows history and sync remain separate.
- [Windows OCR](https://learn.microsoft.com/uwp/api/windows.media.ocr.ocrengine) runs locally on newly recorded images when available. Results depend on installed languages and image quality.
- ClipHop respects [Windows history exclusion flags](https://learn.microsoft.com/windows/win32/dataxchg/clipboard-formats) and skips several password managers. Other apps may copy secrets without marking them. Pause before copying sensitive data.
- ClipHop puts the entry on the clipboard and checks the target window before sending `Ctrl + V`. For elevated apps or editors with custom paste commands, use `Ctrl + C` and paste manually.

<details>
<summary>Installation help and removal</summary>

If Windows blocks the installer, verify the source and contents, check **Unblock** in the ZIP file properties if available, and extract it again. Quit both ClipHop and PowerToys before updating.

The installer registers a task named `ClipHop - Clipboard History` for the signed-in user. It runs at logon and checks every minute. Windows skips the trigger while ClipHop is running. Quitting from the tray stops recording until the next sign-in or manual launch. If registration fails, the installer uses a Startup shortcut with no crash recovery.

To uninstall, remove the task in Task Scheduler, quit both apps, remove the following folders and shortcuts, then restart PowerToys. Your Windows clipboard history stays intact.

- `%LOCALAPPDATA%\Programs\ClipHop`
- `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\ClipHop`
- `%APPDATA%\Microsoft\Windows\Start Menu\Programs\ClipHop.lnk`
- `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\ClipHop.lnk` if present
- `%LOCALAPPDATA%\ClipHop` only if you want to delete saved history and settings

</details>

## Contributing

[Report a bug or suggest a feature](https://github.com/ryoha000/ClipHop/issues/new). For bugs, include steps to reproduce and your Windows, PowerToys and ClipHop versions. **Keep real clipboard contents and personal data out of public issues and screenshots.**

To run the [standalone app](src/ClipHop), use Windows x64 and the .NET 10 SDK. Building the [Run plugin](src/ClipHop.Run) also requires `Wox.Plugin.dll` from PowerToys.

```powershell
git clone https://github.com/ryoha000/ClipHop.git
cd ClipHop
dotnet run --project src/ClipHop
```

<details>
<summary>Test, regenerate screenshots and package the app</summary>

```powershell
# Run the sample-data tests
dotnet run --project tests
dotnet run --project tests -- --window
dotnet run --project tests -- --clipboard
dotnet run --project tests -- --ocr

# Generate the four screenshots with sample data only
dotnet run --project tests -- --screenshots docs

# Optional test using Windows history. Clipboard contents stay out of the output.
dotnet run --project tests -- --history

# Build, test and create out\ClipHop-win-x64.zip
.\build.ps1
# For a custom PowerToys installation
.\build.ps1 -PowerToysDir 'D:\Apps\PowerToys'
```

The screenshots use the [actual ClipHop view](src/ClipHop/Picker.xaml) with [fictional entries](tests/Screenshots.cs). The [coastal train illustration](tests/Samples/coast.jpg) was generated with OpenAI's image generation tool.

</details>
