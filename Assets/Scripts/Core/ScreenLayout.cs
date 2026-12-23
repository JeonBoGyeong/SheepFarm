using System;
using UnityEngine;
using UnityEngine.UI;

/// 가로형(16:9) 화면 틀을 관리합니다.
/// PC에서는 창 안에 16:9 틀을 그리고, 휴대폰에서는 화면 전체를 씁니다.
///
/// 단위 약속: 게임 월드 1칸 = UI 100단위. 덕분에 월드 ↔ UI 좌표 변환이 간단합니다.
public class ScreenLayout : MonoBehaviour
{
    public const float UiPerWorld = 100f;
    const float Aspect = 16f / 9f;

    /// 모든 게임 UI가 들어가는 사각형
    public RectTransform Frame { get; private set; }
    public Camera Cam { get; private set; }
    /// 틀의 크기 (UI 단위)
    public Vector2 Size { get; private set; }

    public event Action Changed;

    Canvas canvas;
    Rect framePixels;
    float scale = 1f;
    int lastWidth, lastHeight;
    Rect lastSafe;

    public void Init()
    {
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
        Recalculate();
    }

    void Update()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafe) Recalculate();
    }

    void Recalculate()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        lastSafe = Screen.safeArea;

        framePixels = lastSafe;
        if (!Application.isMobilePlatform)
        {
            float w = Mathf.Min(lastSafe.width, lastSafe.height * Aspect);
            float h = w / Aspect;
            framePixels = new Rect(lastSafe.x + (lastSafe.width - w) / 2f, lastSafe.y + (lastSafe.height - h) / 2f, w, h);
        }

        scale = Mathf.Max(0.01f, Mathf.Min(framePixels.width / 1920f, framePixels.height / 1080f));
        canvas.scaleFactor = scale;
        Size = framePixels.size / scale;
        Ui.Place(Frame, Vector2.zero, Vector2.zero, framePixels.position / scale, Size);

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
