# フォルダ構成（Assets）

素材の種類 → 用途、の2段で分ける。フォルダ名は英語（スクリプトやツールで
パスを扱いやすくするため）。増やしたくなったら同じ規則で足す。

```
Assets/
├─ Images/          画像
│  ├─ Weapons/      武器アイコン・武器の絵
│  ├─ Equipment/    装備（防具・アクセサリ）の絵
│  ├─ Characters/   キャラ絵・立ち絵
│  ├─ Enemies/      敵の絵
│  ├─ Items/        アイテム・素材の絵
│  ├─ UI/           ボタン・枠・ゲージなど
│  ├─ Backgrounds/  背景
│  └─ Effects/      エフェクト用画像
├─ Audio/           音声
│  ├─ BGM/          曲
│  ├─ SE/           効果音
│  ├─ Voice/        ボイス
│  └─ Ambient/      環境音
├─ Models/          3Dモデル（Characters / Weapons / Equipment / Enemies / Environment / Props）
├─ Animations/      アニメーション（Characters / Weapons / UI）
├─ Materials/       マテリアル（Characters / Environment / Effects / UI）
├─ Prefabs/         プレハブ（Player / Enemies / Weapons / Equipment / Items / Environment / UI / Effects）
├─ Scenes/          シーン
├─ Scripts/         C#（Player / Enemies / Weapons / Equipment / Items / UI / System）
├─ Data/            ScriptableObject等のデータ（Weapons / Equipment / Items / Enemies）
├─ Fonts/           フォント
├─ Shaders/         シェーダ
└─ Editor/          エディタ拡張（MuseBridge）
```

## ルール

- 空フォルダをGitに残すため `.gitkeep` を置いている（Unityは無視する）
- ファイル名は英数字と `_` だけにする（例: `weapon_iron_sword.png`）
- 迷ったら「種類フォルダ → 用途フォルダ」。新しい用途が増えたら
  同じ名前のフォルダを各種類に足す（例: Images/Armor を足したら
  Models/Armor、Data/Armor も）
