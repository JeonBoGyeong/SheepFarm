using UnityEngine;

/// 게임의 시작점. 재생(▶) 버튼을 누르면 자동으로 실행되어 목장·양·UI를 모두 만들어 줍니다.
public class Game : MonoBehaviour
{
    public static Game I { get; private set; }

    public GameConfig Config { get; private set; }
    public GameState State { get; private set; }
    public ScreenLayout Screen { get; private set; }
    public Farm Farm { get; private set; }
    public Hud Hud { get; private set; }
    public FxLayer Fx { get; private set; }
    public Sfx Sfx { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        // Main 씬 또는 아직 저장하지 않은 빈 씬에서만 실행 (나중에 다른 씬을 만들어도 방해되지 않도록)
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (scene != "Main" && scene != "") return;
#if !ENABLE_LEGACY_INPUT_MANAGER
        Debug.LogError("[솜사탕 양 목장] 입력 설정을 바꿔야 합니다: Edit > Project Settings > Player > Other Settings > Active Input Handling 을 'Both' 로 바꾼 뒤 Unity를 다시 시작하세요.");
#endif
        new GameObject("Game").AddComponent<Game>();
    }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Input.multiTouchEnabled = false;

        Config = Resources.Load<GameConfig>("GameConfig");
        if (Config == null) Config = ScriptableObject.CreateInstance<GameConfig>();
        State = new GameState(Config);

        // 순서 중요: 화면 틀 → UI → 연출 → 목장
        Sfx = gameObject.AddComponent<Sfx>();
        Screen = gameObject.AddComponent<ScreenLayout>();
        Screen.Init();
        Hud = gameObject.AddComponent<Hud>();
        Hud.Init();
        Fx = gameObject.AddComponent<FxLayer>();
        Fx.Init(Screen.Frame);
        Farm = gameObject.AddComponent<Farm>();
        Farm.Init();
        gameObject.AddComponent<PointerController>();

        State.LeveledUp += level =>
        {
            Hud.Toast($"레벨 {level} 달성!");
            Sfx.Play(Sfx.Clip.Fanfare);
        };
    }

    /// 가이드 퀘스트 배너를 눌렀을 때
    public void OnQuestTapped()
    {
        var quest = State.Quest;
        var kind = quest.Kind;
        if (!quest.Advance())
        {
            // 아직 진행 중이면 어디를 봐야 하는지 알려 줌
            Farm.Focus(kind == QuestKind.Harvest ? Farm.FieldsCenter : Farm.PastureCenter);
            Hud.Toast(kind == QuestKind.Harvest ? "다 자란 밭을 손가락으로 쓱 훑어 보세요!"
                : "작물을 수확하면 양이 먹고 동전을 뿜어요!");
            return;
        }
        Sfx.Play(Sfx.Clip.Fanfare);
        Fx.CoinBurst(Fx.FromUi(Hud.QuestIcon), Config.questRewardGold, 8);
        if (kind == QuestKind.Gold) Fx.CrystalFly(Fx.FromUi(Hud.QuestIcon), Config.questRewardCrystal);
        State.AddExp(Config.questRewardExp);
    }
}
