<p align="center">
  <img src="docs/banner.svg" alt="ClipHop — Clipboard history for PowerToys Run" width="100%">
</p>

<p align="center">
  <a href="https://github.com/ryoha000/ClipHop/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/ryoha000/ClipHop?style=flat-square&amp;logo=github&amp;label=release&amp;color=89eed2&amp;labelColor=182432"></a>
  <a href="https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip"><img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-82c7ff?style=flat-square&amp;labelColor=182432"></a>
  <a href="src/ClipHop"><img alt=".NET 10 with WPF" src="https://img.shields.io/badge/.NET_10-WPF-b9a7ff?style=flat-square&amp;logo=dotnet&amp;logoColor=white&amp;labelColor=182432"></a>
</p>

<p align="center">
  <strong>さっきの画像も、長いメモも。Enter で元のアプリに貼り付け。</strong><br>
  PowerToys Run に <kbd>v:</kbd> と入力して <kbd>Enter</kbd>。Windows の履歴からテキストや画像を呼び出せます。
</p>

<p align="center">
  <a href="https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip"><strong>Windows x64 版をダウンロード</strong></a>　·　
  <a href="#はじめに">はじめに</a>　·　
  <a href="https://github.com/ryoha000/ClipHop/releases">リリースノート</a>　·　
  <a href="README.en.md">English</a>
</p>

![左にクリップボード履歴、右に選択中の画像を表示した ClipHop の画面](docs/preview.png)

## キーボードだけで、見つけて貼り付け

| **長いメモを読む** | **画像の細部を確認する** |
| :--- | :--- |
| [![改行を保った撮影メモのプレビュー](docs/text.png)](docs/text.png) | [![列車の画像を拡大して細部を確認](docs/zoom.png)](docs/zoom.png) |
| <kbd>↑</kbd> <kbd>↓</kbd> または <kbd>W</kbd> <kbd>S</kbd> で移動すると、右側にメモの続きが表示されます。 | <kbd>Space</kbd> で画面を広げ、ホイールでズーム。拡大したまま前後の画像に移れます。 |

## はじめに

1. **履歴をオンにする**　<kbd>Win</kbd> + <kbd>V</kbd> を押し、Windows のクリップボード履歴を有効にします。
2. **インストールする**　[配布用 ZIP](https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip) を展開し、PowerToys と ClipHop を終了してから `Install.cmd` を実行します。管理者権限は不要で、.NET ランタイムも同梱しています。
3. **呼び出す**　PowerToys を起動し、貼り付けたい場所にカーソルを置いて PowerToys Run を開きます。`v:` または `ClipHop` を入力して <kbd>Enter</kbd> を押します。
4. **貼り付ける**　履歴を選んで <kbd>Enter</kbd> を押すと元のアプリに貼り付けます。コピーだけなら <kbd>Ctrl</kbd> + <kbd>C</kbd> を使えます。

動作確認環境は Windows 11 x64 と PowerToys Run 0.102.3290.0 です。

<details>
<summary>PowerToys を使わずに起動する</summary>

展開したフォルダーで次のコマンドを実行すると、アプリとスタートメニューのショートカットだけをインストールできます。既存のプラグインは変更しません。

```powershell
powershell.exe -NoProfile -File .\install.ps1 -AppOnly
```

</details>

<details>
<summary>PowerToys Run の候補から起動する</summary>

入力欄を空にして「プラグイン キーワード」から ClipHop を選び、Enter でキーワードを入力し、もう一度 Enter で起動します。一覧の末尾に ClipHop があれば、空欄から ↑ を1回押すだけで選べます。

PowerToys Run 0.102.3290 の[空欄時の一覧](https://github.com/microsoft/PowerToys/blob/v0.102.3290/src/modules/launcher/PowerLauncher/ViewModel/MainViewModel.cs)はプラグインの読み込み順です。手動での並べ替えや先頭への固定には対応していません。候補が表示されない場合は、Run のプラグイン設定と[プラグインのヒントの表示設定](https://learn.microsoft.com/ja-jp/windows/powertoys/run)を確認してください。

</details>

## ショートカット

| キー | 操作 |
| --- | --- |
| `↑` / `↓` または `W` / `S` | 前後の履歴をプレビュー |
| `Home` / `End` | 先頭または末尾へ移動 |
| `Space` | 一覧と拡大表示を切り替え |
| `+` / `−` またはホイール | 画像を最大12倍までズーム |
| `Ctrl` + 矢印 またはドラッグ | ズーム中に表示範囲を移動 |
| `0` | 画像全体を表示 |
| `Page Up` / `Page Down` | 一覧をページ移動、拡大表示中は長文をスクロール |
| `Enter` またはダブルクリック | 元のアプリに貼り付け |
| `Ctrl` + `C` | コピーして閉じる |
| `Esc` | 拡大表示から一覧へ戻る、または一覧を閉じる |

## 履歴とプライバシー

**ClipHop は常駐しません。** 起動時に [Windows の履歴 API](https://learn.microsoft.com/uwp/api/windows.applicationmodel.datatransfer.clipboard.gethistoryitemsasync) から読み取り、履歴を独自に保存したり外部へ送信したりしません。Run プラグインは起動だけを担当します。デバイス間の同期やピン留めは Windows の設定に従います。

- **保持件数**　[Windows の上限](https://support.microsoft.com/windows/apps/using-the-clipboard)は25件、1件あたり4 MBです。履歴は `Win + V` で削除できます。
- **プレビュー**　テキストは先頭32,000文字、画像は長辺4,096ピクセルかつ1,000万画素まで表示します。貼り付けには元の履歴項目を使います。
- **貼り付け先**　選択した項目をクリップボードに設定し、元のウィンドウを確認して `Ctrl + V` を送ります。管理者権限で動作するアプリや独自の貼り付け操作を使うアプリでは、`Ctrl + C` でコピーしてから手動で貼り付けてください。

<details>
<summary>インストールのトラブルとアンインストール</summary>

ZIP のプロパティに「許可する」が表示される場合は、入手元と内容を確認してからチェックを入れ、再度展開してください。更新時は ClipHop と PowerToys の両方を終了してください。

アンインストールするには両方を終了し、以下のフォルダーとショートカットを削除して PowerToys を起動します。Windows の履歴は残ります。

- `%LOCALAPPDATA%\Programs\ClipHop`
- `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\ClipHop`
- `%APPDATA%\Microsoft\Windows\Start Menu\Programs\ClipHop.lnk`

</details>

## 開発に参加する

[不具合の報告・機能の提案](https://github.com/ryoha000/ClipHop/issues/new)を歓迎します。再現手順と Windows、PowerToys、ClipHop のバージョンを添えてください。**実際のクリップボード履歴や個人情報は投稿しないでください。**

Windows x64 と .NET 10 SDK があれば、[アプリ本体](src/ClipHop)を単体で実行できます。[Run プラグイン](src/ClipHop.Run)を含むビルドには PowerToys の `Wox.Plugin.dll` が必要です。

```powershell
git clone https://github.com/ryoha000/ClipHop.git
cd ClipHop
dotnet run --project src/ClipHop
```

<details>
<summary>テスト、スクリーンショットの再生成、配布用 ZIP の作成</summary>

```powershell
# サンプルデータで表示と選択をテスト
dotnet run --project tests
dotnet run --project tests -- --window

# このページの3画面をサンプルデータだけで再生成
dotnet run --project tests -- --screenshots docs

# 実際の Windows 履歴を使う任意テスト。履歴の内容は出力しません
dotnet run --project tests -- --history

# テスト後に out\ClipHop-win-x64.zip を作成
.\build.ps1
# PowerToys のインストール先を指定する場合
.\build.ps1 -PowerToysDir 'D:\Apps\PowerToys'
```

掲載画像は [ClipHop の実際の画面](src/ClipHop/Picker.xaml)を[架空の履歴](tests/Screenshots.cs)で描画しています。[海沿いの列車のイラスト](tests/Samples/coast.jpg)は OpenAI の画像生成ツールで作成しました。

</details>
