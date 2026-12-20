# WalkScape

**歩くたび、世界が変わる。**

身体動作と連動する水面の波紋・光の表現を通して、歩くこと自体を楽しめる体験を目指すインタラクティブコンテンツです。

![Unityで複数の波紋を生成した開発画面](docs/images/ripple-demo.png)

*Unityでの実装画面（2026年11月の開発版）。左：Sceneビュー、右：Gameビュー。*

## 作品概要

歩行を単なる移動手段ではなく、周囲の環境に働きかける体験として捉え、足元の仮想空間が動作に反応するシステムを開発しています。将来的には床面投影やMR（複合現実）を活用した歩行体験への応用を目指しています。

2026年11月の学内展示では、タブレット端末から操作できる波紋生成システムを展示しました。現在はUnity上での足入力処理や床面投影に向けた描画システムの改善を進めています。

| 項目 | 内容 |
| --- | --- |
| 開発期間 | 2026年 ～ 現在 |
| 開発形態 | ゼミ活動・個人開発 |
| 担当範囲 | 企画・設計・実装・展示 |
| 使用言語 | C#、HTML / CSS / JavaScript（タブレット入力画面） |
| 開発環境 | Unity 6.3 LTS（6000.3.10f1）、URP 17.3.0 |
| 使用技術 | 動的メッシュ生成、HTTP通信、接地判定、入力状態管理、Git / GitHub |

## 主な実装機能

- **波紋の生成・合成**：入力位置から波を伝播させ、時間・距離に応じて減衰させる。最大10個の波紋を同時に管理。
- **動的水面メッシュ**：格子状の点群を頂点として水面を構成し、波の高さに合わせてリアルタイムに更新。
- **Sparkle演出**：波紋の広がりに同期して宝石を発光させる。入力強度に応じて発光範囲と色（青・紫・金）を変化させる。
- **外部端末入力**：タブレットのブラウザからHTTP経由でタップ位置と接触時間を受信し、波紋に変換。
- **足入力処理**：Unity上の足裏位置から下降速度を推定し、着地位置と踏み込みの強さに応じて波紋を生成。
- **床面投影向け調整**：投影カメラのアスペクト比や対象範囲に合わせてグリッドを再生成し、表示範囲を調整。

## システム構成

```text
マウス / タブレット（HTTP） / 足の位置（Transform）
                         ↓
             入力位置・強度の取得
                         ↓
                   RippleManager
                   ↙          ↘
        Grid / Point         SparkleManager
              ↓                    ↓
          MeshSurface          Gemの発光
```

主要なC#スクリプトは [Assets/Project/Scripts](Assets/Project/Scripts) にまとめています。

| スクリプト | 役割 |
| --- | --- |
| [Sc_GridGen](Assets/Project/Scripts/Sc_GridGen.cs) / [Sc_Point](Assets/Project/Scripts/Sc_Point.cs) | 点群の生成、位置・高さ情報の管理、投影範囲調整 |
| [Sc_Ripple](Assets/Project/Scripts/Sc_Ripple.cs) / [Sc_RippleManager](Assets/Project/Scripts/Sc_RippleManager.cs) | 波の到達時間、振動・減衰の計算、複数波紋の合成 |
| [Sc_MeshSurface](Assets/Project/Scripts/Sc_MeshSurface.cs) | 点群の位置から水面メッシュを構築・更新 |
| [Sc_SparkleManager](Assets/Project/Scripts/Sc_SparkleManager.cs) | 波に同期する発光と色の制御 |
| [Sc_TabletInputReceiver](Assets/Project/Scripts/Sc_TabletInputReceiver.cs) / [Sc_PointSelector](Assets/Project/Scripts/Sc_PointSelector.cs) | タブレット・マウス入力 |
| [Sc_FootVelocity](Assets/Project/Scripts/Sc_FootVelocity.cs) / [Sc_FootContactDetector](Assets/Project/Scripts/Sc_FootContactDetector.cs) / [Sc_FootRippleInput](Assets/Project/Scripts/Sc_FootRippleInput.cs) | 足裏速度の推定、接地判定、入力強度への変換 |

## 技術的な工夫

### 1. 複数波紋の管理と滑らかな水面

発生地点から各点までの距離と伝播速度を用いて到達時間を計算し、正弦波に時間・距離減衰を適用しています。個々の波紋の変位を合成して点群の高さに反映することで、複数の入力が重なった際にも水面を連続的に更新します。

水面メッシュは通常モードに加え、2倍・4倍の細分化とバイリニア／Catmull–Rom補間に対応。シミュレーション用の点群と描画用のメッシュ密度を分離しています。

### 2. HTTP通信と外部端末連携

Unity内にHTTPリスナーを実装し、タブレットのブラウザに操作画面を配信します。タップ位置（正規化座標）と接触時間をJSONで受け取り、スレッドセーフなキューを介してUnityのメインスレッドで処理。最も近い点を波紋の発生源とし、短い接触ほど強い入力として扱います。

### 3. 足入力と接地状態の管理

足裏の位置差分から鉛直方向の速度を推定し、空中・接地の状態を管理します。接地と離地で異なる閾値を使用し、接地中に波紋が繰り返し生成されることを防ぎます。また、速度の平滑化と異常な位置変化の除外を行い、下降速度を波紋の強度に変換しています。

現段階ではUnityのTransformを入力源とした実装であり、実際のモーションキャプチャやMR機器との統合は今後の課題です。

## 動作確認方法

1. リポジトリをクローンし、Unity Hubからプロジェクトを開く。
2. Unity 6000.3.10f1で [SampleScene](Assets/Project/Scenes/SampleScene.unity) を開き、Playモードにする。
3. タブレット入力を試す場合は、同一の信頼できるローカルネットワーク上で、ブラウザから `http://<Unity実行PCのIPアドレス>:8080/` にアクセスする。
4. 波紋は画面上のタップ位置と接触時間に応じて変化する。マウス入力や足Transformを用いた入力処理も実装している。

※ HTTPリスナーは展示・開発用であり、認証を備えた公開Webサービスではありません。インターネットへの公開は想定していません。

## 今後の展望

- Viconなどのモーションキャプチャと足入力システムの連携
- 床面投影・MR機器を用いた実空間との統合
- 歩行動作と視覚的フィードバックの関係の検証・評価
- 描画パフォーマンスと体験の改善

![歩行によって足元に波紋が広がるコンセプトビジュアル](docs/images/concept.png)

*構想段階のコンセプトイメージ（AI生成）。実際の動作画面ではありません。*

## 展示実績

- 2026年11月：立命館大学 映像学部 学内展示（ジャンキャリ）

開発継続中のプロトタイプです。
