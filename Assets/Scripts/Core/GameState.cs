using System;

/// 골드·결정·경험치 같은 "숫자"만 담당합니다. 화면 연출은 전혀 모릅니다.
public class GameState
{
    public int Gold { get; private set; }
    public int Crystal { get; private set; }
    public int Level { get; private set; } = 1;
    public int Exp { get; private set; }
    public int ExpToNext => Math.Max(1, config.expPerLevel * Level);
    public QuestTracker Quest { get; }

    public event Action<int> LeveledUp;

    readonly GameConfig config;

    public GameState(GameConfig config)
    {
        this.config = config;
        Quest = new QuestTracker(config);
    }

    public void AddGold(int amount)
    {
        Gold += amount;
        Quest.Report(QuestKind.Gold, amount);
    }

    public void AddCrystal(int amount) => Crystal += amount;

    public void AddExp(int amount)
    {
        Exp += amount;
        while (Exp >= ExpToNext)
        {
            Exp -= ExpToNext;
            Level++;
            LeveledUp?.Invoke(Level);
        }
    }
}

public enum QuestKind { Harvest, Feed, Gold }

/// 항상 1개의 목표만 보여 주는 가이드 퀘스트. 수확 → 급여 → 골드 순서로 무한 반복합니다.
public class QuestTracker
{
    public QuestKind Kind { get; private set; } = QuestKind.Harvest;
    public int Progress { get; private set; }
    public int Loop { get; private set; }
    public bool Done => Progress >= Target;

    readonly GameConfig config;

    public QuestTracker(GameConfig config) { this.config = config; }

    public int Target
    {
        get
        {
            // 한 바퀴 돌 때마다 목표가 기본값만큼 늘어나되, 5배에서 멈춤
            int step = Math.Min(Loop + 1, 5);
            switch (Kind)
            {
                case QuestKind.Harvest: return Math.Max(1, config.questHarvest * step);
                case QuestKind.Feed: return Math.Max(1, config.questFeed * step);
                default: return Math.Max(1, config.questGold * step);
            }
        }
    }

    public string Title
    {
        get
        {
            switch (Kind)
            {
                case QuestKind.Harvest: return $"작물 {Target}회 수확하기";
                case QuestKind.Feed: return $"양에게 밥 {Target}회 주기";
                default: return $"골드 {Target} 모으기";
            }
        }
    }

    public void Report(QuestKind kind, int amount)
    {
        if (kind == Kind) Progress = Math.Min(Target, Progress + amount);
    }

    /// 완료된 퀘스트를 닫고 다음 목표로 넘어갑니다. 완료 전이면 false.
    public bool Advance()
    {
        if (!Done) return false;
        Progress = 0;
        if (Kind == QuestKind.Gold) { Kind = QuestKind.Harvest; Loop++; }
        else Kind++;
        return true;
    }
}
