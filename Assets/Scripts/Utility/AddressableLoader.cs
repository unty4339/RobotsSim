using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// Addressablesを用いてアセットを非同期ロードする静的ユーティリティクラス
/// </summary>
public static class AddressableLoader
{
    /// <summary>
    /// 指定アドレスのアセットを非同期でロードして返す。
    /// アドレスが存在しないかロードに失敗した場合は例外をスローする
    /// </summary>
    public static async Task<T> LoadAsync<T>(string address) where T : Object
    {
        var handle = Addressables.LoadAssetAsync<T>(address);
        await handle.Task;

        if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
        {
            Addressables.Release(handle);
            throw new System.InvalidOperationException(
                $"Addressables ロード失敗: アドレス '{address}' が見つかりません。" +
                $"Addressables グループにアセットを登録しているか確認してください");
        }

        return handle.Result;
    }
}
