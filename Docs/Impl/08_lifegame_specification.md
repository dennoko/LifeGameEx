# ライフゲーム拡張シェーダー（LifeGameEx）要件定義書

本ドキュメントは、lilToonの拡張シェーダーとCustomRenderTexture（CRT）を組み合わせて、マスク制御された範囲にライフゲームを描画・シミュレーションする機能の要件定義です。

---

## 1. 概要
Unityの `CustomRenderTexture` (以下CRT) を用いてGPU上でリアルタイムにライフゲームのシミュレーションを実行し、そのシミュレーション結果をlilToon拡張シェーダーを通じて3Dモデルに描画します。
シミュレーションの表示範囲はマスクテクスチャによって制御され、ユーザーはメインカラーとしての描画をベースに、エミッション（発光）やカットアウト（消滅）といった視覚効果をオプションとして組み合わせて使用できます。

---

## 2. システム構成案（データフロー）

```mermaid
graph TD
    subgraph Unity / CRT
        InitTex[初期化テクスチャ / ノイズ] -->|初期化| CRT[CustomRenderTexture<br/>ライフゲームシミュレーション]
        CRT -->|世代更新 / 残像計算| CRT
    end

    subgraph lilToon Custom Shader
        CRT -->|サンプリング| Sh[HLSL / custom.hlsl]
        MaskTex[マスクテクスチャ] -->|サンプリング| Sh
        
        Sh -->|ベース: 乗算/加算合成| MainColor[メインカラー (案C)]
        Sh -->|オプション: 自発光| Emission[エミッション (案A)]
        Sh -->|オプション: アルファマスク| Cutout[カットアウト (案B)]
    end
```

---

## 3. 機能要件

### 3.1. 描画適用先（ベース & オプション）
ベースとなるメインカラー描画に加え、エミッションやカットアウトへの適用をマテリアルインスペクターからトグルで個別にON/OFFできるようにします。

| 適用先 | 区分 | 視覚効果と仕様 |
|:---|:---|:---|
| **メインカラー (Main Color)** | **ベース (必須)** | セルの生状態（および残像状態）のビジュアルをメインテクスチャの上に重ね描き（デカール）します。<br>・合成色（カラーピッカー）の設定<br>・合成モード（乗算、加算、不透明度ブレンドなど）の切り替え |
| **エミッション (Emission)** | **オプション** | セルがネオンのように自発光するビジュアル効果。<br>・トグルによる有効/無効切り替え<br>・発光色（HDRカラー対応）および発光強度の設定 |
| **カットアウト (Cutout / Alpha)** | **オプション** | セルの状態に基づいてモデルをデジタルに切り抜く（削る）効果。<br>・トグルによる有効/無効切り替え<br>・セルが存在する場所を消す（くり抜き）か、セルがある場所だけを残す（実体化）かの反転設定 |

### 3.2. マスク制御
*   **仕様**: 描画のみをマスクする（単純切り抜き）。
*   **挙動**: ライフゲームのシミュレーション自体はCRT全体で常に進行しますが、最終的な描画処理（ピクセルシェーダー）において、指定されたマスクテクスチャのグレースケール値（または頂点カラー）に基づいてライフゲームの表示強度を制御します。
*   **パラメータ**:
    *   `_LifeGameMask` (2D Texture): 描画範囲を制御するマスク画像
    *   `_LifeGameMaskSource`: マスクの参照元（マスクテクスチャ / 頂点カラー）の切り替え

### 3.3. シミュレーションビジュアルオプション
シミュレーションのビジュアルと動きを豊かにするための機能を搭載し、インスペクターから個別にON/OFF可能とします。

#### ① 残像効果 (Trail Effect)
*   **概要**: セルが死滅（OFF）した際、即座に消えるのではなく、時間の経過とともにフェードアウトする効果です。
*   **パラメータ**:
    *   `残像の有効化` (Toggle)
    *   `減衰速度 (Decay Speed)`: セルが死んでから完全に消えるまでの時間の長さを制御します。

#### ② 初期化パターンと動的干渉 (Initialization & Interaction)
*   **初期化方式**:
    *   **ランダムノイズ**: 起動時やリセット時に、確率に基づいてランダムなセルパターンを生成します。
    *   **初期化テクスチャ**: プリセットされた特定のセルパターン（例：グライダーやペンタデカスロンなど）が描かれたテクスチャをロードして初期化します。
*   **動的干渉 (Interaction)**:
    *   **ノイズ注入 (Noise Injection)**: シミュレーション進行中、毎フレーム一定の極小確率でランダムな場所にセルを誕生させ、シミュレーションが全滅して完全に静止するのを防ぐ「自己崩壊防止」機能。
    *   **リセット/クリアトリガー**: インスペクター上のボタン、またはシェーザ側のパラメータ制御によって、シミュレーションを強制リセット（全消去または再初期化）する機能。
*   **パラメータ**:
    *   `初期化ソース切り替え` (Dropdown: Random / Texture)
    *   `動的ノイズ注入率` (Float / Slider)
    *   `シミュレーション速度 (Update Frequency)`: 世代更新のFPS（秒間何回更新するか）の制御。

---

## 4. ユーザーインターフェース (Material Inspector)
`Editor/CustomInspector.cs` を拡張し、専用のフォールドアウトセクションを作成して直感的にコントロールできるようにします。

```text
[▼] lilToon LifeGame Extension
 ├─ [Toggle] Enable LifeGame
 ├─ [Group] Simulation Settings
 │   ├─ Simulation Texture (CustomRenderTexture)
 │   ├─ Update FPS [  30 ]
 │   ├─ [Button] Reset Simulation
 │   ├─ [Toggle] Enable Trail (残像)
 │   │   └─ Decay Speed [ 0.1 ]
 │   └─ Initialization Mode [ Random ▾ ]
 │       ├─ Noise Probability [ 0.05 ]
 │       └─ [Toggle] Constant Noise Injection (自己崩壊防止)
 ├─ [Group] Mask Settings
 │   ├─ Mask Source [ Mask Texture ▾ ] (Texture / Vertex Color)
 │   └─ Mask Texture [ Texture Box ]
 └─ [Group] Rendering Settings (描画適用先)
     ├─ [Base] Main Color Blend
     │   ├─ Blend Mode [ Normal / Multiply / Add ▾ ]
     │   └─ Cell Color [ Color Picker ]
     ├─ [Toggle] Enable Emission Option
     │   └─ Emission Color (HDR) [ Color Picker ]
     └─ [Toggle] Enable Cutout Option
         └─ Invert Cutout (セルがある場所を消す/残す) [Toggle]
```

---

## 5. 開発ロードマップ（今後のステップ）

1.  **CRT用ライフゲーム更新シェーダーの開発**:
    *   セルの近傍8マスの生存チェック
    *   B3/S23 ルールに基づく状態更新
    *   残像（Trail）フェードアウト処理の統合
2.  **拡張シェーダープロパティの定義 (`lilCustomShaderProperties.lilblock`, `custom.hlsl`)**:
    *   CRTテクスチャ、マスク、カラー、各種トグルパラメータの追加
3.  **拡張ピクセルシェーダーの実装 (`custom.hlsl`)**:
    *   `BEFORE_MAIN` でのメインカラー合成
    *   `OVERRIDE_EMISSION_1ST` でのエミッション合成
    *   `ALPHAMASK` または `DISSOLVE` 部分でのカットアウト処理
4.  **インスペクターUIの作成 (`CustomInspector.cs`)**:
    *   トグルによる表示項目の動的な切り替えと整理
5.  **動作テストと調整**:
    *   各種オプション（残像の減衰、エミッション強度、カットアウト挙動）の確認
