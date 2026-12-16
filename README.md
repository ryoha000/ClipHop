# ClipHop

PowerToys Run から開ける Windows 用クリップボード履歴ビューアです。テキストや画像をコピー時刻の新しい順に並べ、選んだ項目を元のアプリに貼り付けます。ClipHop は常駐しません。

[Windows x64 版をダウンロード](https://github.com/ryoha000/ClipHop/releases/latest/download/ClipHop-win-x64.zip) · [リリース一覧](https://github.com/ryoha000/ClipHop/releases)

![ClipHop の一覧と選択中の画像のプレビュー](docs/preview.png)

左の履歴を移動すると、右側のプレビューが自動で切り替わります。画像をクリックするか `Space` を押すと、作業領域の約92%の幅と高さまでウィンドウが広がります。拡大表示中も W / S で前後の画像やテキストを確認でき、Enter でそのまま貼り付けられます。

## インストール

Windows 11 x64、PowerToys Run 0.102.3290.0 で動作確認しています。配布用 ZIP には .NET デスクトップランタイムが含まれます。

1. `Win + V` で Windows のクリップボード履歴をオンにします。
2. ZIP のプロパティに「許可する」が表示される場合は、入手元と内容を確認してからチェックを入れ、ZIP を展開します。
3. PowerToys と ClipHop を終了し、展開先の `Install.cmd` を実行します。管理者権限は不要です。
4. PowerToys を起動し、PowerToys Run を有効にします。

アプリだけを使う場合は、展開したフォルダーで `powershell.exe -NoProfile -File .\install.ps1 -AppOnly` を実行します。スタートメニューに ClipHop が登録されます。すでに導入済みのプラグインは変更しません。

## 使い方

貼り付けたい場所にカーソルを置いてから、PowerToys Run を開きます。起動キーは PowerToys の設定に従います。

- **名前で開く**　`ClipHop` を入力して Enter を押します。
- **短く入力する**　半角の `v:` を入力して Enter を押します。
- **候補から開く**　入力欄を空にして「プラグイン キーワード」から ClipHop を選び、Enter でキーワードを入力し、もう一度 Enter で起動します。ClipHop が一覧の末尾にある場合は、空欄から ↑ を1回押すと選べます。

PowerToys Run 0.102.3290 の[空欄時の一覧](https://github.com/microsoft/PowerToys/blob/v0.102.3290/src/modules/launcher/PowerLauncher/ViewModel/MainViewModel.cs)はプラグインの読み込み順に表示されます。並べ替えや先頭への固定には対応していません。前回の検索語が選択されているときは、そのまま `v:` を入力して置き換えられます。候補が表示されないときは、Run のプラグイン設定と[プラグインのヒントの表示設定](https://learn.microsoft.com/ja-jp/windows/powertoys/run)を確認してください。

| キー | 操作 |
| --- | --- |
| ↑ / ↓ または W / S | 前後の項目へ移動 |
| Home / End | 先頭または末尾へ移動 |
| Space | 拡大表示と左右分割表示を切り替え |
| + / − またはホイール | 画像をズーム。ホイールではポインターの位置を中心に拡大 |
| Ctrl + 矢印 またはドラッグ | ズーム中に見たい範囲へ移動 |
| 0 | 画像全体が収まる倍率に戻す |
| Page Up / Page Down | 一覧をページ移動、またはプレビューの長文をスクロール |
| Enter | 選択した項目を元のアプリに貼り付け |
| Ctrl + C | クリップボードにコピーして閉じる |
| Esc | 拡大表示から一覧へ戻る、または一覧を閉じる |

ダブルクリックでも貼り付けられます。貼り付け先のウィンドウを確認し、選択した履歴をクリップボードに設定してから Ctrl + V を送信します。管理者権限で動作するアプリや Ctrl + V に対応しないアプリでは、Ctrl + C で選んで貼り付け先の操作を使ってください。貼り付け後も選んだ内容がクリップボードに残ります。

## 履歴とプライバシー

- 起動時に [Windows の履歴 API](https://learn.microsoft.com/uwp/api/windows.applicationmodel.datatransfer.clipboard.gethistoryitemsasync) から読み取ります。ClipHop 自身は履歴をファイルに保存せず、ネットワークにも送信しません。Run プラグインは起動だけを担当し、履歴の内容を検索結果に渡しません。
- [Windows の保持上限](https://support.microsoft.com/windows/apps/using-the-clipboard) は25件、1件あたり4 MBです。履歴の有効化前や対象外の形式、大きな画像など、Windows が保持していない内容は表示できません。デバイス間の同期とピン留めは Windows の設定に従います。
- 長文のプレビューは先頭32,000文字までです。画像のプレビューは長辺4,096ピクセル、合計1,000万画素を上限とし、縦横比を保って表示します。貼り付けには元の履歴項目を使います。
- 画面共有中は表示内容にご注意ください。履歴の削除は Win + V から行えます。

## ソースからビルド

Windows x64、.NET 10 SDK、PowerToys Run の `Wox.Plugin.dll` が必要です。既定ではユーザーごと、または全ユーザー用の PowerToys インストール先を参照します。

```powershell
.\build.ps1
# インストール先が異なる場合
.\build.ps1 -PowerToysDir 'D:\Apps\PowerToys'
```

ビルドとテストに成功すると `out\ClipHop-win-x64.zip` を生成します。プラグインが不要なら `dotnet run --project src/ClipHop` でアプリ単体を起動できます。

```powershell
# サンプルデータだけで表示と選択をテスト
dotnet run --project tests
# サンプル画面の生成
dotnet run --project tests -- --preview docs/preview.png
# 非表示のテストウィンドウで拡大・ズーム・選択位置の復元を確認
dotnet run --project tests -- --window
# 実際の履歴から件数・サムネイル数・並び順と画像の読み込みを確認。内容は出力しません
dotnet run --project tests -- --history
```

## アンインストール

ClipHop と PowerToys を終了して以下のフォルダーとショートカットを削除し、PowerToys を起動してください。Windows のクリップボード履歴には影響しません。

- `%LOCALAPPDATA%\Programs\ClipHop`
- `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\ClipHop`
- `%APPDATA%\Microsoft\Windows\Start Menu\Programs\ClipHop.lnk`
