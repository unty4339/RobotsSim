using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 移動範囲メッシュと経路プレビューラインを管理するMonoBehaviour。
/// BattleControllerから生成・操作される
/// </summary>
public class MovementRangeView : MonoBehaviour
{
    private const int   PreviewSegments  = 20;
    private const float MeshHeightOffset = 0.02f;
    private const float LineHeightOffset = 0.03f;

    // --- 範囲メッシュ ---
    private GameObject   _meshGO;
    private MeshFilter   _meshFilter;
    private MeshRenderer _meshRenderer;
    private Mesh         _rangeMesh;

    // --- プレビューライン ---
    private GameObject   _lineGO;
    private LineRenderer _lineRenderer;

    // --- 現在ユニットの変換情報（ShowRange時にキャッシュ） ---
    private Vector3    _unitWorldPos;
    private Quaternion _unitRotation;

    // --- マテリアル ---
    private Material _meshMaterial;
    private Material _lineValidMaterial;
    private Material _lineInvalidMaterial;

    /// <summary>
    /// 子GameObjectとマテリアルを生成して初期化する
    /// </summary>
    private void Awake()
    {
        // 範囲メッシュ用GameObject
        _meshGO = new GameObject("MovementRangeMesh");
        _meshGO.transform.SetParent(transform, false);
        _meshFilter   = _meshGO.AddComponent<MeshFilter>();
        _meshRenderer = _meshGO.AddComponent<MeshRenderer>();
        _rangeMesh    = new Mesh { name = "MovementRangeMesh" };
        _meshFilter.mesh = _rangeMesh;

        _meshMaterial = CreateTransparentMaterial(new Color(0.1f, 0.9f, 0.3f, 0.28f));
        _meshRenderer.material           = _meshMaterial;
        _meshRenderer.shadowCastingMode  = ShadowCastingMode.Off;
        _meshRenderer.receiveShadows     = false;

        // プレビューライン用GameObject
        _lineGO = new GameObject("MovementPreviewLine");
        _lineGO.transform.SetParent(transform, false);
        _lineRenderer = _lineGO.AddComponent<LineRenderer>();
        _lineRenderer.positionCount = 0;
        _lineRenderer.startWidth    = 0.06f;
        _lineRenderer.endWidth      = 0.06f;
        _lineRenderer.useWorldSpace = true;
        _lineRenderer.numCapVertices = 4;

        _lineValidMaterial   = CreateTransparentMaterial(new Color(0.2f, 0.6f, 1f,  0.9f));
        _lineInvalidMaterial = CreateTransparentMaterial(new Color(1f,   0.2f, 0.2f, 0.9f));
        _lineRenderer.material = _lineValidMaterial;

        _meshGO.SetActive(false);
        _lineGO.SetActive(false);
    }

    /// <summary>
    /// 指定ユニット位置・向きで移動範囲メッシュを表示する
    /// </summary>
    public void ShowRange(Vector3 unitWorldPos, float facingAngle, float R, float Smax, float Smin)
    {
        _unitWorldPos = unitWorldPos;
        _unitRotation = Quaternion.Euler(0f, facingAngle, 0f);

        var (verts2D, tris) = MovementCalculator.BuildRangeMeshData(R, Smax, Smin);

        var verts3D = new Vector3[verts2D.Length];
        for (int i = 0; i < verts2D.Length; i++)
        {
            var localVec = new Vector3(verts2D[i].x, 0f, verts2D[i].y);
            var worldPt  = unitWorldPos + _unitRotation * localVec;
            verts3D[i]   = new Vector3(worldPt.x, MeshHeightOffset, worldPt.z);
        }

        _rangeMesh.Clear();
        _rangeMesh.vertices  = verts3D;
        _rangeMesh.triangles = tris;
        _rangeMesh.RecalculateNormals();
        _rangeMesh.RecalculateBounds();

        _meshGO.SetActive(true);
    }

    /// <summary>
    /// 移動範囲メッシュとプレビューラインを非表示にする
    /// </summary>
    public void HideRange()
    {
        _meshGO.SetActive(false);
        HidePreview();
    }

    /// <summary>
    /// ホバー位置へのプレビュー弧を更新する。
    /// targetLocalは仕様書座標系（X=右, Y=前方）でのターゲット点
    /// </summary>
    public void UpdatePreview(Vector2 targetLocal, float R, float Smax, float Smin)
    {
        bool reachable = MovementCalculator.IsReachable(
            targetLocal, R, Smax, Smin, out float kappa, out float s);

        Vector2[] arcPts;
        if (reachable)
        {
            arcPts = MovementCalculator.GetArcPoints(kappa, s, PreviewSegments);
            _lineRenderer.material = _lineValidMaterial;
        }
        else
        {
            // 不到達時: 最大曲率でクランプした赤いプレビューを表示
            float maxKappa = (R > 1e-5f) ? 1f / R : 1e5f;
            float denom    = Mathf.Max(targetLocal.sqrMagnitude, 1e-5f);
            float clampedK = Mathf.Clamp(2f * targetLocal.x / denom, -maxKappa, maxKappa);
            arcPts = MovementCalculator.GetArcPoints(clampedK, Smax, PreviewSegments);
            _lineRenderer.material = _lineInvalidMaterial;
        }

        _lineRenderer.positionCount = arcPts.Length;
        for (int i = 0; i < arcPts.Length; i++)
        {
            var localVec = new Vector3(arcPts[i].x, 0f, arcPts[i].y);
            var worldPt  = _unitWorldPos + _unitRotation * localVec;
            _lineRenderer.SetPosition(i, new Vector3(worldPt.x, LineHeightOffset, worldPt.z));
        }

        _lineGO.SetActive(true);
    }

    /// <summary>
    /// プレビューラインを非表示にする
    /// </summary>
    public void HidePreview()
    {
        _lineRenderer.positionCount = 0;
        _lineGO.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_rangeMesh          != null) Destroy(_rangeMesh);
        if (_meshMaterial       != null) Destroy(_meshMaterial);
        if (_lineValidMaterial  != null) Destroy(_lineValidMaterial);
        if (_lineInvalidMaterial != null) Destroy(_lineInvalidMaterial);
    }

    // --- 内部ヘルパー ---

    /// <summary>
    /// StandardシェーダーのFadeモードを使って半透明マテリアルを動的生成する
    /// </summary>
    private static Material CreateTransparentMaterial(Color color)
    {
        var mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Mode",    2f);
        mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite",   0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
        return mat;
    }
}
