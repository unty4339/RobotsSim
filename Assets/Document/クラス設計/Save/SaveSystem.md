# SaveSystem クラス設計

## 概要

ローカルJSONファイルへのセーブ・ロード・バージョンマイグレーションを担うシステム。
オートセーブ（バトル終了後、上限3個）と手動セーブ（ワールドマップのみ、個数制限なし）の2種類をサポートする。

---

## 列挙型

### `SaveType`

| 値 | 説明 |
|----|------|
| Auto | オートセーブ。バトル終了→ワールドマップ復帰時のみ作成される |
| Manual | 手動セーブ。ワールドマップ画面のみで作成可能 |

---

## セーブデータ構造（シリアライズ対象クラス群）

### `SaveMetadata`（値オブジェクト）

### 役割
セーブファイルのメタ情報を保持する。ロード前にファイル一覧表示に使用する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| SaveVersion | `int` | セーブデータのスキーマバージョン番号 |
| SaveType | `SaveType` | セーブの種類 |
| SavedAt | `DateTime` | セーブ日時（ISO8601形式） |
| TotalPlayTimeSeconds | `float` | セーブ時点の累計プレイ時間（秒） |
| CurrentPhase | `int` | セーブ時点のゲーム内フェイズ数 |

---

### `SaveData`

### 役割
1つのセーブスロットの全データを保持するルートクラス。このクラスがJSONにシリアライズされる。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| Metadata | `SaveMetadata` | セーブファイルのメタ情報 |
| PlayerData | `PlayerDataSave` | プレイヤーリソース情報 |
| InventoryData | `InventoryDataSave` | インベントリ情報 |
| GarageData | `GarageDataSave` | ガレージ編成情報 |
| WorldMapData | `WorldMapDataSave` | ワールドマップ状態情報 |

---

### `PlayerDataSave`（値オブジェクト）
PlayerDataのセーブ用スナップショット。

| フィールド | 型 | 説明 |
|-----------|----|----|
| Credits | `int` | 現在の所持クレジット |
| ClearedMissionIDs | `List<string>` | クリア済みミッションIDリスト |

---

### `InventoryDataSave`（値オブジェクト）
Inventoryのセーブ用スナップショット。

| フィールド | 型 | 説明 |
|-----------|----|----|
| OwnedMechs | `List<OwnedItem>` | 所持機体一覧 |
| OwnedEquipments | `List<OwnedItem>` | 所持装備一覧 |

---

### `GarageDataSave`（値オブジェクト）
ガレージ編成のセーブ用スナップショット。

| フィールド | 型 | 説明 |
|-----------|----|----|
| MechSetups | `List<MechSetup>` | 全機体の編成データ一覧 |

---

### `WorldMapDataSave`（値オブジェクト）
ワールドマップ状態のセーブ用スナップショット。

| フィールド | 型 | 説明 |
|-----------|----|----|
| CurrentPhase | `int` | 現在のゲーム内フェイズ数 |
| ActiveMissions | `List<ActiveMissionState>` | 現在出現中のミッション状態一覧 |
| DeploymentOrder | `List<string>` | 出撃編成の機体InstanceIDリスト（行動順） |

---

## `SaveFileInfo`（値オブジェクト）

### 役割
セーブファイル1件の情報を表す軽量オブジェクト。ファイル一覧表示に使用する。

### フィールド

| 名前 | 型 | 説明 |
|------|----|------|
| FilePath | `string` | セーブファイルの絶対パス |
| Metadata | `SaveMetadata` | ファイルのメタ情報 |

---

## `SaveManager`

### 役割
セーブ・ロード・ファイル管理・バージョンマイグレーションを一元管理する静的クラス。

### フィールド（定数）

| 名前 | 型 | 説明 |
|------|----|------|
| AutoSaveMaxCount | `int` | オートセーブの最大保存数（3） |
| SaveRootPath | `string` | セーブデータのルートディレクトリ（`Application.persistentDataPath + "/SaveData/"`） |
| AutoSavePath | `string` | オートセーブ格納ディレクトリ（`SaveRootPath + "auto/"`） |
| ManualSavePath | `string` | 手動セーブ格納ディレクトリ（`SaveRootPath + "manual/"`） |

### メソッド

#### `AutoSave(SaveData data) → void`
オートセーブを実行する。
1. AutoSavePath内のセーブファイルを更新日時順に取得する
2. ファイル数がAutoSaveMaxCount以上の場合、最も古いファイルを削除する
3. `autosave_yyyyMMdd_HHmmss.json` の命名規則でJSONファイルを書き込む

**制約:** バトル終了→ワールドマップ復帰時のみ呼び出す。それ以外のタイミングでの呼び出しは禁止。

#### `ManualSave(SaveData data) → void`
手動セーブを実行する。
`manualsave_yyyyMMdd_HHmmss.json` の命名規則でJSONファイルを書き込む。

**制約:** ワールドマップ画面のみで呼び出す。バトル中からの呼び出しは禁止。

#### `Load(string filePath) → SaveData`
指定パスのJSONファイルを読み込み、SaveDataを返す。
ロード後に `Migrate(data)` を呼び出してバージョン変換を適用する。

#### `GetAllSaveFiles() → List<SaveFileInfo>`
AutoSavePath・ManualSavePath内の全セーブファイルをスキャンし、SaveFileInfoリストを返す。
更新日時の降順でソートする。

#### `Delete(string filePath) → void`
指定パスのセーブファイルを削除する。

#### `Migrate(SaveData data) → SaveData`
SaveData.Metadata.SaveVersionを確認し、現在のスキーマバージョンに満たない場合はバージョンごとの変換処理を順次適用して返す。
既に最新バージョンの場合はそのまま返す。

#### `BuildSaveData(PlayerData playerData, MissionManager missionManager, SaveType saveType) → SaveData`
現在のゲーム状態からSaveDataを構築して返す。セーブ実行前に呼び出す。
