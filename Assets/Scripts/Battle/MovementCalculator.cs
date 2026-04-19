using UnityEngine;

/// <summary>
/// 移動範囲算出ロジック仕様書に基づく移動計算の静的ユーティリティクラス。
/// グリッドレスマップ上での到達可能領域・経路・アニメーション座標を計算する
/// </summary>
public static class MovementCalculator
{
    // --- ゲームバランス調整定数 ---
    private const float K_turnBase    = 0.5f;
    private const float K_turnPenalty = 0.3f;
    private const float K_accel       = 0.5f;
    private const float K_minSpeed    = 0.2f;

    /// <summary>曲率ゼロとみなすしきい値（浮動小数点安定性のため）</summary>
    private const float KappaEpsilon = 1e-5f;

    // --- 公開メソッド ---

    /// <summary>
    /// メックデータから移動制限値（最小旋回半径・最大速度・最小速度）を計算する
    /// </summary>
    /// <returns>(R: 最小旋回半径, Smax: 最大移動距離, Smin: 最小移動距離)</returns>
    public static (float R, float Smax, float Smin) ComputeLimits(MechData mech)
    {
        float R    = K_turnBase * (11f - mech.BaseTurnRate) * (1f + mech.CurrentMomentum * K_turnPenalty);
        float Smax = mech.BaseSpeed * (1f + mech.CurrentMomentum * K_accel);
        float Smin = Smax * Mathf.Min(1f, mech.CurrentMomentum * K_minSpeed);
        return (R, Smax, Smin);
    }

    /// <summary>
    /// ターゲット点（ユニット局所2D座標系：X=右, Y=前方）が移動範囲内かを判定する。
    /// 到達可能な場合はkappa（曲率）とs（アーク長）をoutで返す
    /// </summary>
    public static bool IsReachable(
        Vector2 targetLocal,
        float R, float Smax, float Smin,
        out float kappa, out float s)
    {
        float X     = targetLocal.x;
        float Y     = targetLocal.y;
        float denom = X * X + Y * Y;

        if (denom < KappaEpsilon)
        {
            kappa = 0f; s = 0f;
            return false;
        }

        kappa = 2f * X / denom;

        // 旋回制限チェック
        if (R > KappaEpsilon && Mathf.Abs(kappa) > 1f / R)
        {
            s = 0f;
            return false;
        }

        // アーク長の計算
        if (Mathf.Abs(kappa) < KappaEpsilon)
        {
            s = Y;
        }
        else
        {
            float theta = Mathf.Atan2(kappa * Y, 1f - kappa * X);
            // Atan2の主値は(-π,π]。後方への到達は無効なので前方向に正規化する
            if (theta < 0f)
                theta += 2f * Mathf.PI;
            s = theta / kappa;
        }

        // 距離制限チェック
        return s >= Smin - KappaEpsilon && s <= Smax + KappaEpsilon;
    }

    /// <summary>
    /// κとアーク長sに沿った局所2D座標点列を返す。LineRendererへの入力として使用する
    /// </summary>
    public static Vector2[] GetArcPoints(float kappa, float s, int segments)
    {
        var pts = new Vector2[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            (pts[i], _) = EvaluatePoint(kappa, s * u);
        }
        return pts;
    }

    /// <summary>
    /// 移動範囲ポリゴンのローカル2D頂点座標とメッシュインデックスを計算する。
    /// 呼び出し元でVector2→Vector3(x,0,z)変換してUnityワールド座標系に変換すること
    /// </summary>
    /// <param name="N">κ方向のサンプル数（列数はN+1）</param>
    /// <param name="M">s方向のサンプル数（行数はM+1）</param>
    public static (Vector2[] vertices2D, int[] triangles) BuildRangeMeshData(
        float R, float Smax, float Smin, int N = 32, int M = 8)
    {
        float kappaMax = (R > KappaEpsilon) ? 1f / R : 1f / KappaEpsilon;
        float kappaMin = -kappaMax;

        int vertCount = (N + 1) * (M + 1);
        var verts = new Vector2[vertCount];

        for (int i = 0; i <= M; i++)
        {
            float tS = (M > 0) ? (float)i / M : 0f;
            float s  = Smin + tS * (Smax - Smin);

            for (int j = 0; j <= N; j++)
            {
                float tK    = (N > 0) ? (float)j / N : 0f;
                float kappa = kappaMin + tK * (kappaMax - kappaMin);
                (Vector2 pos, _) = EvaluatePoint(kappa, s);
                verts[i * (N + 1) + j] = pos;
            }
        }

        int triCount = N * M * 6;
        var tris = new int[triCount];
        int idx = 0;

        for (int i = 0; i < M; i++)
        {
            for (int j = 0; j < N; j++)
            {
                int v00 = i       * (N + 1) + j;
                int v10 = (i + 1) * (N + 1) + j;
                int v11 = (i + 1) * (N + 1) + j + 1;
                int v01 = i       * (N + 1) + j + 1;

                tris[idx++] = v00; tris[idx++] = v10; tris[idx++] = v11;
                tris[idx++] = v00; tris[idx++] = v11; tris[idx++] = v01;
            }
        }

        return (verts, tris);
    }

    /// <summary>
    /// アニメーション用: パラメータu∈[0,1]でのワールド座標とY軸回転角度（度）を返す
    /// </summary>
    public static (Vector3 worldPos, float worldAngleDeg) EvaluateWorldPosition(
        MechData mech, float kappa, float s, float u)
    {
        (Vector2 localPos, float alphaRad) = EvaluatePoint(kappa, s * u);

        var startRot  = Quaternion.Euler(0f, mech.FacingAngle, 0f);
        var localVec3 = new Vector3(localPos.x, 0f, localPos.y);
        var worldPos  = mech.Position + startRot * localVec3;
        float angleDeg = mech.FacingAngle + alphaRad * Mathf.Rad2Deg;

        return (worldPos, angleDeg);
    }

    // --- 内部ヘルパー ---

    /// <summary>
    /// 仕様書6節の式を用いてkappa・sからローカル2D座標とヘディング変化量（ラジアン）を計算する。
    /// kappa=0（直進）の場合は別式を使用する
    /// </summary>
    private static (Vector2 pos, float alphaRad) EvaluatePoint(float kappa, float s)
    {
        if (Mathf.Abs(kappa) < KappaEpsilon)
            return (new Vector2(0f, s), 0f);

        float invK = 1f / kappa;
        float ks   = kappa * s;
        float x    = invK * (1f - Mathf.Cos(ks));
        float y    = invK * Mathf.Sin(ks);
        return (new Vector2(x, y), ks);
    }
}
