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
  Open PowerToys Run, type <kbd>v:</kbd> and press <kbd>Enter</kbd>. ClipHop reads your Windows clipboard history on demand.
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

## Quick start

1. Press <kbd>Win</kbd> + <kbd>V</kbd> and enable Windows clipboard history.
2. [Download the ZIP](https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip) and extract it. Quit PowerToys and ClipHop, then run `Install.cmd`. The package includes the .NET runtime and installs for your account without administrator privileges.
3. Start PowerToys, enable PowerToys Run and place your cursor where you want to paste. Open Run, type `v:` or `ClipHop` and press <kbd>Enter</kbd>.
4. Select a clip and press <kbd>Enter</kbd> to paste it. Press <kbd>Ctrl</kbd> + <kbd>C</kbd> to copy it instead.

Tested on Windows 11 x64 with PowerToys Run 0.102.3290.0. The app interface is in Japanese.

<details>
<summary>Use ClipHop without PowerToys</summary>

Run this command in the extracted folder to install the app and its Start menu shortcut. It leaves any existing Run plugin in place.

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

| Keys | Action |
| --- | --- |
| `↑` / `↓` or `W` / `S` | Preview the previous or next clip |
| `Home` / `End` | Jump to the first or last entry |
| `Space` | Toggle the expanded preview |
| `+` / `−` or mouse wheel | Zoom up to 12× |
| `Ctrl` + arrow keys or drag | Pan across a zoomed image |
| `0` | Fit the image to the preview |
| `Page Up` / `Page Down` | Page through the list or scroll expanded text |
| `Enter` or double-click | Paste into the previous app |
| `Ctrl` + `C` | Copy and close |
| `Esc` | Return to the list or close ClipHop |

## Privacy and limits

**ClipHop runs only when opened.** It reads the [Windows clipboard history API](https://learn.microsoft.com/uwp/api/windows.applicationmodel.datatransfer.clipboard.gethistoryitemsasync) without saving its own history or sending clips over the network. The Run plugin only launches the picker. Windows manages pinning and cross-device sync.

- [Windows retains up to 25 items, 4 MB each](https://support.microsoft.com/windows/apps/using-the-clipboard). Use `Win + V` to remove entries.
- Text previews show up to 32,000 characters. Image previews are limited to 4,096 pixels on the longest side and 10 megapixels in total. Pasting uses the original entry.
- ClipHop puts the entry on the clipboard and checks the target window before sending `Ctrl + V`. For elevated apps or editors with custom paste commands, use `Ctrl + C` and paste manually.

<details>
<summary>Installation help and removal</summary>

If Windows blocks the installer, verify the source and contents, check **Unblock** in the ZIP file properties if available, and extract it again. Quit both ClipHop and PowerToys before updating.

To uninstall, quit both apps, remove the following directories and shortcut, then restart PowerToys. Your Windows clipboard history stays intact.

- `%LOCALAPPDATA%\Programs\ClipHop`
- `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\ClipHop`
- `%APPDATA%\Microsoft\Windows\Start Menu\Programs\ClipHop.lnk`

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

# Generate the three screenshots with sample data only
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
