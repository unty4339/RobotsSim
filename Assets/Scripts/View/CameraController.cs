using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// キーボードとマウスホイールによるカメラ視点操作の設定値。
/// 将来のキーコンフィグ機能でシリアライズ・書き換えを想定した設計
/// </summary>
[System.Serializable]
public class CameraKeyConfig
{
    /// <summary>前進キー</summary>
    public Key MoveForward = Key.W;
    /// <summary>後退キー</summary>
    public Key MoveBack = Key.S;
    /// <summary>左移動キー</summary>
    public Key MoveLeft = Key.A;
    /// <summary>右移動キー</summary>
    public Key MoveRight = Key.D;
    /// <summary>左回転キー</summary>
    public Key RotateLeft = Key.Q;
    /// <summary>右回転キー</summary>
    public Key RotateRight = Key.E;
}

/// <summary>
/// WASD/QE/マウスホイールでカメラ視点を操作するMonoBehaviourコンポーネント。
/// CameraKeyConfigを差し替えることで将来のキーコンフィグ機能に対応できる設計
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("キー設定")]
    [SerializeField] private CameraKeyConfig _keyConfig = new CameraKeyConfig();

    [Header("移動・回転速度")]
    [SerializeField] private float _moveSpeed = 16f;
    [SerializeField] private float _rotateSpeed = 120f;

    [Header("ズーム設定")]
    [SerializeField] private float _zoomSpeed = 0.12f;
    [SerializeField] private float _minZoomY = 4f;
    [SerializeField] private float _maxZoomY = 28f;

    [Header("ドラッグ回転設定")]
    [SerializeField] private float _dragRotateSpeed = 0.15f;

    private void Update()
    {
        HandleMove();
        HandleRotate();
        HandleZoom();
        HandleDragRotate();
    }

    /// <summary>
    /// キーコンフィグを外部から差し替える。キーコンフィグ画面からの適用時に使用する
    /// </summary>
    public void SetKeyConfig(CameraKeyConfig config)
    {
        _keyConfig = config;
    }

    /// <summary>
    /// 現在のキーコンフィグのコピーを返す。設定画面の初期値表示などで使用する
    /// </summary>
    public CameraKeyConfig GetKeyConfig()
    {
        return new CameraKeyConfig
        {
            MoveForward = _keyConfig.MoveForward,
            MoveBack = _keyConfig.MoveBack,
            MoveLeft = _keyConfig.MoveLeft,
            MoveRight = _keyConfig.MoveRight,
            RotateLeft = _keyConfig.RotateLeft,
            RotateRight = _keyConfig.RotateRight
        };
    }

    /// <summary>
    /// WASDキーによるカメラのXZ平面パン操作
    /// </summary>
    private void HandleMove()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        var input = Vector3.zero;
        if (keyboard[_keyConfig.MoveForward].isPressed) input += transform.forward;
        if (keyboard[_keyConfig.MoveBack].isPressed) input -= transform.forward;
        if (keyboard[_keyConfig.MoveLeft].isPressed) input -= transform.right;
        if (keyboard[_keyConfig.MoveRight].isPressed) input += transform.right;

        // Y軸成分を除去してXZ平面のみ移動
        input.y = 0f;
        if (input.sqrMagnitude > 0f)
            transform.position += input.normalized * (_moveSpeed * Time.deltaTime);
    }

    /// <summary>
    /// QEキーによるカメラの水平回転操作。地面上の注視点を中心に旋回する
    /// </summary>
    private void HandleRotate()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        float dir = 0f;
        if (keyboard[_keyConfig.RotateLeft].isPressed) dir = -1f;
        if (keyboard[_keyConfig.RotateRight].isPressed) dir = 1f;
        if (Mathf.Approximately(dir, 0f)) return;

        transform.RotateAround(GetGroundFocusPoint(), Vector3.up, dir * _rotateSpeed * Time.deltaTime);
    }

    /// <summary>
    /// マウスホイールによるズーム操作。カメラの前方方向に沿って移動する
    /// </summary>
    private void HandleZoom()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Approximately(scroll, 0f)) return;

        var newPos = transform.position + transform.forward * (scroll * _zoomSpeed);
        newPos.y = Mathf.Clamp(newPos.y, _minZoomY, _maxZoomY);
        transform.position = newPos;
    }

    /// <summary>
    /// マウス中ボタンドラッグによるカメラ回転操作。左右でワールドZ軸ロール、上下でローカルX軸ピッチを行う
    /// </summary>
    private void HandleDragRotate()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;
        if (!mouse.middleButton.isPressed) return;

        var delta = mouse.delta.ReadValue();
        if (delta.sqrMagnitude < 0.0001f) return;

        transform.RotateAround(GetGroundFocusPoint(), Vector3.up, delta.x * _dragRotateSpeed);
        transform.Rotate(-delta.y * _dragRotateSpeed, 0f, 0f, Space.Self);
    }

    /// <summary>
    /// カメラの視線とY=0平面の交点を返す。QE回転の軸となる注視点として使用する
    /// </summary>
    private Vector3 GetGroundFocusPoint()
    {
        if (Mathf.Approximately(transform.forward.y, 0f))
            return transform.position + transform.forward * 10f;

        float t = -transform.position.y / transform.forward.y;
        if (t < 0f) t = 10f;
        return transform.position + transform.forward * t;
    }
}
