using UnityEngine;

/// 솜사탕 양. 돌아다니다가 → 풀을 먹고 → 배부르면 몸을 부르르 털고 뿅 뛰면서 솜사탕 털을 뿜습니다.
/// 여기서는 "언제 어떤 동작을 할지"만 정합니다. 동작의 모양은 애니메이션 클립(Assets/Sheep/Animations)에 있습니다.
public class Sheep : MonoBehaviour
{
    const float Full = 100f;
    const float EatDuration = 0.55f;
    const float EatClip = 2f;         // 먹기 클립의 길이
    const float ShakeSpeed = 1.25f;   // 털기 동작의 재생 속도
    const float ShakeDuration = 1.6f / ShakeSpeed;
    const float JumpClip = 0.95f;
    const float RunSpeed = 2.2f;      // 걷기의 몇 배로 달리는지

    public float Fullness { get; private set; }
    public float ExpectedFullness => Fullness + incoming;
    /// 양의 기본 재생 속도에 맞춘 시간. 동작 길이를 잴 때는 이것을 써야 동작이 중간에 잘리지 않음
    float MotionDelta => Time.deltaTime * rig.baseSpeed;
    public Vector2 Position => spot;
    public Vector2 MouthPosition => (Vector2)transform.position + new Vector2(1.0f * facing, 1.05f);

    Farm farm;
    SheepRig rig;
    SpriteRenderer shadow, bubble, bubbleIcon;
    WorldBar bar;

    Vector2 spot, goal;       // 월드 좌표
    float waitTime;
    bool walking, running;
    float jumpTime;           // 0보다 크면 신나서 뛰는 중
    float facing = 1f;
    float incoming;           // 지금 날아오고 있는 먹이의 양
    float eatTime = 99f;      // 마지막으로 먹은 뒤 지난 시간
    float eatMotion = -1f;    // 0 이상이면 먹기 동작 중
    float shakeTime = -1f;    // 0 이상이면 몸 터는 중
    bool released;
    float shownFullness;

    public void Init(Farm farm, Color wool, Vector2 startSpot)
    {
        this.farm = farm;
        spot = goal = startSpot;
        facing = startSpot.x <= 0f ? 1f : -1f;
        waitTime = Random.Range(0.5f, 2f);

        shadow = Farm.NewSprite("Shadow", transform, "shadow", -2000);
        rig = Instantiate(Resources.Load<GameObject>("Sheep"), transform).GetComponent<SheepRig>();
        rig.SetWoolColor(wool);
        rig.WoolPopped += ReleaseWool;

        bar = new WorldBar("Hunger Bar", transform, 1.5f, 0.26f, Color.white);
        bar.Root.transform.localPosition = new Vector3(0f, 2.55f, 0f);
        bubble = Farm.NewSprite("Bubble", transform, "bubble", 0);
        bubble.transform.localPosition = new Vector3(0f, 2.7f, 0f);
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
        if (eatMotion < 0f) eatMotion = 0f;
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
        walking = false;

        if (shakeTime >= 0f) UpdateShake();
        else if (Fullness >= Full - 0.01f && eatTime > EatDuration + 0.1f) StartShake();
        else if (eatMotion >= 0f)
        {
            eatMotion += MotionDelta;
            // 한 번 다 씹었을 때 그 사이 더 먹은 게 있으면 한 번 더 씹기
            if (eatMotion >= EatClip) eatMotion = eatTime < EatClip * 0.5f ? 0f : -1f;
        }
        else if (jumpTime > 0f) jumpTime -= MotionDelta;
        else if (incoming <= 0f) Wander(); // 먹이를 기다리는 동안은 제자리에

        ChooseMotion();
        Draw();
    }

    void ChooseMotion()
    {
        var motion = shakeTime >= 0f ? SheepMotion.Shake
            : eatMotion >= 0f ? SheepMotion.Eat
            : jumpTime > 0f ? SheepMotion.Jump
            : walking ? (running ? SheepMotion.Run : SheepMotion.Walk)
            : SheepMotion.Idle;
        rig.Speed = motion == SheepMotion.Shake ? ShakeSpeed : 1f;
        rig.Play(motion);
    }

    void Wander()
    {
        // 가려던 자리에 밭이 생기면 목적지를 바꾸고, 서 있는 자리에 생기면 바로 뛰어서 비켜 줌
        if (!farm.IsFree(IsoGrid.ToCell(goal)) && farm.NearestFree(spot, out var free)) goal = IsoGrid.ToWorld(free);
        if (!farm.IsFree(IsoGrid.ToCell(spot)))
        {
            waitTime = 0f;
            running = true;
        }
        if (waitTime > 0f) { waitTime -= Time.deltaTime; return; }

        var to = goal - spot;
        float step = Game.I.Config.sheepSpeed * (running ? RunSpeed : 1f) * MotionDelta;
        if (to.magnitude < 0.01f || step >= to.magnitude)
        {
            spot = goal;
            goal = PickGoal();
            waitTime = Random.Range(1f, 3f);
            running = Random.value < 0.3f;                          // 가끔은 달려감
            if (Random.value < 0.35f) jumpTime = JumpClip * Random.Range(1, 3); // 가끔 신나서 펄쩍펄쩍
            return;
        }
        spot += to.normalized * step;
        walking = true;
        if (Mathf.Abs(to.x) > 0.02f) facing = Mathf.Sign(to.x);
    }

    /// 지금 칸이나 바로 옆 빈칸 안에서 다음 자리를 고름.
    /// 옆 칸까지만 가므로 도중에 밭을 밟지 않습니다. 다른 양과는 되도록 떨어진 곳으로.
    Vector2 PickGoal()
    {
        var here = IsoGrid.ToCell(spot);
        var best = spot;
        float bestScore = float.MinValue;
        for (int tries = 0; tries < 16; tries++)
        {
            var cell = here;
            if (Random.value < 0.85f) cell += IsoGrid.Neighbors[Random.Range(0, IsoGrid.Neighbors.Length)];
            if (!farm.IsFree(cell)) continue;
            var p = IsoGrid.ToWorld(cell + new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.35f, 0.35f)));
            float score = Random.value;
            foreach (var other in farm.Flock)
                if (other != this) score -= Mathf.Max(0f, 2f - Mathf.Min((other.goal - p).magnitude, (other.spot - p).magnitude)) * 3f;
            // 화면 가운데에서 너무 멀리 가거나, 말풍선이 상단 바에 가려지지 않도록
            score -= Mathf.Max(0f, Mathf.Abs(p.x) - 6.5f) * 2f + Mathf.Max(0f, Mathf.Abs(p.y + 1.2f) - 2.2f) * 2f;
            if (score > bestScore) { best = p; bestScore = score; }
        }
        return best;
    }

    void StartShake()
    {
        shakeTime = 0f;
        released = false;
        eatMotion = -1f;
        jumpTime = 0f;
    }

    void UpdateShake()
    {
        shakeTime += MotionDelta;
        if (shakeTime < ShakeDuration) return;
        ReleaseWool(); // 혹시 클립의 이벤트가 지워졌더라도 털은 반드시 나오도록
        shakeTime = -1f;
        waitTime = Random.Range(0.3f, 1f);
    }

    /// 털기 클립에서 뿅 뛰는 순간 불림
    void ReleaseWool()
    {
        if (released || shakeTime < 0f) return;
        released = true;
        Fullness = Mathf.Max(0f, Fullness - Full);
        var config = Game.I.Config;
        Game.I.Sfx.Play(Sfx.Clip.Poof);
        for (int i = 0; i < config.puffsPerShake; i++)
            Game.I.Fx.PuffToCoin((Vector2)transform.position + new Vector2(Random.Range(-0.6f, 0.6f), 1.2f), config.goldPerPuff, i * 0.06f);
    }

    void Draw()
    {
        transform.localPosition = spot;
        int order = Farm.OrderFor(transform.position.y);
        rig.SortingOrder = order;

        // 먹은 직후: 1.2배로 빵빵 → 출렁이며 복귀 (배가 부푸는 느낌이라 클립과 별개로 겹쳐서 적용)
        var scale = Vector2.one;
        if (eatTime < EatDuration)
        {
            float t = eatTime / EatDuration;
            float puff = Game.I.Config.eatPuffScale - 1f;
            float grow = Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI) * puff;
            float wobble = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 0.1f;
            scale = new Vector2(1f + grow + wobble, 1f + grow - wobble);
        }
        rig.transform.localScale = new Vector3(scale.x * facing, scale.y, 1f);

        // 높이 뛸수록 그림자는 작고 옅게
        float air = Mathf.Clamp01(rig.Lift / 1.2f);
        shadow.transform.localScale = new Vector3(1.05f * scale.x * (1f - air * 0.4f), 0.75f * (1f - air * 0.4f), 1f);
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
            bubble.transform.localPosition = new Vector3(0f, 2.7f + Mathf.Sin(Time.time * 3f) * 0.05f, 0f);
            bubble.sortingOrder = order + 1510;
            bubbleIcon.sortingOrder = order + 1511;
        }
    }
}
