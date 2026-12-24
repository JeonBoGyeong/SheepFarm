using UnityEngine;
using UnityEngine.InputSystem;

/// 마우스/손가락 입력.
/// - 건설 중: 미리보기를 끌거나 다른 칸을 눌러 옮기기
/// - 작물 버튼에서 시작: 톡 누르면 한 칸, 끌면 훑은 밭마다 심기
/// - 밭에서 시작한 드래그: 훑어서 수확
/// - 빈 땅에서 시작한 드래그: 카메라 이동
/// - 짧게 터치: 빈 밭 → 작물 고르기, 자라는 밭 → 정보창
public class PointerController : MonoBehaviour
{
    enum Drag { None, Harvest, Seed, Place, Pan }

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

        if (Window.Current == null && (seed = game.Crops.CropAt(pixel)) != null)
        {
            if (game.Crops.CheckUnlocked(seed)) drag = Drag.Seed;
            return;
        }
        if (game.UiBlocks(pixel)) return;

        game.Info.Close();
        var world = game.Screen.ScreenToWorld(pixel);
        if (game.Placer.Active)
        {
            drag = game.Placer.Grabs(world) ? Drag.Place : Drag.Pan;
            return;
        }
        if (game.Farm.Balloon.TryTap(world)) return;
        drag = NearField(world) ? Drag.Harvest : Drag.Pan;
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
            case Drag.Place:
                if (moved) game.Placer.MoveTo(b);
                break;
            case Drag.Seed:
                if (!moved) break;
                game.Crops.Drag(seed, b);
                if (!game.UiBlocks(pixel)) Sweep(a, b, field => { if (game.Crops.Paint(field, seed)) acted = true; });
                break;
        }
        lastPixel = pixel;
    }

    void End()
    {
        var game = Game.I;
        var ended = drag;
        drag = Drag.None;
        if (ended == Drag.None) return;

        if (ended == Drag.Seed)
        {
            if (moved) game.Crops.Drop(acted);
            else game.Crops.PlantTarget(seed);
            return;
        }
        if (!moved && !acted) Tap(game.Screen.ScreenToWorld(startPixel));
    }

    void Tap(Vector2 world)
    {
        var game = Game.I;
        if (game.Placer.Active) { game.Placer.MoveTo(world); return; }

        var field = game.Farm.FieldAt(world);
        if (field == null) game.Crops.Close();
        else if (field.State == FieldState.Empty) game.Crops.OpenPlant(field);
        else
        {
            game.Crops.Close();
            game.Info.Show(field);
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
    static bool NearField(Vector2 world)
    {
        foreach (var field in Game.I.Farm.Fields)
            if (field.Contains(world, 1.5f)) return true;
        return false;
    }
}
