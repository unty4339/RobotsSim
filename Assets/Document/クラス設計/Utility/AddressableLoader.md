# AddressableLoader クラス設計

## 本ディレクトリについて

`クラス設計/Utility` は、[`Assets/Scripts/Utility`](../../../Scripts/Utility) に置く汎用・横断的な静的ヘルパ等のクラス設計をまとめる場所とする。サブシステム単位の設計（`Battle` / `System` など）とは分離し、複数ドメインから参照される薄いユーティリティのドキュメントをここに追加する。

---

## 概要

`AddressableLoader` は Addressables 経由で `UnityEngine.Object` 派生のアセットをロードする静的ユーティリティ。`Addressables.LoadAssetAsync<T>` を呼び出し、完了を待って結果を返す薄いラッパーである。同期 API（`Load`）と非同期 API（`LoadAsync`）の両方を提供する。

実装ファイル: [`Assets/Scripts/Utility/AddressableLoader.cs`](../../../Scripts/Utility/AddressableLoader.cs)

---

## `AddressableLoader`

### 役割

- アドレス文字列を指定してアセットを取得する
- ロード失敗時にハンドルを `Release` したうえで `InvalidOperationException` を送出し、アドレス未登録やロード失敗を隠蔽しない（[`CLAUDE.md`](../../../../CLAUDE.md) のエラーハンドリング方針に整合）
- 成功時は `AsyncOperationHandle<T>.Result` をそのまま返す

### メソッド

| 名前 | シグネチャ | 説明 |
|------|------------|------|
| `Load` | `Load<T>(string address) where T : Object` | 同期ロード。内部で `WaitForCompletion` により完了までブロックする |
| `LoadAsync` | `LoadAsync<T>(string address) where T : Object` | 非同期ロード。`handle.Task` を `await` して完了を待つ |

### 内部（参考）

| 名前 | 説明 |
|------|------|
| `ValidateAndGetResult` _(private)_ | 成否と `Result` の null を検査し、失敗時は `Release` と例外、成功時は `Result` を返す。`Load` / `LoadAsync` から共通利用 |

---

## 備考

- 同期 `Load` はメインスレッドをブロックするため、重い大量ロードには向かない。シーン初期化など少数アセットの取得に適する
- 成功パスでは `Addressables.Release` を呼ばない。参照カウントは呼び出し側がアセットを参照し続ける限り保持される想定とする
- 利用例: [`BattleController`](../../../Scripts/View/BattleController.cs) の `Start` で `Load<Material>("DefaultMaterial.mat")` および `Load<TMP_FontAsset>("DefaultFont.asset")` を用いる
