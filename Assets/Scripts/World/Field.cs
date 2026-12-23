using UnityEngine;

/// 디저트 밭 1칸. 자동으로 심고, 자라고, 다 자라면 통통 흔들립니다. (시들지 않음)
public class Field : MonoBehaviour
{
    static readonly Vector2[] Spots = { new Vector2(0f, 0.42f), new Vector2(-0.95f, 0f), new Vector2(0.95f, 0f), new Vector2(0f, -0.46f) };

    public bool Ready { get; private set; }

    string crop;
    float grown;       // 심은 뒤 지난 시간(초)
    float readyTime;   // 다 자란 뒤 지난 시간(초)
    float nextSparkle;
    SpriteRenderer glow;
    readonly SpriteRenderer[] plants = new SpriteRenderer[4];
    WorldBar bar;

    public void Init(string cropSprite, int index)
    {
        crop = cropSprite;
        var soil = Farm.NewSprite("Soil", transform, "field_soil", -3000 + index * 2);
        soil.transform.localPosition = new Vector3(0f, -0.14f, 0f); // 그림의 옆면 두께만큼 보정
        glow = Farm.NewSprite("Glow", transform, "field_glow", -2999 + index * 2);
        glow.transform.localPosition = soil.transform.localPosition;
        for (int i = 0; i < plants.Length; i++)
        {
            plants[i] = Farm.NewSprite("Plant", transform, "sprout", 0);
            plants[i].transform.localPosition = Spots[i] + new Vector2(0f, -0.2f);
        }
        bar = new WorldBar("Grow Bar", transform, 1.3f, 0.2f, new Color(0.62f, 0.9f, 0.5f));
        bar.Root.transform.localPosition = new Vector3(0f, -0.86f, 0f);

        // 처음엔 칸마다 조금씩 다르게 자라 있어서 바로 손맛을 볼 수 있음
        grown = Game.I.Config.growSeconds * (0.75f - 0.15f * index);
    }

    void Update()
    {
        float total = Mathf.Max(0.1f, Game.I.Config.growSeconds);
        grown += Time.deltaTime;
        float ratio = Mathf.Clamp01(grown / total);

        if (!Ready && ratio >= 1f)
        {
            Ready = true;
            readyTime = 0f;
            nextSparkle = 0f;
        }
        if (Ready) readyTime += Time.deltaTime;

        for (int i = 0; i < plants.Length; i++)
        {
            var plant = plants[i];
            bool sprout = ratio < 0.35f;
            plant.sprite = Art.Get(sprout ? "sprout" : crop);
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

        glow.color = new Color(1f, 1f, 1f, Ready ? 0.35f + 0.25f * Mathf.Sin(readyTime * 5f) : 0f);
        bar.Root.SetActive(!Ready);
        bar.Set(ratio, 1000);

        if (Ready && readyTime > nextSparkle)
        {
            nextSparkle = readyTime + Random.Range(0.35f, 0.7f);
            var spot = (Vector2)transform.position + new Vector2(Random.Range(-1.1f, 1.1f), Random.Range(-0.1f, 0.8f));
            Game.I.Fx.Sparkles(spot, 1, 20f);
        }
    }

    /// 손가락(월드 좌표)이 마름모 안에 있는지. margin이 클수록 후하게 판정합니다.
    public bool Contains(Vector2 world, float margin = 1.1f)
    {
        var d = (world - (Vector2)transform.position) / Game.I.Farm.FieldScale;
        return Mathf.Abs(d.x) / 2.1f + Mathf.Abs(d.y) / 1.05f <= margin;
    }

    public void Harvest()
    {
        if (!Ready) return;
        Ready = false;
        grown = 0f;

        var game = Game.I;
        game.State.AddExp(game.Config.expPerHarvest);
        game.State.Quest.Report(QuestKind.Harvest, 1);
        game.Sfx.Play(Sfx.Clip.Harvest, Random.Range(0.95f, 1.15f));
        game.Fx.Sparkles(transform.position, 6, 110f);

        // 밭 한 칸의 작물은 모두 같은 양에게 → "밥 1회"
        var sheep = game.Farm.HungriestSheep();
        float food = game.Config.foodPerField;
        sheep.Reserve(food);
        for (int i = 0; i < plants.Length; i++)
        {
            bool last = i == plants.Length - 1;
            var start = (Vector2)plants[i].transform.position + new Vector2(0f, 0.4f);
            game.Fx.CropFly(crop, start, () => sheep.MouthPosition, i * 0.07f,
                () => sheep.Eat(food / plants.Length, last));
        }
    }
}
