using System;
using UnityEngine;
using UnityEngine.UI;

public enum ViewMode { Portrait, Landscape }

/// 세로형(9:16) / 가로형(16:9) 화면 틀을 관리합니다.
/// PC에서는 창 안에 비율에 맞는 틀을 그리고, 휴대폰에서는 화면 전체를 씁니다.
///
/// 단위 약속: 게임 월드 1칸 = UI 100단위. 덕분에 월드 ↔ UI 좌표 변환이 간단합니다.
public class ScreenLayout : MonoBehaviour
{
    public const float UiPerWorld = 100f;

    public ViewMode Mode { get; private set; } = ViewMode.Portrait;
    /// 모든 게임 UI가 들어가는 사각형
    public RectTransform Frame { get; private set; }
    /// 비교 테스트 버튼이 들어가는, 틀 바깥 맨 위 줄
    public RectTransform DebugBar { get; private set; }
    public Camera Cam { get; private set; }
    /// 틀의 크기 (UI 단위)
    public Vector2 Size { get; private set; }
    public float DebugBarHeight { get; private set; }

    public event Action Changed;

    Canvas canvas;
    Rect framePixels;
    float scale = 1f;
    int lastWidth, lastHeight;
    Rect lastSafe;
    bool mobile;
    bool orientationForced;
    DeviceOrientation orientationWhenForced;

    public void Init()
    {
        mobile = Application.isMobilePlatform;
        if (mobile)
        {
            Screen.orientation = ScreenOrientation.AutoRotation;
            Mode = Screen.width > Screen.height ? ViewMode.Landscape : ViewMode.Portrait;
        }

        Cam = Camera.main;
        if (Cam == null)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Cam = camGo.AddComponent<Camera>();
        }
        if (Cam.GetComponent<AudioListener>() == null) Cam.gameObject.AddComponent<AudioListener>();
        Cam.orthographic = true;
        Cam.clearFlags = CameraClearFlags.SolidColor;
        Cam.backgroundColor = new Color(0.75f, 0.9f, 0.63f);

        // 틀 바깥(여백)을 칠하는 카메라
        var back = new GameObject("Letterbox Camera").AddComponent<Camera>();
        back.clearFlags = CameraClearFlags.SolidColor;
        back.backgroundColor = new Color(0.2f, 0.15f, 0.14f);
        back.cullingMask = 0;
        back.depth = Cam.depth - 10;

        var canvasGo = new GameObject("Canvas");
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<GraphicRaycaster>();

        Frame = Ui.Rect("Frame", canvas.transform);
        DebugBar = Ui.Rect("Debug Bar", canvas.transform);
        Recalculate();
    }

    void Update()
    {
        if (mobile)
        {
            // 버튼으로 방향을 고정한 뒤라도, 휴대폰을 실제로 돌리면 다시 자동 회전으로 복귀
            var now = Input.deviceOrientation;
            bool known = now == DeviceOrientation.Portrait || now == DeviceOrientation.LandscapeLeft || now == DeviceOrientation.LandscapeRight;
            if (orientationForced && known && now != orientationWhenForced)
            {
                orientationForced = false;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
        }
        if (Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafe)
        {
            if (mobile) Mode = Screen.width > Screen.height ? ViewMode.Landscape : ViewMode.Portrait;
            Recalculate();
        }
    }

    public void SetMode(ViewMode mode)
    {
        if (mode == Mode) return;
        if (mobile)
        {
            orientationForced = true;
            orientationWhenForced = Input.deviceOrientation;
            Screen.orientation = mode == ViewMode.Portrait ? ScreenOrientation.Portrait : ScreenOrientation.LandscapeLeft;
            return; // 실제로 화면이 돌아가면 Update에서 Mode가 바뀜
        }
        Mode = mode;
        Recalculate();
    }

    void Recalculate()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        lastSafe = Screen.safeArea;

        var area = lastSafe;
        float barPixels = Mathf.Max(30f, Mathf.Min(Screen.width, Screen.height) * 0.06f);
        area.height -= barPixels;

        framePixels = area;
        if (!mobile)
        {
            float aspect = Mode == ViewMode.Portrait ? 9f / 16f : 16f / 9f;
            float w = Mathf.Min(area.width, area.height * aspect);
            float h = w / aspect;
            framePixels = new Rect(area.x + (area.width - w) / 2f, area.y + (area.height - h) / 2f, w, h);
        }

        scale = Mode == ViewMode.Portrait
            ? Mathf.Min(framePixels.width / 1080f, framePixels.height / 1900f)
            : Mathf.Min(framePixels.width / 1800f, framePixels.height / 1080f);
        scale = Mathf.Max(scale, 0.01f);
        canvas.scaleFactor = scale;
        Size = framePixels.size / scale;
        Ui.Place(Frame, Vector2.zero, Vector2.zero, framePixels.position / scale, Size);

        DebugBarHeight = barPixels / scale;
        Ui.Place(DebugBar, Vector2.zero, Vector2.zero, new Vector2(area.x, area.yMax) / scale, new Vector2(area.width / scale, DebugBarHeight));

        Cam.rect = new Rect(framePixels.x / Screen.width, framePixels.y / Screen.height,
            framePixels.width / Screen.width, framePixels.height / Screen.height);
        Cam.orthographicSize = Size.y / 2f / UiPerWorld;

        Changed?.Invoke();
    }

    public Vector2 ScreenToWorld(Vector2 pixel)
        => (Vector2)Cam.transform.position + (pixel - framePixels.center) / scale / UiPerWorld;

    /// 월드 좌표 → 틀 가운데를 (0,0)으로 하는 UI 좌표
    public Vector2 WorldToUi(Vector2 world) => (world - (Vector2)Cam.transform.position) * UiPerWorld;
    public Vector2 UiToWorld(Vector2 ui) => ui / UiPerWorld + (Vector2)Cam.transform.position;

    public bool InFrame(Vector2 pixel) => framePixels.Contains(pixel);
}
