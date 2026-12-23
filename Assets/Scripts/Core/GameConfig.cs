using UnityEngine;

/// 게임 밸런스 수치 모음.
/// Unity의 Project 창에서 Assets/Resources/GameConfig 를 클릭하면 Inspector에서 숫자를 바꿀 수 있습니다.
[CreateAssetMenu(menuName = "솜사탕 양 목장/게임 설정", fileName = "GameConfig")]
public class GameConfig : ScriptableObject
{
    [Header("밭")]
    [Tooltip("작물이 다 자라는 데 걸리는 시간(초)")]
    public float growSeconds = 5f;

    [Header("양")]
    [Tooltip("밭 한 칸을 수확했을 때 양의 배고픔 게이지가 차는 양 (100이면 배부름)")]
    public float foodPerField = 50f;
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
