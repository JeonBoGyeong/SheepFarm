using System.Collections.Generic;
using UnityEngine;

/// 목장 전체: 바닥, 소품, 밭 4칸, 양 2마리, 카메라 이동
public class Farm : MonoBehaviour
{
    /// 가로형/세로형에서 무엇을 어디에 둘지. 숫자를 바꾸면 배치가 바뀝니다. (화면 가운데가 0,0)
    struct Arrangement
    {
        public Vector2 pasture, fields, barn, stall, treeA, treeB, lollipop;
        public float pastureScale, fieldScale, propScale, balloonY;

        public static Arrangement Lerp(Arrangement a, Arrangement b, float t) => new Arrangement
        {
            pasture = Vector2.Lerp(a.pasture, b.pasture, t),
            fields = Vector2.Lerp(a.fields, b.fields, t),
            barn = Vector2.Lerp(a.barn, b.barn, t),
            stall = Vector2.Lerp(a.stall, b.stall, t),
            treeA = Vector2.Lerp(a.treeA, b.treeA, t),
            treeB = Vector2.Lerp(a.treeB, b.treeB, t),
            lollipop = Vector2.Lerp(a.lollipop, b.lollipop, t),
            pastureScale = Mathf.Lerp(a.pastureScale, b.pastureScale, t),
            fieldScale = Mathf.Lerp(a.fieldScale, b.fieldScale, t),
            propScale = Mathf.Lerp(a.propScale, b.propScale, t),
            balloonY = Mathf.Lerp(a.balloonY, b.balloonY, t),
        };
    }

    // 세로형: 위에서부터 건물 → 양 → 밭(엄지손가락이 닿는 아래쪽)
    static readonly Arrangement Portrait = new Arrangement
    {
        pasture = new Vector2(0f, 1.1f), pastureScale = 1.15f,
        fields = new Vector2(0f, -4.4f), fieldScale = 1.1f,
        barn = new Vector2(-3.1f, 3.5f), stall = new Vector2(3.2f, 3.5f), propScale = 0.95f,
        treeA = new Vector2(-4.5f, -2.7f), treeB = new Vector2(4.5f, -2.7f), lollipop = new Vector2(4.4f, -6.9f),
        balloonY = 5.6f,
    };

    // 가로형: 왼쪽에 양, 오른쪽에 밭(오른손 엄지)
    static readonly Arrangement Landscape = new Arrangement
    {
        pasture = new Vector2(-4.5f, -0.8f), pastureScale = 1.08f,
        fields = new Vector2(4.9f, -1.0f), fieldScale = 1f,
        barn = new Vector2(-7.7f, 1.1f), stall = new Vector2(0.6f, 1.3f), propScale = 0.75f,
        treeA = new Vector2(8.8f, 1.1f), treeB = new Vector2(2.7f, 1.5f), lollipop = new Vector2(0.25f, -3.5f),
        balloonY = 2.4f,
    };

    public readonly List<Field> Fields = new List<Field>();
    public readonly List<Sheep> Flock = new List<Sheep>();
    public SkyBalloon Balloon { get; private set; }

    public Vector2 FieldsCenter => target.fields;
    public Vector2 PastureCenter => target.pasture;
    public float FieldScale => now.fieldScale;
    public float BalloonY => now.balloonY;

    ScreenLayout screen;
    Arrangement now, from, target;
    float moveTime = 1f;
    Transform pasture, barn, stall, treeA, treeB, lollipop;
    Vector2 pan, panTarget;
    bool focusing;

    public void Init()
    {
        screen = Game.I.Screen;
        BuildGround();

        pasture = NewSprite("Pasture", transform, "pasture", -3500).transform;
        barn = NewSprite("Barn", transform, "barn", 0).transform;
        stall = NewSprite("Stall", transform, "stall", 0).transform;
        treeA = NewSprite("Tree A", transform, "tree", 0).transform;
        treeB = NewSprite("Tree B", transform, "tree", 0).transform;
        lollipop = NewSprite("Lollipop", transform, "lollipop", 0).transform;

        string[] crops = { "crop_strawberry", "crop_vanilla", "crop_choco", "crop_soda" };
        for (int i = 0; i < 4; i++)
        {
            var field = NewChild("Field " + (i + 1), transform).AddComponent<Field>();
            field.Init(crops[i], i);
            Fields.Add(field);
        }

        AddSheep("sheep_milk", new Vector2(-0.35f, 0.05f));
        AddSheep("sheep_choco", new Vector2(0.35f, -0.05f));

        Balloon = NewChild("Balloon", transform).AddComponent<SkyBalloon>();
        Balloon.Init(this);

        now = target = from = CurrentArrangement();
        screen.Changed += OnScreenChanged;
        Apply();
    }

    Arrangement CurrentArrangement() => screen.Mode == ViewMode.Portrait ? Portrait : Landscape;

    void OnScreenChanged()
    {
        from = now;
        target = CurrentArrangement();
        moveTime = 0f;
        Focus(Vector2.zero);
    }

    void AddSheep(string sprite, Vector2 spot)
    {
        var sheep = NewChild(sprite, transform).AddComponent<Sheep>();
        sheep.Init(this, sprite, spot);
        Flock.Add(sheep);
    }

    void BuildGround()
    {
        var parent = NewChild("Ground", transform).transform;
        var light = new Color(0.78f, 0.92f, 0.67f);
        var dark = new Color(0.74f, 0.89f, 0.62f);
        // 마름모 타일을 화면보다 넉넉하게 깔기
        for (int row = -16; row <= 16; row++)
        for (int col = -4; col <= 4; col++)
        {
            bool odd = (row & 1) != 0;
            var tile = NewSprite("Tile", parent, "tile_ground", -4000);
            tile.color = odd ? dark : light;
            tile.transform.localPosition = new Vector3(col * 4.4f + (odd ? 2.2f : 0f), row * 1.1f, 0f);
        }
    }

    void Update()
    {
        if (moveTime < 1f)
        {
            moveTime = Mathf.Min(1f, moveTime + Time.deltaTime / 0.4f);
            now = Arrangement.Lerp(from, target, Ease.InOut(moveTime));
        }
        if (focusing)
        {
            pan = Vector2.Lerp(pan, panTarget, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if ((pan - panTarget).sqrMagnitude < 0.0001f) focusing = false;
        }
        Apply();
    }

    void Apply()
    {
        pasture.localPosition = now.pasture + new Vector2(0f, 0.15f) * now.pastureScale;
        pasture.localScale = Vector3.one * now.pastureScale;
        Prop(barn, now.barn);
        Prop(stall, now.stall);
        Prop(treeA, now.treeA);
        Prop(treeB, now.treeB);
        Prop(lollipop, now.lollipop);

        // 밭 4칸을 마름모 모양(위·왼쪽·오른쪽·아래)으로 배치
        Vector2[] spots = { new Vector2(0f, 1.09f), new Vector2(-2.18f, 0f), new Vector2(2.18f, 0f), new Vector2(0f, -1.09f) };
        for (int i = 0; i < Fields.Count; i++)
        {
            Fields[i].transform.localPosition = now.fields + spots[i] * now.fieldScale;
            Fields[i].transform.localScale = Vector3.one * now.fieldScale;
        }

        var cam = screen.Cam.transform;
        cam.position = new Vector3(pan.x, pan.y - Game.I.Hud.PlayAreaOffset / ScreenLayout.UiPerWorld, -10f);
    }

    void Prop(Transform prop, Vector2 position)
    {
        prop.localPosition = position;
        prop.localScale = Vector3.one * now.propScale;
        prop.GetComponent<SpriteRenderer>().sortingOrder = OrderFor(position.y);
    }

    /// 목초지 안쪽 좌표(-1~1 마름모) → 월드 좌표. 화면 비율이 바뀌어도 양이 목초지 안에 있게 됩니다.
    public Vector2 PasturePoint(Vector2 spot)
        => now.pasture + new Vector2(spot.x * 4.1f, spot.y * 2.05f) * now.pastureScale;

    /// 가장 배고픈 양 (지금 날아가고 있는 먹이까지 계산)
    public Sheep HungriestSheep()
    {
        Sheep best = Flock[0];
        foreach (var sheep in Flock)
            if (sheep.ExpectedFullness < best.ExpectedFullness) best = sheep;
        return best;
    }

    // ---------------------------------------------------------------- 카메라

    public void Pan(Vector2 worldDelta)
    {
        focusing = false;
        pan -= worldDelta;
        pan = new Vector2(Mathf.Clamp(pan.x, -2.5f, 2.5f), Mathf.Clamp(pan.y, -2.5f, 2.5f));
    }

    /// 해당 위치가 잘 보이도록 카메라를 살짝 이동
    public void Focus(Vector2 world)
    {
        panTarget = Vector2.ClampMagnitude(world * 0.3f, 1.5f);
        focusing = true;
    }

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
