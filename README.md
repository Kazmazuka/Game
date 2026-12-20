# Game

Unity game project, developed with Muse.

## セットアップ（PC側）

1. Unity Hub で新規プロジェクトを作る（3D / URP など、テンプレートは相談して決める）
2. そのプロジェクトフォルダでこのリポジトリを取り込む
   - 例: プロジェクト直下で `git init` → `git remote add origin https://github.com/Kazmazuka/Game.git` → `git pull origin main`
   - 既に同名ファイルがある場合は上書き確認が出るので、Muse に相談
3. Unity を開き直すと `Assets/Editor/MuseBridge` が読み込まれる
4. メニュー **Window > Muse Bridge** → **Enable bridge** にチェック
   （事前に Tailscale を起動しておくこと）
5. Muse に「Unity 繋いで」と言う。初回だけ Unity 側で Accept を押す

## 運用ルール

- スクリプト・素材・シーンはこのリポジトリで履歴管理する
- Muse が変更したら、PC側で `git pull` してから Unity を開く
- Unity で作業したら、PC側で commit & push する
- `Library/` など生成物は .gitignore 済み。コミットしない
