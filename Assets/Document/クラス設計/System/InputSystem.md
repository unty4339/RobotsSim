# InputSystem クラス設計

## 概要

カメラ操作とキーコンフィグを担うクラス群。
`CameraKeyConfig` がキーバインドデータ、`CameraController` が実操作処理、
`KeyConfigManager` がコンフィグの永続化・適用管理を担う。

---

## 列挙型

（本クラス群では `UnityEngine.InputSystem.Key` 列挙型を直接使用する。独自の列挙型は定義しない）

---

## `CameraKeyConfig`

### 役割

カメラ操作に使用するキーバインドをまとめたデータクラス。
`[Serializable]` 属性を持ち、Inspector 表示・JSON 保存の両方に対応する。

### フィールド

| 名前 | 型 | デフォルト値 | 説明 |
|------|----|------------|------|
| MoveForward | `Key` | `Key.W` | 前進パン |
| MoveBack | `Key` | `Key.S` | 後退パン |
| MoveLeft | `Key` | `Key.A` | 左パン |
| MoveRight | `Key` | `Key.D` | 右パン |
| RotateLeft | `Key` | `Key.Q` | 左旋回 |
| RotateRight | `Key` | `Key.E` | 右旋回 |

### 備考

- 将来のバトルアクションキーコンフィグは別クラス（例: `BattleKeyConfig`）として定義し、本クラスと合わせて `KeyConfigManager` に渡す構造にする
- フィールドを追加する際はバリデーションロジック（`KeyConfigManager.Validate`）も合わせて更新する

---

## `CameraController`

### 役割

カメラ GameObject にアタッチする MonoBehaviour。
`CameraKeyConfig` の内容に従ってフレームごとにカメラ移動・回転・ズームを処理する。

### フィールド（Inspector 公開）

| 名前 | 型 | デフォルト値 | 説明 |
|------|----|------------|------|
| _keyConfig | `CameraKeyConfig` | デフォルト値 | 使用するキーバインド設定 |
| _moveSpeed | `float` | 8.0 | パン速度（Units/秒） |
| _rotateSpeed | `float` | 60.0 | 旋回速度（度/秒） |
| _zoomSpeed | `float` | 0.012 | ズーム感度（スクロール1単位あたりの移動量） |
| _minZoomY | `float` | 4.0 | ズームアウト上限（カメラ Y 座標の最小値） |
| _maxZoomY | `float` | 28.0 | ズームイン下限（カメラ Y 座標の最大値） |

### メソッド

#### `SetKeyConfig(CameraKeyConfig config) → void`
外部からキーバインド設定を差し替える。
設定画面で「適用」ボタンが押された際に `KeyConfigManager` から呼び出される。

#### `GetKeyConfig() → CameraKeyConfig`
現在のキーバインド設定のコピーを返す。
設定画面を開く際の初期値取得に使用する。

#### `HandleMove() → void` _(private)_
WASD キー入力を受け取り、カメラを XZ 平面内で移動する。
Y 成分は除去してフィールドの高さを維持する。

#### `HandleRotate() → void` _(private)_
QE キー入力を受け取り、地面注視点（`GetGroundFocusPoint` で算出）を軸に水平旋回する。

#### `HandleZoom() → void` _(private)_
マウスホイール入力を受け取り、カメラ前方方向に沿って移動する。
移動後に Y 座標を `[_minZoomY, _maxZoomY]` にクランプする。

#### `HandleDragRotate() → void` _(private)_
マウス中ボタン押下中のドラッグ入力を受け取り、カメラ向きを変更する。
- 左右ドラッグ: 地面注視点（`GetGroundFocusPoint`）を軸に Y 軸（水平）旋回する
- 上下ドラッグ: カメラのローカル X 軸を中心にピッチ（仰俯角）を変更する
感度は Inspector の `DragRotateSpeed` で調整可能。

#### `GetGroundFocusPoint() → Vector3` _(private)_
カメラの視線ベクトルと Y=0 平面の交点を返す。
QE 旋回・中ボタンドラッグ旋回の回転中心として使用する。
カメラが水平（`forward.y ≈ 0`）の場合は視線方向に 10 Units 進んだ点を返す。

---

## `KeyConfigSaveData`

### 役割

キーコンフィグ設定の JSON 保存用データクラス。
`CameraKeyConfig` を文字列（キー名）に変換して保持し、読み込み時に `Key` 列挙型へ変換し直す。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| CameraKeyNames | `Dictionary<string, string>` | フィールド名 → `Key` 列挙型の名前文字列のマップ |

### 変換メソッド

#### `static FromConfig(CameraKeyConfig config) → KeyConfigSaveData`
`CameraKeyConfig` からシリアライズ用データを生成する。
`Key` 列挙型を `Enum.GetName()` で文字列化して格納する。

#### `ToCameraKeyConfig() → CameraKeyConfig`
保存データから `CameraKeyConfig` を復元する。
`Enum.TryParse<Key>()` でパースし、失敗したフィールドはデフォルト値を使用する。

---

## `KeyConfigManager`

### 役割

キーコンフィグの永続化（JSON ファイル保存・読み込み）、バリデーション、
`CameraController` への適用を担う静的クラス。

### 定数

| 名前 | 値 | 説明 |
|------|----|------|
| SaveDirectory | `"Settings"` | `Application.persistentDataPath` 配下のサブディレクトリ名 |
| FileName | `"keyconfig.json"` | 保存ファイル名 |

保存先フルパス: `{Application.persistentDataPath}/Settings/keyconfig.json`

### メソッド

#### `static Save(CameraKeyConfig config) → void`
設定を `KeyConfigSaveData` に変換し、インデント整形した JSON 文字列としてファイルに書き出す。
保存先ディレクトリが存在しない場合は `Directory.CreateDirectory` で自動作成する。

#### `static Load() → CameraKeyConfig`
所定のパスに JSON ファイルが存在する場合は読み込んで `CameraKeyConfig` に復元して返す。
ファイルが存在しない場合、またはパースに失敗した場合はデフォルト値の `CameraKeyConfig` を返す。

#### `static Validate(CameraKeyConfig config) → List<string>`
コンフィグの整合性を検証し、エラーメッセージの一覧を返す。
エラーがない場合は空リストを返す。

検証内容:
- 同一キーが複数のフィールドに割り当てられていないか（重複チェック）
- `Key.None` が割り当てられていないか

#### `static Apply(CameraKeyConfig config, CameraController controller) → void`
バリデーションを実行し、エラーがない場合は `controller.SetKeyConfig(config)` を呼び出した後 `Save(config)` を実行する。
エラーがある場合は例外をスローする。

---

## クラス間の関係

```
KeyConfigManager
  ├── Save / Load  →  PlayerPrefs（JSON）
  ├── Validate     →  検証結果を呼び出し元に返す
  └── Apply        →  CameraController.SetKeyConfig()
                          ↓
                     CameraController
                       ├── _keyConfig: CameraKeyConfig
                       ├── HandleMove()   ← Update() 内で呼ぶ
                       ├── HandleRotate() ← Update() 内で呼ぶ
                       └── HandleZoom()  ← Update() 内で呼ぶ

KeyConfigSaveData
  ├── FromConfig(CameraKeyConfig)  →  シリアライズ用データ生成
  └── ToCameraKeyConfig()          →  CameraKeyConfig 復元
```

---

## 将来の拡張ポイント

- バトルアクションのキー設定を追加する場合は `BattleKeyConfig` を新設し、
  `KeyConfigSaveData.BattleKeyNames` フィールドを追加するだけで対応できる
- `KeyConfigManager.Apply` のシグネチャを `Apply(CameraKeyConfig, CameraController)` から
  `Apply(AllKeyConfigs, IKeyConfigTarget[])` のような汎用形に拡張することで
  複数コントローラーへの一括適用にも対応できる
