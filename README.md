# Switch Browsers

URL に応じてブラウザやプロファイルを自動で切り替える Windows 10 / 11 向けツールです。Windows から受け取った HTTP・HTTPS リンクを、設定したブラウザの実行ファイルへ渡します。

## セットアップ

1. このリポジトリのフォルダーを PowerShell で開き、Windows に含まれる .NET Framework の C# コンパイラでビルドします。生成される `SwitchBrowsers.exe` は `SwitchBrowsers.exe.config`、URL ルールの設定ファイル、登録スクリプトと同じフォルダーに置きます。

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build-SwitchBrowsers.ps1
   ```

2. 設定例を `switch-browsers.json` にコピーし、実行ファイルのパス、プロファイル、URL ルールを編集します。すでに `switch-browsers.json` がある場合は、そのファイルを編集します。

   ```powershell
   Copy-Item .\switch-browsers.example.json .\switch-browsers.json
   ```

3. 登録前に、URL を直接渡して意図したプロファイルで開くことを確認します。設定例では、日本語版 Wikipedia の「ビジネス」が `chrome-business` で開きます。

   ```powershell
   .\SwitchBrowsers.exe 'https://ja.wikipedia.org/wiki/ビジネス'
   ```

4. 登録スクリプトを実行し、Windows の **設定 → アプリ → 既定のアプリ** で **HTTP** と **HTTPS** の両方に **Switch Browsers** を選びます。登録は現在の Windows ユーザーに対して行います。フォルダーを移動した場合は、移動先で再登録してください。

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Register-SwitchBrowsers.ps1
   ```

5. 登録後に Windows の既定のアプリ経由で試すには、`Win+R` で「ファイル名を指定して実行」を開き、テスト URL を貼り付けて Enter を押します。URL と期待する起動先は [test-links.txt](test-links.txt) に記載しています。

## ブラウザの使い分け

### ブラウザごとに使い分ける

`switch-browsers.json` の `browsers` に、起動先の名前と `executable`（実行ファイルの絶対パス）を指定します。Chrome と Edge を使い分けるだけなら、たとえば `chrome` に `chrome.exe`、`edge` に `msedge.exe` の絶対パスを指定します。`arguments` は省略でき、URL ルールの `browser` に起動先の名前を書きます。

### 同じブラウザでプロファイルごとに使い分ける

同じ Chrome や Edge を個人用と仕事用に分ける場合は、同じ実行ファイルを複数の名前で登録し、`arguments` で使うフォルダーを指定します。

- `--user-data-dir=<フォルダーの絶対パス>` は、ユーザーデータを保存する親フォルダーを指定します。
- `--profile-directory=<フォルダー名>` は、その親フォルダー内の `Default` や `Profile 2` などのプロファイルを選びます。

### 参考資料

ユーザーデータフォルダーの仕組みや既存プロファイルのパスの確認方法は、各ブラウザの公式資料を参照してください。

- Chrome のユーザーデータフォルダーとプロファイルのパス。 [Chromium の公式資料](https://chromium.googlesource.com/chromium/src/+/HEAD/docs/user_data_dir.md)
- Edge のユーザーデータフォルダーとプロファイルのパス。 [Microsoft Edge の UserDataDir](https://learn.microsoft.com/ja-jp/deployedge/microsoft-edge-policies/userdatadir) [Microsoft Edge のプロファイルパス](https://learn.microsoft.com/ja-jp/deployedge/edge-learnmore-create-user-directory-vars)

## URL ルール

### 設定例

以下はリポジトリに同梱している設定例です。`switch-browsers.json` にコピーし、実行ファイルとプロファイルのパスを使う PC に合わせます。 [switch-browsers.example.json](switch-browsers.example.json)

```json
{
  "browsers": {
    "chrome-personal": {
      "executable": "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
      "arguments": [
        "--user-data-dir=D:\\Chrome\\personal",
        "--profile-directory=Default"
      ]
    },
    "chrome-business": {
      "executable": "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
      "arguments": [
        "--user-data-dir=D:\\Chrome\\business",
        "--profile-directory=Default"
      ]
    },
    "edge-profile2": {
      "executable": "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe",
      "arguments": ["--profile-directory=Profile 2"]
    }
  },
  "rules": [
    {
      "url": "https://ja.wikipedia.org/wiki/ビジネス",
      "match": "prefix",
      "browser": "chrome-business"
    },
    {
      "url": "https://ja.wikipedia.org/",
      "match": "prefix",
      "browser": "chrome-personal"
    },
    {
      "url": "https://www.bing.com/",
      "match": "exact",
      "browser": "edge-profile2"
    }
  ],
  "defaultBrowser": "chrome-personal"
}
```

### 設定の読み方

#### `browsers`（起動先）

| 項目 | 説明 |
| --- | --- |
| 起動先の名前 | `chrome-personal` など、URL ルールや `defaultBrowser` で指定する名前。 |
| `executable` | ブラウザの実行ファイル（`.exe`）の絶対パス。 |
| `arguments` | 起動時に渡す引数の配列。省略可。例 `["--profile-directory=Profile 2"]` |

この設定例では、`chrome-personal` と `chrome-business` は同じ `chrome.exe` を使います。どちらも `Default` プロファイルですが、親フォルダーがそれぞれ `D:\Chrome\personal` と `D:\Chrome\business` なので、別々の環境で開きます。`edge-profile2` は Edge の通常のユーザーデータフォルダー内にある `Profile 2` を使います。

#### `rules`（URL の振り分け）

| 項目 | 説明 |
| --- | --- |
| `url` | 照合の基準となる HTTP または HTTPS の絶対 URL。 |
| `match` | `exact` はパス全体の一致。`prefix` は指定したパスとその下位パスに一致し、`/` を指定するとサイト全体に一致。 |
| `browser` | 一致したときの起動先。`browsers` に登録した名前を指定。 |

`rules` は上から順に評価し、最初に一致したルールを使います。日本語版 Wikipedia の `/wiki/ビジネス` は先頭のルールで `chrome-business` に振り分けられます。`/wiki/ビジネスマン` には次のサイト全体のルールが適用され、`chrome-personal` で開きます。Bing のトップページは `exact` のルールで `edge-profile2` で開きます。

`defaultBrowser` は一致するルールがない場合の起動先です。この例では Bing の画像検索などが `chrome-personal` で開きます。

URL の照合では、スキーム、ホスト、有効ポートも比較します。クエリ文字列とフラグメントは判定から除外するため、`https://www.bing.com/?setlang=ja#top` も `edge-profile2` で開きます。元の URL はブラウザに最後の引数として渡されます。URL パス内の `%2F` は区切り文字として扱いません。`SwitchBrowsers.exe.config` で .NET Framework の URI パーサーがこの文字を展開しないように設定しています。 [Microsoft Learn](https://learn.microsoft.com/ja-jp/dotnet/framework/configure-apps/file-schema/network/schemesettings-element-uri-settings)

設定はリンクを開くたびに読み込みます。`switch-browsers.json` がない場合は `browser-rules.txt` のホストルールを適用します。ファイルがないか該当するルールがなければ、前面アプリが ChatGPT または Codex のときは Edge、それ以外は Chrome を使います。

起動結果を確認するには、実行ファイルと同じ書き込み可能なフォルダーに空の `diagnostics.on` を作成します。`diagnostics.log` に時刻、前面プロセス名、ブラウザの設定名、起動結果が記録されます。

## Switch Browsers の登録解除

Switch Browsers の登録を解除するには、HTTP と HTTPS を別のアプリに切り替えてから実行します。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Register-SwitchBrowsers.ps1 -Unregister
```

## 登録されるレジストリ

`Register-SwitchBrowsers.ps1` は、現在のユーザーの `HKEY_CURRENT_USER`（`HKCU`）に次の値を登録します。値の型はすべて `REG_SZ`（文字列）です。

| キー（`HKCU\` からの相対パス） | 値の名前 | 値のデータ |
| --- | --- | --- |
| `Software\Clients\StartMenuInternet\SwitchBrowsers` | （既定） | `Switch Browsers` |
| `Software\Clients\StartMenuInternet\SwitchBrowsers\shell\open\command` | （既定） | `"<exe の絶対パス>"` |
| `Software\Clients\StartMenuInternet\SwitchBrowsers\Capabilities` | `ApplicationName` | `Switch Browsers` |
| `Software\Clients\StartMenuInternet\SwitchBrowsers\Capabilities` | `ApplicationDescription` | `Open web links in a browser or profile selected by URL rules.` |
| `Software\Clients\StartMenuInternet\SwitchBrowsers\Capabilities\URLAssociations` | `http` | `SwitchBrowsers.Url` |
| `Software\Clients\StartMenuInternet\SwitchBrowsers\Capabilities\URLAssociations` | `https` | `SwitchBrowsers.Url` |
| `Software\Classes\SwitchBrowsers.Url` | （既定） | `Switch Browsers URL` |
| `Software\Classes\SwitchBrowsers.Url` | `URL Protocol` | 空文字列 |
| `Software\Classes\SwitchBrowsers.Url\shell\open\command` | （既定） | `"<exe の絶対パス>" "%1"` |
| `Software\RegisteredApplications` | `SwitchBrowsers` | `Software\Clients\StartMenuInternet\SwitchBrowsers\Capabilities` |

「（既定）」は名前のない値です。`<exe の絶対パス>` には、登録スクリプトと同じフォルダーにある `SwitchBrowsers.exe` の絶対パスが入ります。Windows は `Capabilities` の情報を使って Switch Browsers を HTTP・HTTPS の候補に表示します。既定に選んだ状態でリンクを開くと、Windows が `SwitchBrowsers.Url` の起動コマンドの `%1` に URL を渡します。

`-Unregister` は、アプリ専用の `StartMenuInternet\SwitchBrowsers` と `Classes\SwitchBrowsers.Url` を配下ごと削除します。共有キーの `RegisteredApplications` からは `SwitchBrowsers` の値だけを削除します。
