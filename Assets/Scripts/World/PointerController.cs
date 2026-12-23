using UnityEngine;

/// 마우스/손가락 입력. 밭에서 시작한 드래그 = 수확, 빈 땅에서 시작한 드래그 = 카메라 이동
public class PointerController : MonoBehaviour
{
    enum Drag { None, Harvest, Pan }

    Drag drag;
    Vector2 lastPixel;

    void Update()
    {
        var screen = Game.I.Screen;
        var farm = Game.I.Farm;
        Vector2 pixel = Input.mousePosition; // 휴대폰 터치도 Unity가 마우스처럼 전달해 줌

        if (Input.GetMouseButtonDown(0))
        {
            lastPixel = pixel;
            drag = Drag.None;
            if (Game.I.Hud.Blocks(pixel)) return;
            var world = screen.ScreenToWorld(pixel);
            if (farm.Balloon.TryTap(world)) return;
            drag = NearFields(world) ? Drag.Harvest : Drag.Pan;
        }
        if (!Input.GetMouseButton(0)) { drag = Drag.None; return; }

        if (drag == Drag.Pan)
        {
            farm.Pan(screen.ScreenToWorld(pixel) - screen.ScreenToWorld(lastPixel));
        }
        else if (drag == Drag.Harvest)
        {
            // 빠르게 훑어도 빠뜨리지 않도록, 지난 위치에서 현재 위치까지 잘게 나눠 검사
            Vector2 a = screen.ScreenToWorld(lastPixel), b = screen.ScreenToWorld(pixel);
            int steps = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 0.3f), 1, 60);
            for (int i = 0; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                foreach (var field in farm.Fields)
                    if (field.Ready && field.Contains(p)) field.Harvest();
            }
        }
        lastPixel = pixel;
    }

    /// 밭 살짝 바깥에서 시작한 스와이프도 수확으로 인정
    static bool NearFields(Vector2 world)
    {
        foreach (var field in Game.I.Farm.Fields)
            if (field.Contains(world, 1.4f)) return true;
        return false;
    }
}
