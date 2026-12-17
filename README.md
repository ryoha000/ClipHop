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
  PowerToys Run に <kbd>v:</kbd> と入力して <kbd>Enter</kbd>。テキスト、リンク、画像の中の文字を検索できます。
</p>

<p align="center">
  <a href="https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip"><strong>Windows x64 版をダウンロード</strong></a>　·　
  <a href="#はじめに">はじめに</a>　·　
  <a href="https://github.com/ryoha000/ClipHop/releases">リリースノート</a>　·　
  <a href="README.en.md">English</a>
</p>

![左にクリップボード履歴、右に選択中の画像を表示した ClipHop の画面](docs/preview.png)

## キーボードだけで、見つけて貼り付け

| **本文の中から検索** | **画像の細部を確認する** |
| :--- | :--- |
| [![改行を保った撮影メモのプレビュー](docs/text.png)](docs/text.png) | [![列車の画像を拡大して細部を確認](docs/zoom.png)](docs/zoom.png) |
| <kbd>Ctrl</kbd> + <kbd>F</kbd> で検索。末尾の「レモンサイダー」でもメモが見つかります。 | <kbd>Space</kbd> で画面を広げ、ホイールでズーム。拡大したまま前後の画像に移れます。 |

## 画像に手書きして、そのまま貼り付け

画像を選んで <kbd>E</kbd> を押すと、ペンを選択した状態で大きな編集画面が開きます。伝えたい場所をドラッグで囲んで <kbd>Enter</kbd>。元のアプリに書き込み済みの画像を貼り付けます。

[![手書きで列車を囲み、矢印を描いた ClipHop の編集画面](docs/markup.png)](docs/markup.png)

- **描く**　<kbd>1</kbd> 手書き、<kbd>2</kbd> 矢印、<kbd>3</kbd> 四角、<kbd>4</kbd> 丸。6色と3段階の太さから選べます。常駐中は前回の色と太さを覚えています。
- **直す**　<kbd>Ctrl + Z</kbd> で一筆戻し、<kbd>Ctrl + Y</kbd> でやり直し。<kbd>Esc</kbd> で編集を破棄して元の画像に戻ります。
- **コピーだけ**　<kbd>Ctrl + C</kbd> で元の画素数のままクリップボードに出力します。ClipHop の履歴には元画像が残り、編集結果は追加保存されません。編集できる画像は2,500万画素までです。

## はじめに

1. **保存の仕組みを確認する**　v1.2 からはインストール後に常駐し、コピーしたテキストと画像をこのPCに保存します。Windows の履歴は任意です。[履歴とプライバシー](#履歴とプライバシー)もご確認ください。
2. **インストールする**　[配布用 ZIP](https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip) を展開し、PowerToys と ClipHop を終了してから `Install.cmd` を実行します。管理者権限は不要で、.NET ランタイムも同梱しています。
3. **呼び出す**　PowerToys を起動し、貼り付けたい場所にカーソルを置いて PowerToys Run を開きます。`v:` または `ClipHop` を入力して <kbd>Enter</kbd> を押します。
4. **貼り付ける**　履歴を選んで <kbd>Enter</kbd> を押すと元のアプリに貼り付けます。コピーだけなら <kbd>Ctrl</kbd> + <kbd>C</kbd> を使えます。

動作確認環境は Windows 11 x64 と PowerToys Run 0.102.3290.0 です。

<details>
<summary>PowerToys を使わずに起動する</summary>

展開したフォルダーで次のコマンドを実行すると、アプリとショートカットをインストールして自動起動を設定します。既存のプラグインは変更しません。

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

日本語や W・S・E から始まる語は `Ctrl + F` で検索欄に移って入力します。空白で区切るとすべての語が含まれる項目を検索します。アプリ名や画像サイズも検索対象です。検索結果が0件でも Windows の履歴には切り替わりません。

| キー | 操作 |
| --- | --- |
| `Ctrl + F` または `/` | 検索欄に移動。検索中も ↑ / ↓ と Enter で選択・貼り付け |
| `Tab` | 検索欄と一覧を行き来 |
| `E` | 一覧・拡大表示から画像に手書き |
| `Ctrl + P` | すべて → テキスト → 画像 → リンク |
| `Ctrl + Enter` | 選んだ項目をコピーして閉じる |
| `Ctrl + Delete` | 一覧で選んだローカル履歴を1件削除 |
| `↑` / `↓` または `W` / `S` | 前後の履歴をプレビュー |
| `Home` / `End` | 先頭または末尾へ移動 |
| `Space` | 一覧と拡大表示を切り替え |
| `+` / `−` またはホイール | 画像を最大12倍までズーム |
| `Ctrl` + 矢印 またはドラッグ | ズーム中に表示範囲を移動 |
| `0` | 画像全体を表示 |
| `Page Up` / `Page Down` | 一覧をページ移動、拡大表示中は長文をスクロール |
| `Enter` またはダブルクリック | 元のアプリに貼り付け |
| `Ctrl` + `C` | コピーして閉じる |
| `Esc` | 検索の解除、拡大表示から一覧に戻る、または一覧を閉じる |

## 履歴とプライバシー

**トレイのアイコンを右クリック**すると、一時停止、Windows 履歴の利用切り替え、全件削除、終了ができます。停止中も保存済みのローカル履歴は検索できます。

- **ローカル保存**　テキスト、画像、コピー元アプリ名、時刻、画像の認識結果を Windows DPAPI でユーザーごとに暗号化して `%LOCALAPPDATA%\ClipHop\History` に保存します。ClipHop は外部に送信しません。同じユーザーで動く他のプログラムからの保護にはなりません。
- **保存上限**　30日、500件、512 MiB、本文合計約1,677万文字のいずれかに達すると古い項目から整理します。同一内容は最新の1件を保持。1件あたりテキスト100万文字、PNG 32 MiB・2,500万画素までが対象です。テキストは書式なしで保存し、プレビューは先頭32,000文字まで表示します。
- **Windows の履歴**　ローカル履歴が空のときだけ [Win + V の履歴](https://learn.microsoft.com/uwp/api/windows.applicationmodel.datatransfer.clipboard.gethistoryitemsasync) を参照します。過去の項目を一括で取り込むことはありません。ClipHop の全件削除時には自動参照もオフになります。Windows の履歴の削除・同期は別管理です。
- **画像検索**　[Windows OCR](https://learn.microsoft.com/uwp/api/windows.media.ocr.ocrengine) が利用できる場合、記録した画像を端末内で文字認識します。言語パックや画質によって認識できない場合があります。
- **機密情報**　[Windows の履歴除外指定](https://learn.microsoft.com/windows/win32/dataxchg/clipboard-formats)と一部のパスワード管理アプリを除外します。指定のないパスワードや認証コードも記録され得ます。必要に応じてコピー前に一時停止してください。
- **貼り付け先**　選択した項目をクリップボードに設定し、元のウィンドウを確認して `Ctrl + V` を送ります。管理者権限で動作するアプリや独自の貼り付け操作を使うアプリでは、`Ctrl + C` でコピーしてから手動で貼り付けてください。

<details>
<summary>インストールのトラブルとアンインストール</summary>

ZIP のプロパティに「許可する」が表示される場合は、入手元と内容を確認してからチェックを入れ、再度展開してください。更新時は ClipHop と PowerToys の両方を終了してください。

インストーラーはタスクスケジューラに `ClipHop - Clipboard History` を登録します。ログイン時と毎分に起動を試み、実行中は重複起動しません。トレイから終了すると次回ログインまたは手動起動まで記録を再開しません。タスク登録が許可されない環境ではスタートアップショートカットによるログイン起動のみになります。

アンインストール時はタスクスケジューラで上記タスクを削除し、両方のアプリを終了します。以下のフォルダーとショートカットを削除し、PowerToys を起動してください。Windows の履歴は残ります。

- `%LOCALAPPDATA%\Programs\ClipHop`
- `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\ClipHop`
- `%APPDATA%\Microsoft\Windows\Start Menu\Programs\ClipHop.lnk`
- `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\ClipHop.lnk`（存在する場合）
- `%LOCALAPPDATA%\ClipHop`（保存した履歴と設定も消す場合のみ）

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
dotnet run --project tests -- --clipboard
dotnet run --project tests -- --ocr

# このページの4画面をサンプルデータだけで再生成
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
