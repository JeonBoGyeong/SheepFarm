using UnityEngine;
using UnityEngine.InputSystem;

/// 마우스/손가락 입력.
/// - 밭에서 시작한 드래그: 수확 (씨앗 선택창이 열려 있으면 심기)
/// - 씨앗 카드에서 시작한 드래그: 훑은 밭에 심기
/// - 빈 땅에서 시작한 드래그: 카메라 이동
/// - 짧게 터치: 황무지 → 상점, 빈 밭 → 씨앗 선택, 자라는 밭 → 정보창
public class PointerController : MonoBehaviour
{
    enum Drag { None, Harvest, Paint, Seed, Pan }

    Drag drag;
    Vector2 startPixel, lastPixel;
    bool moved, acted, wasPressed;
    CropData seed;

    void Update()
    {
        var pointer = Pointer.current; // 마우스와 터치를 똑같이 다룸
        if (pointer == null) return;
        var pixel = pointer.position.ReadValue();
        bool pressed = pointer.press.isPressed;

        if (pressed && !wasPressed) Begin(pixel);
        if (pressed && drag != Drag.None) Move(pixel);
        if (!pressed && wasPressed) End();
        wasPressed = pressed;
    }

    void Begin(Vector2 pixel)
    {
        var game = Game.I;
        startPixel = lastPixel = pixel;
        moved = acted = false;
        drag = Drag.None;

        if (!game.Shop.IsOpen && game.Seeds.IsOpen && (seed = game.Seeds.CropAt(pixel)) != null)
        {
            drag = Drag.Seed;
            return;
        }
        if (game.UiBlocks(pixel)) return;

        game.Info.Close();
        var world = game.Screen.ScreenToWorld(pixel);
        if (game.Farm.Balloon.TryTap(world)) return;

        if (game.Farm.Reclaiming) drag = Drag.Pan;
        else if (game.Seeds.IsOpen) drag = game.Farm.FieldAt(world) != null ? Drag.Paint : Drag.Pan;
        else drag = NearOwnedField(world) ? Drag.Harvest : Drag.Pan;
    }

    void Move(Vector2 pixel)
    {
        var game = Game.I;
        // 손가락이 살짝 흔들린 것은 드래그로 치지 않음
        if ((pixel - startPixel).magnitude > UnityEngine.Screen.height * 0.02f) moved = true;
        Vector2 a = game.Screen.ScreenToWorld(lastPixel), b = game.Screen.ScreenToWorld(pixel);

        switch (drag)
        {
            case Drag.Pan:
                if (moved) game.Farm.Pan(b - a);
                break;
            case Drag.Harvest:
                Sweep(a, b, field => { if (field.Ready) { field.Harvest(); acted = true; } });
                break;
            case Drag.Paint:
                if (game.Seeds.Selected != null) Sweep(a, b, field => PaintWith(field, game.Seeds.Selected));
                break;
            case Drag.Seed:
                if (!moved) break;
                game.Seeds.ShowGhost(seed, b);
                if (!game.UiBlocks(pixel)) Sweep(a, b, field => PaintWith(field, seed));
                break;
        }
        lastPixel = pixel;
    }

    void PaintWith(Field field, CropData crop)
    {
        var before = field.Crop;
        Game.I.Seeds.Paint(field, crop);
        if (field.Crop != before) acted = true;
    }

    void End()
    {
        var game = Game.I;
        var ended = drag;
        drag = Drag.None;
        if (ended == Drag.None) return;

        if (ended == Drag.Seed || ended == Drag.Paint)
        {
            game.Seeds.ShowGhost(null, Vector2.zero);
            if (acted) { game.Seeds.FinishPlanting(); return; }
        }
        if (moved || acted || ended == Drag.Seed) return;
        Tap(game.Screen.ScreenToWorld(startPixel));
    }

    void Tap(Vector2 world)
    {
        var game = Game.I;
        var field = game.Farm.FieldAt(world);

        if (game.Farm.Reclaiming)
        {
            if (field != null && field.State == FieldState.Wild) game.Farm.ReclaimField(field);
            return;
        }
        if (field == null) { game.Seeds.Close(); return; }

        switch (field.State)
        {
            case FieldState.Wild: game.Shop.Open(); break;
            case FieldState.Empty:
                if (game.Seeds.IsOpen) game.Seeds.Retarget(field);
                else game.Seeds.OpenPlant(field);
                break;
            default:
                game.Seeds.Close();
                game.Info.Show(field);
                break;
        }
    }

    /// 빠르게 훑어도 빠뜨리지 않도록, 지난 위치에서 현재 위치까지 잘게 나눠 검사
    static void Sweep(Vector2 a, Vector2 b, System.Action<Field> action)
    {
        int steps = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 0.25f), 1, 80);
        for (int i = 0; i <= steps; i++)
        {
            var field = Game.I.Farm.FieldAt(Vector2.Lerp(a, b, i / (float)steps));
            if (field != null) action(field);
        }
    }

    /// 밭 살짝 바깥에서 시작한 스와이프도 수확으로 인정
    static bool NearOwnedField(Vector2 world)
    {
        foreach (var field in Game.I.Farm.Fields)
            if (field.State != FieldState.Wild && field.Contains(world, 1.5f)) return true;
        return Game.I.Farm.FieldAt(world) != null;
    }
}
