using UnityEngine;

/// Empty: 빈 밭 / Growing: 작물이 자라는 중이거나 다 자람
public enum FieldState { Empty, Growing }

/// 밭 1칸. 설치 → 심기 → 자람 → 수확. 다 자란 작물은 시들지 않고 기다립니다.
public class Field : MonoBehaviour
{
    static readonly Vector2[] Spots = { new Vector2(0f, 0.42f), new Vector2(-0.95f, 0f), new Vector2(0.95f, 0f), new Vector2(0f, -0.46f) };

    public FieldState State { get; private set; } = FieldState.Empty;
    public CropData Crop { get; private set; }
    public float Growth => Crop == null ? 0f : Mathf.Clamp01(grown / Mathf.Max(0.1f, Crop.growSeconds));
    public float SecondsLeft => Crop == null ? 0f : Mathf.Max(0f, Crop.growSeconds - grown);
    public bool Ready => State == FieldState.Growing && Growth >= 1f;

    float grown;            // 심은 뒤 지난 시간(초)
    float readyTime;        // 다 자란 뒤 지난 시간(초)
    float nextSparkle;
    float popTime = 99f;    // 심은 직후 땅이 통통 튀는 연출
    float builtTime = 99f;  // 설치 연출: 하늘에서 떨어져 쿵
    string builtName;
    const float DropSeconds = 0.28f;
    Vector2 home;
    SpriteRenderer ground, glow, marker, markerIcon;
    readonly SpriteRenderer[] plants = new SpriteRenderer[4];
    WorldBar bar;

    public void Init(Vector2Int cell)
    {
        int depth = IsoGrid.Depth(cell); // 클수록 화면 앞쪽(아래)이라 나중에 그려짐
        home = transform.localPosition;
        transform.localScale = Vector3.one * Farm.FieldScale;
        ground = Farm.NewSprite("Ground", transform, "field_soil", -3000 + depth);
        ground.transform.localPosition = new Vector3(0f, -0.14f, 0f); // 그림의 옆면 두께만큼 보정
        glow = Farm.NewSprite("Glow", transform, "field_glow", -2999 + depth);
        glow.transform.localPosition = ground.transform.localPosition;
        for (int i = 0; i < plants.Length; i++)
        {
            plants[i] = Farm.NewSprite("Plant", transform, "sprout", 0);
            plants[i].transform.localPosition = Spots[i] + new Vector2(0f, -0.2f);
        }
        bar = new WorldBar("Grow Bar", transform, 1.3f, 0.2f, new Color(0.62f, 0.9f, 0.5f));
        bar.Root.transform.localPosition = new Vector3(0f, -0.86f, 0f);

        marker = Farm.NewSprite("Marker", transform, "bubble", 2000 + depth);
        markerIcon = Farm.NewSprite("Icon", marker.transform, "sprout", 2001 + depth);
        markerIcon.transform.localPosition = new Vector3(0f, 0.36f, 0f);
    }

    // ---------------------------------------------------------------- 상태 바꾸기

    /// 설치 완료 연출
    public void PlayBuilt(string name)
    {
        builtTime = 0f;
        builtName = name;
    }

    void DrawBuilt()
    {
        if (builtTime > DropSeconds) return;
        builtTime += Time.deltaTime;
        float t = Mathf.Clamp01(builtTime / DropSeconds);
        transform.localPosition = home + new Vector2(0f, 2.2f * (1f - Ease.InQuad(t)));
        if (t < 1f) return;

        // 땅에 닿는 순간
        builtTime = 99f;
        popTime = 0f;
        var game = Game.I;
        game.Fx.Dust(home);
        game.Fx.Sparkles(home, 14, 170f);
        game.Fx.Label(home + new Vector2(0f, 0.9f), $"{builtName} 완성!");
        game.Sfx.Play(Sfx.Clip.Poof, 0.8f);
        game.Sfx.Play(Sfx.Clip.Fanfare, 1.1f, 0.3f);
    }

    /// 작물을 심거나 바꿈. 다 자란 작물이 있으면 버리지 않고 먼저 수확합니다.
    /// pitch: 여러 칸에 이어 심을 때 소리가 점점 올라가도록
    public bool Plant(CropData crop, float pitch = 0.75f)
    {
        if (crop == null || crop == Crop) return false;
        if (Ready) Harvest();
        Crop = crop;
        State = FieldState.Growing;
        Restart();
        popTime = 0f;
        Game.I.Fx.Sparkles(transform.position, 4, 80f);
        Game.I.Sfx.Play(Sfx.Clip.Harvest, pitch);
        Game.I.State.Quest.Report(QuestKind.Plant, 1);
        return true;
    }

    void Restart()
    {
        grown = 0f;
        readyTime = 0f;
        nextSparkle = 0f;
    }

    public void Harvest()
    {
        if (!Ready) return;
        var crop = Crop;
        Restart();
        if (!Game.I.Config.autoReplant)
        {
            Crop = null;
            State = FieldState.Empty;
        }

        var game = Game.I;
        game.State.AddExp(game.Config.expPerHarvest);
        game.State.Quest.Report(QuestKind.Harvest, 1);
        game.Sfx.Play(Sfx.Clip.Harvest, Random.Range(0.95f, 1.15f));
        game.Fx.Sparkles(transform.position, 6, 110f);

        // 밭 한 칸의 작물은 모두 같은 양에게 → "밥 1회"
        var sheep = game.Farm.HungriestSheep();
        if (sheep == null) return;
        sheep.Reserve(crop.food);
        for (int i = 0; i < plants.Length; i++)
        {
            bool last = i == plants.Length - 1;
            var start = (Vector2)plants[i].transform.position + new Vector2(0f, 0.4f);
            game.Fx.CropFly(crop.sprite, start, () => sheep.MouthPosition, i * 0.07f,
                () => sheep.Eat(crop.food / plants.Length, last));
        }
    }

    /// 손가락(월드 좌표)이 마름모 안에 있는지. margin이 클수록 후하게 판정합니다.
    public bool Contains(Vector2 world, float margin = 1.05f)
    {
        var d = (world - (Vector2)transform.position) / Farm.FieldScale;
        return Mathf.Abs(d.x) / 2.1f + Mathf.Abs(d.y) / 1.05f <= margin;
    }

    // ---------------------------------------------------------------- 그리기

    void Update()
    {
        if (State == FieldState.Growing) grown += Time.deltaTime;
        if (Ready) readyTime += Time.deltaTime;

        DrawBuilt();
        popTime += Time.deltaTime;
        float pop = popTime < 0.4f ? Mathf.Sin(popTime / 0.4f * Mathf.PI * 2f) * (1f - popTime / 0.4f) * 0.12f : 0f;
        transform.localScale = new Vector3(1f + pop, 1f - pop, 1f) * Farm.FieldScale;

        DrawPlants();
        DrawGlow();
        DrawMarker();

        bar.Root.SetActive(State == FieldState.Growing && !Ready);
        bar.Set(Growth, 1000);

        if (Ready && readyTime > nextSparkle)
        {
            nextSparkle = readyTime + Random.Range(0.6f, 1.2f);
            var spot = (Vector2)transform.position + new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-0.1f, 0.6f));
            Game.I.Fx.Sparkles(spot, 1, 20f);
        }
    }

    void DrawPlants()
    {
        float ratio = Growth;
        for (int i = 0; i < plants.Length; i++)
        {
            var plant = plants[i];
            plant.enabled = State == FieldState.Growing;
            if (!plant.enabled) continue;

            bool sprout = ratio < 0.35f;
            plant.sprite = Art.Get(sprout ? "sprout" : Crop.sprite);
            plant.sortingOrder = Farm.OrderFor(plant.transform.position.y);

            float size = sprout ? Mathf.Lerp(0.3f, 1f, ratio / 0.35f) : Mathf.Lerp(0.4f, 0.8f, (ratio - 0.35f) / 0.65f);
            float squash = 0f, tilt = 0f;
            if (Ready)
            {
                size = Mathf.LerpUnclamped(0.8f, 1f, Ease.OutBack(Mathf.Min(1f, readyTime * 4f)));
                float wave = readyTime * 7f + i * 0.9f;
                squash = Mathf.Sin(wave) * 0.09f;
                tilt = Mathf.Sin(wave * 0.5f) * 7f;
            }
            plant.transform.localScale = new Vector3(size * (1f + squash), size * (1f - squash), 1f);
            plant.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }
    }

    void DrawGlow()
    {
        float alpha = 0f;
        if (Game.I.Crops.Target == this) alpha = 0.5f + 0.25f * Mathf.Sin(Time.time * 6f);
        else if (Ready) alpha = 0.35f + 0.25f * Mathf.Sin(readyTime * 5f);
        glow.color = new Color(1f, 1f, 1f, alpha);
    }

    /// 빈 밭에는 새싹 말풍선 (건설 중이거나 작물을 고르는 중에는 가리지 않도록 숨김)
    void DrawMarker()
    {
        bool show = State == FieldState.Empty && !Game.I.Placer.Active && !Game.I.Crops.IsOpen;
        marker.enabled = markerIcon.enabled = show;
        if (!show) return;
        marker.transform.localPosition = new Vector3(0f, -0.1f + Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.15f, 0f);
    }
}
