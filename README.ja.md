[![English](docs/images/language-en-idle.svg)](README.md) [![한국어](docs/images/language-ko-idle.svg)](README.ko.md) [![日本語](docs/images/language-ja-active.svg)](README.ja.md) [![简体中文](docs/images/language-zh-CN-idle.svg)](README.zh-CN.md)

# <img src="src/TapCue.png" width="42" alt=""> TapCue

TapCue は、Windows の画面に指定した文字や画像が現れたら、選んだ場所をクリックします。たとえば、レポートの書き出しが終わったら「結果を表示」をクリックする、といった繰り返し作業に使えます。

## ダウンロードと起動

**[Windows x64 版 TapCue.exe をダウンロード](https://github.com/GYJeong-AI/TapCue/releases/latest/download/TapCue.exe)** して開くだけで使えます。インストールは不要です。未署名のため Windows が警告を表示する場合があります。[リリースページ](https://github.com/GYJeong-AI/TapCue/releases/latest)で SHA-256 を確認できます。

1. **練習 → 実行** を選び、確認後に練習ウィンドウを前面にします。マウスを動かさずに待つと START、FINISH の順にクリックして停止します。
2. 初期設定は **画面全体** です。モニターまたはウィンドウを選び、枠を確認して **撮影** を押します。**検索** で目印を、**クリック** でボタンの内側を囲みます。
3. 確認間隔と回数を設定し、**プレビュー** で位置を確認します。画面の切り替えに合わせて操作を続けるには **次を追加** を選びます。

![クリック範囲の編集](images/editor-ja.png)

**Ctrl + Alt + F8** で停止、**Ctrl + Alt + F10** で一時停止・再開します。

画面全体を選んだ場合は、カウントダウンが終わるまでに対象のウィンドウを前面にしてください。そのウィンドウ内だけをクリックし、別の画面に切り替えると一時停止します。照準ボタンで範囲を再確認できます。

表示言語は Windows の設定に従います。右上の言語メニューで変更し、**システム設定** で元に戻せます。

文字は見た目で照合します。書体や配置が変わったら別画像を追加してください。プロファイルを共有する前に登録画像も確認し、自動化が許可された環境でのみ使用してください。

![アプリ情報とライセンス](images/about-ja.png)

[ビルドとテスト](BUILD.md) · [更新](https://github.com/GYJeong-AI/TapCue/releases) · [不具合の報告・機能の提案](https://github.com/GYJeong-AI/TapCue/issues) · [開発者サイト](https://gyjeong-ai.github.io/)
