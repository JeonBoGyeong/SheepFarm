using System.Collections.Generic;
using UnityEngine;

/// 목장 전체: 바닥, 설치된 밭, 양, 카메라 이동.
/// 처음에는 양 한 마리만 있는 빈 땅입니다.
public class Farm : MonoBehaviour
{
    public const float FieldScale = 0.7f;
    public const float BalloonY = 2.4f;
    static readonly Vector2 PanLimit = new Vector2(8f, 4.5f);

    public readonly List<Field> Fields = new List<Field>();
    public readonly List<Sheep> Flock = new List<Sheep>();
    public SkyBalloon Balloon { get; private set; }

    readonly Dictionary<Vector2Int, Field> fieldAt = new Dictionary<Vector2Int, Field>();
    ScreenLayout screen;
    Vector2 pan;
    bool recentering;

    public void Init()
    {
        screen = Game.I.Screen;
        BuildGround();

        var kinds = Game.I.Config.sheepKinds;
        if (kinds.Length > 0) AddSheep(kinds[0], Vector2.zero);

        Balloon = NewChild("Balloon", transform).AddComponent<SkyBalloon>();
        Balloon.Init();
        MoveCamera();
    }

    void BuildGround()
    {
        var parent = NewChild("Ground", transform).transform;
        var light = new Color(0.78f, 0.92f, 0.67f);
        var dark = new Color(0.74f, 0.89f, 0.62f);
        var outside = new Color(0.9f, 0.94f, 0.93f); // 건설할 수 없는 바깥쪽은 살짝 어둡게
        // 카메라가 끝까지 움직여도 빈 곳이 보이지 않도록 넉넉하게 깔기
        const int reach = 28;
        for (int x = -reach; x <= reach; x++)
        for (int y = -reach; y <= reach; y++)
        {
            var cell = new Vector2Int(x, y);
            var p = IsoGrid.ToWorld(cell);
            if (Mathf.Abs(p.x) > 25f || Mathf.Abs(p.y) > 13f) continue;
            var tile = NewSprite("Tile", parent, "tile_ground", -4000);
            var color = ((x + y) & 1) != 0 ? dark : light;
            tile.color = IsoGrid.Inside(cell) ? color : color * outside;
            tile.transform.localPosition = p;
            tile.transform.localScale = Vector3.one * TileScale;
        }
    }

    /// 바닥 타일 그림(반폭 2.2)을 격자 한 칸 크기로 줄이는 비율
    public const float TileScale = IsoGrid.HalfWidth / 2.2f;

    void Update()
    {
        if (recentering)
        {
            pan = Vector2.Lerp(pan, Vector2.zero, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (pan.sqrMagnitude < 0.0001f) recentering = false;
        }
        MoveCamera();
    }

    void MoveCamera()
        => screen.Cam.transform.position = new Vector3(pan.x, pan.y - Game.I.Hud.PlayAreaOffset / ScreenLayout.UiPerWorld, -10f);

    // ---------------------------------------------------------------- 격자 & 밭

    public bool IsFree(Vector2Int cell) => IsoGrid.Inside(cell) && !fieldAt.ContainsKey(cell);

    public Field FieldAt(Vector2 world)
        => fieldAt.TryGetValue(IsoGrid.ToCell(world), out var field) ? field : null;

    public Field AddField(Vector2Int cell)
    {
        var field = NewChild($"Field {cell.x},{cell.y}", transform).AddComponent<Field>();
        field.transform.localPosition = IsoGrid.ToWorld(cell);
        field.Init(cell);
        Fields.Add(field);
        fieldAt[cell] = field;
        return field;
    }

    /// world에서 가장 가까운 빈칸. 빈칸이 하나도 없으면 false
    public bool NearestFree(Vector2 world, out Vector2Int best)
    {
        best = default;
        float bestDistance = float.MaxValue;
        for (int x = -IsoGrid.Radius; x <= IsoGrid.Radius; x++)
        for (int y = -IsoGrid.Radius; y <= IsoGrid.Radius; y++)
        {
            var cell = new Vector2Int(x, y);
            float distance = (IsoGrid.ToWorld(cell) - world).sqrMagnitude;
            if (distance >= bestDistance || !IsFree(cell)) continue;
            best = cell;
            bestDistance = distance;
        }
        return bestDistance < float.MaxValue;
    }

    // ---------------------------------------------------------------- 양

    public bool FlockFull => Flock.Count >= Game.I.Config.maxSheep;

    public Sheep AddSheep(SheepKind kind, Vector2 position)
    {
        var sheep = NewChild(kind.name, transform).AddComponent<Sheep>();
        sheep.Init(this, kind.woolColor, position);
        Flock.Add(sheep);
        return sheep;
    }

    /// 새로 데려온 양이 나타날 자리: 가운데 근처의 빈칸 중 다른 양과 겹치지 않는 곳
    public Vector2 SheepEntrance()
    {
        var best = Vector2.zero;
        float bestScore = float.MinValue;
        for (int x = -2; x <= 2; x++)
        for (int y = -2; y <= 2; y++)
        {
            var cell = new Vector2Int(x, y);
            if (!IsFree(cell)) continue;
            var p = IsoGrid.ToWorld(cell);
            float nearest = 4f;
            foreach (var sheep in Flock) nearest = Mathf.Min(nearest, (sheep.Position - p).magnitude);
            float score = nearest - (p - new Vector2(0f, -1f)).magnitude * 0.3f; // 위쪽은 상단 바에 가려지므로 살짝 아래로
            if (score > bestScore) { best = p; bestScore = score; }
        }
        if (bestScore == float.MinValue && NearestFree(Vector2.zero, out var free)) best = IsoGrid.ToWorld(free);
        return best;
    }

    /// 가장 배고픈 양 (지금 날아가고 있는 먹이까지 계산)
    public Sheep HungriestSheep()
    {
        if (Flock.Count == 0) return null;
        Sheep best = Flock[0];
        foreach (var sheep in Flock)
            if (sheep.ExpectedFullness < best.ExpectedFullness) best = sheep;
        return best;
    }

    // ---------------------------------------------------------------- 카메라

    public void Pan(Vector2 worldDelta)
    {
        recentering = false;
        pan -= worldDelta;
        pan = new Vector2(Mathf.Clamp(pan.x, -PanLimit.x, PanLimit.x), Mathf.Clamp(pan.y, -PanLimit.y, PanLimit.y));
    }

    /// 카메라를 목장 가운데로 되돌림
    public void Recenter() => recentering = true;

    // ---------------------------------------------------------------- 도우미

    /// 아래쪽(앞)에 있는 것이 위에 그려지도록
    public static int OrderFor(float y) => -Mathf.RoundToInt(y * 100f);

    public static GameObject NewChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    public static SpriteRenderer NewSprite(string name, Transform parent, string sprite, int order)
    {
        var renderer = NewChild(name, parent).AddComponent<SpriteRenderer>();
        renderer.sprite = Art.Get(sprite);
        renderer.sortingOrder = order;
        return renderer;
    }
}

/// 월드 안에 떠 있는 작은 막대 (배고픔, 성장률)
public class WorldBar
{
    const float PixelSize = 0.1f; // "white" 그림 한 변의 월드 길이

    public readonly GameObject Root;
    readonly SpriteRenderer back, fill;
    readonly float width, height;

    public WorldBar(string name, Transform parent, float width, float height, Color color)
    {
        this.width = width;
        this.height = height;
        Root = Farm.NewChild(name, parent);
        back = Farm.NewSprite("Back", Root.transform, "white", 0);
        back.transform.localScale = new Vector3(width / PixelSize, height / PixelSize, 1f);
        back.color = Art.Outline;
        fill = Farm.NewSprite("Fill", Root.transform, "white", 0);
        fill.color = color;
    }

    public void Set(float ratio, int order)
    {
        ratio = Mathf.Clamp01(ratio);
        float inner = width - 0.1f;
        fill.transform.localScale = new Vector3(inner * ratio / PixelSize, (height - 0.1f) / PixelSize, 1f);
        fill.transform.localPosition = new Vector3(-inner * (1f - ratio) / 2f, 0f, 0f);
        back.sortingOrder = order;
        fill.sortingOrder = order + 1;
    }

    public Color Color { set => fill.color = value; }
}
