using System;
using UnityEngine;

/// 게임 밸런스 수치 모음.
/// Unity의 Project 창에서 Assets/Resources/GameConfig 를 클릭하면 Inspector에서 숫자를 바꿀 수 있습니다.
[CreateAssetMenu(menuName = "솜사탕 양 목장/게임 설정", fileName = "GameConfig")]
public class GameConfig : ScriptableObject
{
    [Header("작물 목록 (씨앗 선택창에 이 순서대로 나옵니다)")]
    public CropData[] crops =
    {
        new CropData("딸기", "crop_strawberry", 5f, 50f, 1),
        new CropData("바닐라꽃", "crop_vanilla", 10f, 80f, 2),
        new CropData("초코콩", "crop_choco", 20f, 130f, 3),
        new CropData("소다베리", "crop_soda", 30f, 180f, 4),
    };

    [Header("건설 목록 (건설창에 이 순서대로 나옵니다)")]
    public BuildData[] buildings =
    {
        new BuildData("경작지", "field_soil", BuildCategory.Plot, 50, true),
        new BuildData("헛간", "barn", BuildCategory.Structure, 500, false),
        new BuildData("가판대", "stall", BuildCategory.Structure, 300, false),
    };

    [Header("밭")]
    [Tooltip("켜면 수확한 뒤 같은 작물이 자동으로 다시 심어집니다. 끄면 매번 빈 밭이 되어 직접 심어야 합니다")]
    public bool autoReplant = true;
    [Tooltip("처음 시작할 때 가진 골드 (지금은 테스트용으로 넉넉하게)")]
    public int startGold = 10000;

    [Header("양")]
    [Tooltip("뽑기에서 나오는 양의 종류. 첫 번째 양은 처음부터 목장에 있습니다")]
    public SheepKind[] sheepKinds =
    {
        new SheepKind("우유 양", "sheep_icon", Color.white),
        new SheepKind("초코 양", "sheep_icon_choco", new Color(0.72f, 0.54f, 0.45f)),
    };
    [Tooltip("목장에서 키울 수 있는 최대 마릿수")]
    public int maxSheep = 5;
    [Tooltip("양 뽑기 1회 가격")]
    public int gachaPrice = 500;
    [Tooltip("양이 걸어 다니는 속도")]
    public float sheepSpeed = 0.9f;
    [Tooltip("먹은 직후 몸이 부푸는 배율")]
    public float eatPuffScale = 1.2f;

    [Header("솜사탕 털 → 동전")]
    [Tooltip("양이 한 번 털 때 튀어나오는 솜사탕(동전) 개수")]
    public int puffsPerShake = 6;
    [Tooltip("동전 하나의 골드")]
    public int goldPerPuff = 5;

    [Header("성장")]
    [Tooltip("밭 한 칸 수확 시 경험치")]
    public int expPerHarvest = 2;
    [Tooltip("레벨업에 필요한 경험치 = 이 값 × 현재 레벨")]
    public int expPerLevel = 20;

    [Header("가이드 퀘스트 (한 바퀴 돌 때마다 목표가 조금씩 늘어남)")]
    [Tooltip("첫 퀘스트에서 설치할 경작지 수")]
    public int questBuild = 3;
    public int questHarvest = 3;
    public int questFeed = 2;
    public int questGold = 100;
    [Tooltip("퀘스트 완료 보상 골드")]
    public int questRewardGold = 50;
    [Tooltip("퀘스트 완료 보상 경험치")]
    public int questRewardExp = 10;
    [Tooltip("'골드 모으기' 퀘스트를 깼을 때 주는 설탕 결정")]
    public int questRewardCrystal = 1;

    [Header("별사탕 열기구")]
    [Tooltip("열기구가 다시 나타나기까지 최소 시간(초)")]
    public float balloonMinInterval = 20f;
    [Tooltip("열기구가 다시 나타나기까지 최대 시간(초)")]
    public float balloonMaxInterval = 30f;
    [Tooltip("열기구가 화면을 가로지르는 시간(초)")]
    public float balloonCrossSeconds = 10f;
    [Tooltip("열기구를 터치했을 때 받는 골드")]
    public int balloonGold = 50;
}

public enum BuildCategory { Plot, Structure }

[Serializable]
public class BuildData
{
    [Tooltip("화면에 보이는 이름")]
    public string name;
    [Tooltip("Assets/Resources/Art 폴더의 그림 파일 이름")]
    public string sprite;
    [Tooltip("Plot: 경작지 탭 / Structure: 구조물 탭")]
    public BuildCategory category;
    public int price;
    [Tooltip("끄면 '준비 중'으로 표시되고 지을 수 없습니다 (구조물 설치는 아직 만들지 않음)")]
    public bool available;

    public BuildData() { }

    public BuildData(string name, string sprite, BuildCategory category, int price, bool available)
    {
        this.name = name;
        this.sprite = sprite;
        this.category = category;
        this.price = price;
        this.available = available;
    }
}

[Serializable]
public class SheepKind
{
    [Tooltip("화면에 보이는 이름")]
    public string name;
    [Tooltip("뽑기 화면에 보이는 그림 파일 이름")]
    public string icon;
    [Tooltip("목장에 있는 양의 털 색")]
    public Color woolColor = Color.white;

    public SheepKind() { }

    public SheepKind(string name, string icon, Color woolColor)
    {
        this.name = name;
        this.icon = icon;
        this.woolColor = woolColor;
    }
}

[Serializable]
public class CropData
{
    [Tooltip("화면에 보이는 이름")]
    public string name;
    [Tooltip("Assets/Resources/Art 폴더의 그림 파일 이름")]
    public string sprite;
    [Tooltip("다 자라는 데 걸리는 시간(초)")]
    public float growSeconds;
    [Tooltip("밭 한 칸을 수확했을 때 양의 배고픔 게이지가 차는 양 (100이면 배부름)")]
    public float food;
    [Tooltip("이 작물을 심을 수 있게 되는 레벨")]
    public int unlockLevel;

    public CropData() { }

    public CropData(string name, string sprite, float growSeconds, float food, int unlockLevel)
    {
        this.name = name;
        this.sprite = sprite;
        this.growSeconds = growSeconds;
        this.food = food;
        this.unlockLevel = unlockLevel;
    }

    /// "45초", "3분 20초"
    public static string TimeText(float seconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
        if (total < 60) return $"{total}초";
        return total % 60 == 0 ? $"{total / 60}분" : $"{total / 60}분 {total % 60}초";
    }
}
