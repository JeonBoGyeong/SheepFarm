using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// 상단 재화 바와 양 마릿수, 오른쪽 위 가이드 퀘스트, 왼쪽 아래 메뉴 버튼, 토스트 메시지, 건설 안내
public class Hud : MonoBehaviour
{
    // UI가 차지하는 높이와 간격 (UI 단위)
    public const float TopBarHeight = 130f, Gap = 14f;
    const float MenuButton = 132f;

    public RectTransform GoldIcon { get; private set; }
    public RectTransform CrystalIcon { get; private set; }
    public RectTransform QuestIcon { get; private set; }

    ScreenLayout screen;
    GameState state;

    RectTransform topBar, menu, quest;
    Image questPanel;
    Text levelText, goldText, crystalText, questText, questSub, toastText, flockText, guideText;
    UiBar expBar, questBar;
    Image toastPanel;
    RectTransform buildGuide;

    float shownGold, goldPop, crystalPop, toastTime;

    static readonly Color QuestIdle = new Color(1f, 0.97f, 0.9f);
    static readonly Color QuestDone = new Color(0.62f, 0.9f, 0.5f);

    /// 월드 중심이 화면 중심보다 얼마나 위에 있어야 하는지 (상단 바 높이만큼 아래로)
    public float PlayAreaOffset => -(TopBarHeight + Gap) / 2f;

    public void Init()
    {
        screen = Game.I.Screen;
        state = Game.I.State;
        shownGold = state.Gold;

        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        BuildTopBar();
        BuildQuest();
        BuildMenu();
        BuildToast();
        BuildBuildGuide();

        screen.Changed += Layout;
        Layout();
    }

    // ---------------------------------------------------------------- 만들기

    void BuildTopBar()
    {
        var panel = Ui.Image("Top Bar", screen.Frame, "ui_panel", Art.Cream);
        topBar = panel.rectTransform;

        // 왼쪽: 레벨 + 경험치
        var left = new Vector2(0f, 0.5f);
        expBar = new UiBar("Exp Bar", topBar, new Color(0.55f, 0.82f, 0.95f));
        Ui.Place(expBar.Root, left, left, new Vector2(85f, 0f), new Vector2(195f, 44f));
        var star = Ui.Image("Level Badge", topBar, "icon_star", Color.white);
        Ui.Place(star.rectTransform, left, new Vector2(0.5f, 0.5f), new Vector2(68f, 0f), new Vector2(112f, 112f));
        levelText = Ui.Text("Level", star.transform, 38, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(levelText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(80f, 50f));

        // 그 옆: 목장에 있는 양 마릿수
        var flock = Ui.Image("Flock Pill", topBar, "ui_fill", new Color(0.95f, 0.87f, 0.76f));
        Ui.Place(flock.rectTransform, left, left, new Vector2(345f, 0f), new Vector2(160f, 56f));
        var sheep = Ui.Image("Flock Icon", topBar, "sheep_icon", Color.white);
        sheep.preserveAspect = true;
        Ui.Place(sheep.rectTransform, left, new Vector2(0.5f, 0.5f), new Vector2(356f, 0f), new Vector2(78f, 70f));
        flockText = Ui.Text("Flock Text", topBar, 36, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(flockText.rectTransform, left, new Vector2(0.5f, 0.5f), new Vector2(446f, 0f), new Vector2(100f, 50f));

        // 가운데: 골드 + 설탕 결정
        goldText = Currency("Gold", "coin", -190f, 235f, out var goldIcon);
        GoldIcon = goldIcon;
        crystalText = Currency("Crystal", "crystal", 85f, 155f, out var crystalIcon);
        CrystalIcon = crystalIcon;

        // 오른쪽: 창고 + 메뉴
        TopButton("창고", "icon_storage", -152f);
        TopButton("메뉴", "icon_menu", -58f);
    }

    Text Currency(string name, string icon, float x, float width, out RectTransform iconRect)
    {
        var mid = new Vector2(0.5f, 0.5f);
        var pill = Ui.Image(name + " Pill", topBar, "ui_fill", new Color(0.95f, 0.87f, 0.76f));
        Ui.Place(pill.rectTransform, mid, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(width, 64f));
        var img = Ui.Image(name + " Icon", topBar, icon, Color.white);
        Ui.Place(img.rectTransform, mid, mid, new Vector2(x + 12f, 0f), new Vector2(78f, 78f));
        iconRect = img.rectTransform;
        var text = Ui.Text(name + " Text", topBar, 42, TextAnchor.MiddleRight, Art.Outline);
        Ui.Place(text.rectTransform, mid, new Vector2(1f, 0.5f), new Vector2(x + width - 18f, 0f), new Vector2(width - 60f, 60f));
        return text;
    }

    void TopButton(string label, string icon, float x)
    {
        var img = Ui.Image(label, topBar, icon, Color.white);
        Ui.Place(img.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(84f, 84f));
        Ui.Clickable(img, () => ComingSoon(label));
    }

    void BuildQuest()
    {
        questPanel = Ui.Image("Quest Banner", screen.Frame, "ui_panel", QuestIdle);
        quest = questPanel.rectTransform;
        Ui.Clickable(questPanel, () => Game.I.OnQuestTapped());

        var left = new Vector2(0f, 0.5f);
        var icon = Ui.Image("Icon", quest, "crop_strawberry", Color.white);
        icon.preserveAspect = true;
        QuestIcon = icon.rectTransform;
        Ui.Place(QuestIcon, left, new Vector2(0.5f, 0.5f), new Vector2(50f, 0f), new Vector2(60f, 60f));
        questText = Ui.Text("Title", quest, 29, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(questText.rectTransform, left, left, new Vector2(92f, 17f), new Vector2(330f, 36f));
        questBar = new UiBar("Bar", quest, new Color(1f, 0.62f, 0.72f));
        questSub = Ui.Text("Sub", quest, 25, TextAnchor.MiddleRight, Art.Outline);
    }

    void BuildMenu()
    {
        menu = Ui.Rect("Menu", screen.Frame);
        string[] names = { "건설", "도감", "뽑기", "상점" };
        string[] icons = { "icon_build", "icon_book", "icon_gacha", "icon_shop" };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var button = Ui.Image("Menu " + names[i], menu, "ui_panel", Art.Cream);
            Ui.Clickable(button, () => OnMenu(index, names[index]));
            Ui.Place(button.rectTransform, Vector2.zero, Vector2.zero, new Vector2(i * (MenuButton + 12f), 0f), new Vector2(MenuButton, MenuButton));
            var icon = Ui.Image("Icon", button.transform, icons[i], Color.white);
            Ui.Place(icon.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 17f), new Vector2(76f, 76f));
            var text = Ui.Text("Label", button.transform, 30, TextAnchor.MiddleCenter, Art.Outline);
            text.text = names[i];
            Ui.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(120f, 34f));
        }
        Ui.Place(menu, Vector2.zero, Vector2.zero, new Vector2(Gap, Gap), new Vector2(names.Length * (MenuButton + 12f) - 12f, MenuButton));
    }

    void BuildToast()
    {
        toastPanel = Ui.Image("Toast", screen.Frame, "ui_fill", Art.Outline);
        toastText = Ui.Text("Text", toastPanel.transform, 38, TextAnchor.MiddleCenter, Color.white);
        Ui.Place(toastText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 60f));
        toastPanel.gameObject.SetActive(false);
    }

    void BuildBuildGuide()
    {
        var panel = Ui.Image("Build Guide", screen.Frame, "ui_panel", new Color(0.85f, 1f, 0.75f));
        buildGuide = panel.rectTransform;
        guideText = Ui.Text("Text", buildGuide, 36, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(guideText.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(860f, 50f));
        buildGuide.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- 배치 (화면 크기가 바뀔 때마다 호출)

    void Layout()
    {
        float width = screen.Size.x - Gap * 2f;
        var top = new Vector2(0.5f, 1f);

        Ui.Place(topBar, top, top, new Vector2(0f, -Gap), new Vector2(width, TopBarHeight));

        Ui.Place(quest, Vector2.one, Vector2.one, new Vector2(-Gap, -TopBarHeight - Gap * 2f), new Vector2(430f, 96f));
        Ui.Place(questBar.Root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(92f, -20f), new Vector2(190f, 22f));
        Ui.Place(questSub.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, -19f), new Vector2(120f, 32f));

        Ui.Place(toastPanel.rectTransform, top, top, new Vector2(0f, -TopBarHeight - 130f), new Vector2(860f, 84f));
        Ui.Place(buildGuide, top, top, new Vector2(0f, -TopBarHeight - Gap * 2f), new Vector2(900f, 88f));
    }

    // ---------------------------------------------------------------- 동작

    /// 이 화면 좌표가 상단 바·퀘스트·메뉴 위인지
    public bool Blocks(Vector2 pixel)
        => !screen.InFrame(pixel) || Ui.Contains(topBar, pixel) || Ui.Contains(quest, pixel)
           || Ui.Contains(menu, pixel) || Ui.Contains(buildGuide, pixel);

    /// 건설 중에는 메뉴와 퀘스트를 치우고 안내만 보여 줌. null이면 원래대로
    public void ShowBuildGuide(BuildData data)
    {
        bool building = data != null;
        buildGuide.gameObject.SetActive(building);
        menu.gameObject.SetActive(!building);
        quest.gameObject.SetActive(!building);
        if (building) guideText.text = $"{Josa.Add(data.name, "을", "를")} 끌어 자리를 정하고 체크를 누르세요 (1칸 {data.price:N0} 골드)";
    }

    void OnMenu(int index, string label)
    {
        if (index == 0) Game.I.Build.Open();
        else if (index == 2) Game.I.Gacha.Open();
        else ComingSoon(label);
    }

    public void Toast(string message)
    {
        toastText.text = message;
        toastTime = 2f;
        toastPanel.gameObject.SetActive(true);
        toastPanel.transform.SetAsLastSibling(); // 창 위에서도 보이도록
    }

    public void ComingSoon(string label) => Toast($"'{label}' 기능은 준비 중이에요!");

    public void PopGold() => goldPop = 1f;
    public void PopCrystal() => crystalPop = 1f;

    void Update()
    {
        // 골드 숫자가 촤르륵 올라가는 느낌
        shownGold = Mathf.MoveTowards(shownGold, state.Gold, Mathf.Max(30f, (state.Gold - shownGold) * 10f) * Time.deltaTime);
        SetText(goldText, Mathf.RoundToInt(shownGold).ToString("N0"));
        SetText(crystalText, state.Crystal.ToString("N0"));
        SetText(levelText, state.Level.ToString());
        SetText(flockText, $"{Game.I.Farm.Flock.Count}/{Game.I.Config.maxSheep}");
        expBar.Set(state.Exp / (float)state.ExpToNext);

        goldPop = Pop(GoldIcon, goldPop);
        crystalPop = Pop(CrystalIcon, crystalPop);

        UpdateQuest();

        if (toastTime > 0f)
        {
            toastTime -= Time.deltaTime;
            float alpha = Mathf.Clamp01(toastTime * 3f);
            var color = Art.Outline; color.a = alpha * 0.92f;
            toastPanel.color = color;
            toastText.color = new Color(1f, 1f, 1f, alpha);
            float enter = Mathf.Clamp01((2f - toastTime) * 6f);
            toastPanel.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, Ease.OutBack(enter));
            if (toastTime <= 0f) toastPanel.gameObject.SetActive(false);
        }
    }

    void UpdateQuest()
    {
        var q = state.Quest;
        SetText(questText, q.Title);
        SetText(questSub, q.Done ? "보상 받기!" : $"{q.Progress}/{q.Target}");
        questBar.Set(q.Progress / (float)q.Target);
        var icon = QuestIcon.GetComponent<Image>();
        icon.sprite = Art.Get(q.Icon);

        if (q.Done)
        {
            float pulse = (Mathf.Sin(Time.time * 7f) + 1f) / 2f;
            questPanel.color = Color.Lerp(QuestDone, new Color(0.85f, 1f, 0.75f), pulse);
            quest.localScale = Vector3.one * (1f + 0.015f * pulse);
        }
        else
        {
            questPanel.color = QuestIdle;
            quest.localScale = Vector3.one;
        }
    }

    static float Pop(RectTransform rt, float pop)
    {
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 5f);
        rt.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(pop * Mathf.PI));
        return pop;
    }

    static void SetText(Text text, string value)
    {
        if (text.text != value) text.text = value;
    }
}
