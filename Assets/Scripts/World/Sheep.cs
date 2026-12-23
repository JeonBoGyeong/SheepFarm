using UnityEngine;

/// 솜사탕 양. 돌아다니다가 → 먹고 부풀고(스쿼시&스트레치) → 배부르면 몸을 털어 솜사탕 털을 뿜습니다.
public class Sheep : MonoBehaviour
{
    const float Full = 100f;
    const float EatDuration = 0.55f;
    const float ShakeDuration = 0.9f;

    public float Fullness { get; private set; }
    public float ExpectedFullness => Fullness + incoming;
    public Vector2 MouthPosition => (Vector2)transform.position + new Vector2(0.65f * facing, 0.9f);

    Farm farm;
    string sprite;
    Transform body;
    SpriteRenderer bodyRenderer, shadow, bubble, bubbleIcon;
    WorldBar bar;

    Vector2 spot, goal;       // 목초지 안쪽 좌표
    float waitTime, walkTime;
    float facing = 1f;
    float incoming;           // 지금 날아오고 있는 먹이의 양
    float eatTime = 99f;      // 마지막으로 먹은 뒤 지난 시간
    float shakeTime = -1f;    // 0 이상이면 몸 터는 중
    bool released;
    float shownFullness;

    public void Init(Farm farm, string sprite, Vector2 startSpot)
    {
        this.farm = farm;
        this.sprite = sprite;
        spot = goal = startSpot;
        facing = startSpot.x < 0f ? 1f : -1f;
        waitTime = Random.Range(0.5f, 2f);

        shadow = Farm.NewSprite("Shadow", transform, "shadow", -2000);
        body = Farm.NewChild("Body", transform).transform;
        bodyRenderer = body.gameObject.AddComponent<SpriteRenderer>();
        bodyRenderer.sprite = Art.Get(sprite);

        bar = new WorldBar("Hunger Bar", transform, 1.5f, 0.26f, Color.white);
        bar.Root.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        bubble = Farm.NewSprite("Bubble", transform, "bubble", 0);
        bubble.transform.localPosition = new Vector3(0f, 2.45f, 0f);
        bubbleIcon = Farm.NewSprite("Icon", bubble.transform, "crop_strawberry", 0);
        bubbleIcon.transform.localPosition = new Vector3(0f, 0.36f, 0f);
        bubbleIcon.transform.localScale = Vector3.one * 0.6f;
    }

    /// 먹이가 날아오기 시작했음을 알림 (다른 밭의 먹이가 한 마리에게 몰리지 않도록)
    public void Reserve(float food) => incoming += food;

    public void Eat(float food, bool mealFinished)
    {
        incoming = Mathf.Max(0f, incoming - food);
        Fullness += food;
        eatTime = 0f;
        Game.I.Sfx.Play(Sfx.Clip.Munch, Random.Range(0.9f, 1.2f), 0.35f);
        if (mealFinished)
        {
            Game.I.State.Quest.Report(QuestKind.Feed, 1);
            Game.I.Fx.Heart((Vector2)transform.position + new Vector2(0f, 2f));
        }
    }

    void Update()
    {
        eatTime += Time.deltaTime;

        if (shakeTime >= 0f) UpdateShake();
        else if (Fullness >= Full - 0.01f && eatTime > EatDuration + 0.1f) { shakeTime = 0f; released = false; }
        else if (incoming <= 0f && eatTime > EatDuration) Wander();
        else walkTime = 0f; // 먹이를 기다리는 동안은 제자리에

        Draw();
    }

    void Wander()
    {
        if (waitTime > 0f) { waitTime -= Time.deltaTime; walkTime = 0f; return; }

        var to = goal - spot;
        // 목초지 좌표는 가로가 세로의 2배이므로 걷는 속도를 맞춰 줌
        float step = Game.I.Config.sheepSpeed * Time.deltaTime / new Vector2(to.normalized.x * 4.1f, to.normalized.y * 2.05f).magnitude;
        if (to.magnitude < 0.01f || step >= to.magnitude)
        {
            spot = goal;
            goal = PickGoal();
            waitTime = Random.Range(1f, 3f);
            return;
        }
        spot += to.normalized * step;
        walkTime += Time.deltaTime;
        if (Mathf.Abs(to.x) > 0.02f) facing = Mathf.Sign(to.x);
    }

    /// 다른 양과 겹치지 않는 빈자리를 고름 (없으면 그나마 가장 먼 자리)
    Vector2 PickGoal()
    {
        var best = spot;
        float bestDistance = -1f;
        for (int tries = 0; tries < 12; tries++)
        {
            var p = new Vector2(Random.Range(-0.62f, 0.62f), Random.Range(-0.6f, 0.4f));
            if (Mathf.Abs(p.x) + Mathf.Abs(p.y) > 0.64f) continue;
            float distance = 9f;
            foreach (var other in farm.Flock)
                if (other != this) distance = Mathf.Min(distance, Mathf.Min((other.goal - p).magnitude, (other.spot - p).magnitude));
            if (distance > 0.7f) return p;
            if (distance > bestDistance) { best = p; bestDistance = distance; }
        }
        return best;
    }

    void UpdateShake()
    {
        shakeTime += Time.deltaTime;
        if (!released && shakeTime > ShakeDuration * 0.45f)
        {
            released = true;
            Fullness = Mathf.Max(0f, Fullness - Full);
            var config = Game.I.Config;
            Game.I.Sfx.Play(Sfx.Clip.Poof);
            for (int i = 0; i < config.puffsPerShake; i++)
                Game.I.Fx.PuffToCoin((Vector2)transform.position + new Vector2(Random.Range(-0.5f, 0.5f), 1.1f), config.goldPerPuff, i * 0.06f);
        }
        if (shakeTime >= ShakeDuration)
        {
            shakeTime = -1f;
            waitTime = Random.Range(0.3f, 1f);
        }
    }

    void Draw()
    {
        transform.localPosition = farm.PasturePoint(spot);
        int order = Farm.OrderFor(transform.position.y);

        var scale = Vector2.one;
        float tilt = 0f, lift = 0f, shiftX = 0f;

        // 숨쉬기
        float breathe = Mathf.Sin(Time.time * 2.4f + facing) * 0.015f;
        scale += new Vector2(-breathe, breathe);

        // 걷기: 통통 튀는 걸음
        if (walkTime > 0f && waitTime <= 0f && shakeTime < 0f)
        {
            float hop = Mathf.Abs(Mathf.Sin(walkTime * 7f));
            lift = hop * 0.14f;
            tilt = Mathf.Sin(walkTime * 7f) * 3f;
        }

        // 먹은 직후: 살짝 눌렸다가 → 1.2배로 빵빵 → 출렁이며 복귀
        if (eatTime < EatDuration)
        {
            float t = eatTime / EatDuration;
            float puff = Game.I.Config.eatPuffScale - 1f;
            float grow = Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI) * puff;
            float wobble = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 0.1f;
            scale.x *= 1f + grow + wobble;
            scale.y *= 1f + grow - wobble;
        }

        // 몸 털기: 빠른 잔진동
        if (shakeTime >= 0f)
        {
            float strength = Mathf.Sin(Mathf.Clamp01(shakeTime / ShakeDuration) * Mathf.PI);
            tilt = Mathf.Sin(shakeTime * 62f) * 6f * strength;
            shiftX = Mathf.Sin(shakeTime * 75f) * 0.07f * strength;
            scale.x *= 1f + 0.1f * strength;
            scale.y *= 1f + 0.04f * strength;
        }

        body.localPosition = new Vector3(shiftX, lift, 0f);
        body.localRotation = Quaternion.Euler(0f, 0f, tilt);
        body.localScale = new Vector3(scale.x * facing, scale.y, 1f);
        bool happy = eatTime < 1f || shakeTime >= 0f;
        bodyRenderer.sprite = Art.Get(happy ? sprite + "_happy" : sprite);
        bodyRenderer.sortingOrder = order;
        shadow.transform.localScale = new Vector3(1.05f * scale.x, 0.75f, 1f);
        shadow.transform.localPosition = new Vector3(0f, 0.08f, 0f);

        shownFullness = Mathf.MoveTowards(shownFullness, Mathf.Min(Full, Fullness), 260f * Time.deltaTime);
        float ratio = shownFullness / Full;
        bar.Color = Color.Lerp(new Color(1f, 0.65f, 0.4f), new Color(0.62f, 0.9f, 0.5f), ratio);
        bar.Set(ratio, order + 1500);

        // 배고프면 말풍선
        bool hungry = ExpectedFullness < 50f && shakeTime < 0f && eatTime > 1.2f;
        bubble.gameObject.SetActive(hungry);
        if (hungry)
        {
            bubble.transform.localPosition = new Vector3(0f, 2.45f + Mathf.Sin(Time.time * 3f) * 0.05f, 0f);
            bubble.sortingOrder = order + 1510;
            bubbleIcon.sortingOrder = order + 1511;
        }
    }
}
