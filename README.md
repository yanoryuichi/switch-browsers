# Switch Browsers

**リンクを開くと、URL に応じて決めたブラウザとプロファイルで開く Windows 10 / 11 向けのツールです。**

チャットやメール、PDF などのリンクを開くとき、Windows は既定のブラウザを 1 つしか使えません。Switch Browsers を既定のブラウザに設定すると、受け取った URL を設定ファイルのルールと照合し、仕事用の Chrome、個人用の Chrome、Edge の別プロファイルなどに振り分けて開きます。

![メールやエディタのリンクを、URL に応じて個人用・仕事用・勉強用のブラウザに振り分ける図](docs/images/routing.png)

## こんなときに便利

- 仕事用と個人用で Chrome のプロファイルを分けていて、社内システムのリンクは毎回仕事用で開きたい
- 特定のサイトだけ Edge で開きたい
- 間違ったプロファイルで開いたリンクを、コピーして別のウィンドウに貼り直す手間をなくしたい

## 特徴

- **URL 単位で振り分け。** ホストだけでなくパスまで照合できます（前方一致 `prefix`、完全一致 `exact`）。
- **プロファイル単位で使い分け。** 同じブラウザでも、起動引数（`--user-data-dir`、`--profile-directory`）を変えて別の起動先として登録できます。
- **設定は JSON ファイル 1 つ。** リンクを開くたびに読み込むため、編集後に再起動や再登録は不要です。
- **軽量。** 常駐せず、リンクを開いたときだけ起動します。追加のランタイムは不要で、Windows に含まれる .NET Framework で動きます。
- **管理者権限は不要。** 登録先は現在のユーザーのレジストリ（`HKCU`）だけです。

## 動作環境

- Windows 10 / 11
- .NET Framework 4.x（Windows に標準で含まれています）
- 振り分け先のブラウザ（Chrome、Edge など、コマンドラインで URL を受け取るブラウザ）

## インストール

### 1. ビルドから登録まで

リポジトリのフォルダーを PowerShell で開き、次の順に実行します。ビルドには Windows に含まれる .NET Framework の C# コンパイラを使います。

![PowerShell でビルド、設定ファイルの作成、動作確認、登録を行う例](docs/images/powershell.png)

1. **ビルドします。** 生成される `SwitchBrowsers.exe` は、`SwitchBrowsers.exe.config`、設定ファイル、登録スクリプトと同じフォルダーに置いたまま使います。

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build-SwitchBrowsers.ps1
   ```

2. **設定ファイルを作ります。** 設定例を `switch-browsers.json` にコピーし、実行ファイルのパス、プロファイル、URL ルールを自分の PC に合わせて編集します（書き方は「[設定](#設定)」を参照）。すでに `switch-browsers.json` がある場合は、そのファイルを編集します。

   ```powershell
   Copy-Item .\switch-browsers.example.json .\switch-browsers.json
   ```

3. **動作を確認します。** 登録前に URL を直接渡し、意図したプロファイルで開くことを確かめます。設定例では、Slack が仕事用の `chrome-work` で開きます。

   ```powershell
   .\SwitchBrowsers.exe 'https://app.slack.com/client'
   ```

4. **Windows に登録します。** 登録は現在の Windows ユーザーに対して行います。フォルダーを移動した場合は、移動先で再登録してください。

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Register-SwitchBrowsers.ps1
   ```

### 2. 既定のアプリに設定

Windows の **設定 → アプリ → 既定のアプリ** を開き、上部の検索欄に `http` と入力します。表示されたアプリを選び、一覧から **Switch Browsers** を選んで **既定値を設定する** を押します。

![http リンクの既定のアプリとして Switch Browsers を選ぶ画面](docs/images/default-apps-http.png)

続けて検索欄に `https` と入力し、同じ手順で **Switch Browsers** を選びます。HTTP と HTTPS の両方が Switch Browsers になれば設定は完了です。

![HTTP と HTTPS の両方が Switch Browsers に設定された状態](docs/images/default-apps-done.png)

### 3. 既定のアプリ経由で確認

`Win+R` で「ファイル名を指定して実行」を開き、テスト URL を貼り付けて Enter を押します。URL と期待する起動先は [test-links.txt](test-links.txt) に記載しています。ブラウザ内でリンクをクリックすると、Switch Browsers を経由せずにそのブラウザで開くことがあるため、確認には `Win+R` を使います。

> README の画像は説明用に作成したイメージです。実際の画面は Windows のバージョンや設定によって異なります。画像の元になる HTML は [docs/images/src](docs/images/src) にあります。

## 設定

設定は `SwitchBrowsers.exe` と同じフォルダーの `switch-browsers.json` に書きます。起動先のブラウザを `browsers` に登録し、どの URL をどの起動先で開くかを `rules` に書きます。

### ブラウザの使い分け

#### ブラウザごとに使い分ける

`switch-browsers.json` の `browsers` に、起動先の名前と `executable`（実行ファイルの絶対パス）を指定します。Chrome と Edge を使い分けるだけなら、たとえば `chrome` に `chrome.exe`、`edge` に `msedge.exe` の絶対パスを指定します。`arguments` は省略でき、URL ルールの `browser` に起動先の名前を書きます。

#### 同じブラウザでプロファイルごとに使い分ける

同じ Chrome や Edge を個人用と仕事用に分ける場合は、同じ実行ファイルを複数の名前で登録し、`arguments` で使うフォルダーを指定します。

- `--user-data-dir=<フォルダーの絶対パス>` は、ユーザーデータを保存する親フォルダーを指定します。
- `--profile-directory=<フォルダー名>` は、その親フォルダー内の `Default` や `Profile 2` などのプロファイルを選びます。

#### 参考資料

ユーザーデータフォルダーの仕組みや既存プロファイルのパスの確認方法は、各ブラウザの公式資料を参照してください。

- Chrome のユーザーデータフォルダーとプロファイルのパス。 [Chromium の公式資料](https://chromium.googlesource.com/chromium/src/+/HEAD/docs/user_data_dir.md)
- Edge のユーザーデータフォルダーとプロファイルのパス。 [Microsoft Edge の UserDataDir](https://learn.microsoft.com/ja-jp/deployedge/microsoft-edge-policies/userdatadir) [Microsoft Edge のプロファイルパス](https://learn.microsoft.com/ja-jp/deployedge/edge-learnmore-create-user-directory-vars)

### 設定例

以下はリポジトリに同梱している設定例です。`switch-browsers.json` にコピーし、実行ファイルとプロファイルのパスを使う PC に合わせます。 [switch-browsers.example.json](switch-browsers.example.json)

```json
{
  "browsers": {
    "chrome-personal": {
      "executable": "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
      "arguments": [
        "--user-data-dir=D:\\Browsers\\personal",
        "--profile-directory=Default"
      ]
    },
    "chrome-work": {
      "executable": "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
      "arguments": [
        "--user-data-dir=D:\\Browsers\\work",
        "--profile-directory=Default"
      ]
    },
    "edge-study": {
      "executable": "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe",
      "arguments": ["--profile-directory=Profile 2"]
    }
  },
  "rules": [
    {
      "url": "https://app.slack.com/",
      "match": "prefix",
      "browser": "chrome-work"
    },
    {
      "url": "https://teams.microsoft.com/",
      "match": "prefix",
      "browser": "chrome-work"
    },
    {
      "url": "https://www.udemy.com/",
      "match": "prefix",
      "browser": "edge-study"
    },
    {
      "url": "https://www.coursera.org/",
      "match": "prefix",
      "browser": "edge-study"
    },
    {
      "url": "https://www.youtube.com/@TEDEd",
      "match": "prefix",
      "browser": "edge-study"
    },
    {
      "url": "https://www.youtube.com/",
      "match": "prefix",
      "browser": "chrome-personal"
    },
    {
      "url": "https://www.amazon.co.jp/",
      "match": "prefix",
      "browser": "chrome-personal"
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

この設定例では、個人用・仕事用・勉強用の 3 つの起動先を用意しています。個人用の `chrome-personal` と仕事用の `chrome-work` は同じ `chrome.exe` を使います。どちらも `Default` プロファイルですが、親フォルダーがそれぞれ `D:\Browsers\personal` と `D:\Browsers\work` なので、ログイン状態や履歴が分かれた別々の環境で開きます。勉強用の `edge-study` は、Edge の通常のユーザーデータフォルダー内にある `Profile 2` を使います。

#### `rules`（URL の振り分け）

| 項目 | 説明 |
| --- | --- |
| `url` | 照合の基準となる HTTP または HTTPS の絶対 URL。 |
| `match` | `exact` はパス全体の一致。`prefix` は指定したパスとその下位パスに一致し、`/` を指定するとサイト全体に一致。 |
| `browser` | 一致したときの起動先。`browsers` に登録した名前を指定。 |

`rules` は上から順に評価し、最初に一致したルールを使います。この例では、Slack と Teams は仕事用、Udemy と Coursera は勉強用、YouTube と Amazon は個人用で開きます。YouTube の TED-Ed チャンネル（`/@TEDEd` とその下位パス）は、YouTube 全体のルールより上にある個別のルールが先に一致するため、勉強用で開きます。`prefix` はパスの区切りで判定するので、`/@TEDEdition` のような先頭が似ている別のパスは YouTube 全体のルールで個人用になります。

`defaultBrowser` は一致するルールがない場合の起動先です。この例では、ルールにないサイトはすべて個人用の `chrome-personal` で開きます。

## トラブルシューティング

設定ファイルの誤りやブラウザが見つからない場合は、エラーメッセージのダイアログが表示されます。

起動結果を確認するには、実行ファイルと同じ書き込み可能なフォルダーに空の `diagnostics.on` を作成します。`diagnostics.log` に時刻、前面プロセス名、ブラウザの設定名、起動結果が記録されます。

## アンインストール

HTTP と HTTPS の既定のアプリを別のブラウザに切り替えてから、次のコマンドで登録を解除します。その後、フォルダーごと削除できます。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Register-SwitchBrowsers.ps1 -Unregister
```

## 詳細

### URL の照合

URL の照合では、スキーム、ホスト、有効ポートも比較します。ホストは完全一致で比較するため、`https://udemy.com/` は `https://www.udemy.com/` のルールに一致しません。HTTP の `http://www.udemy.com/` も HTTPS のルールには一致しません。クエリ文字列とフラグメントは判定から除外するため、`https://www.youtube.com/@TEDEd?sub=1#top` も TED-Ed のルールに一致します。元の URL はブラウザに最後の引数として渡されます。URL パス内の `%2F` は区切り文字として扱いません。`SwitchBrowsers.exe.config` で .NET Framework の URI パーサーがこの文字を展開しないように設定しています。 [Microsoft Learn](https://learn.microsoft.com/ja-jp/dotnet/framework/configure-apps/file-schema/network/schemesettings-element-uri-settings)

設定はリンクを開くたびに読み込みます。`switch-browsers.json` がない場合は `browser-rules.txt` のホストルールを適用します。ファイルがないか該当するルールがなければ、前面アプリが ChatGPT または Codex のときは Edge、それ以外は Chrome を使います。

### 登録されるレジストリ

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

## ライセンス

[LICENSE](LICENSE) を参照してください。
