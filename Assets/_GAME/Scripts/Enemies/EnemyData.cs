using UnityEngine;

[CreateAssetMenu(
    fileName = "EnemyData_Normal",
    menuName = "Tower Defense/Enemy Data"
)]
public class EnemyData : ScriptableObject
{
    [Header("Thông tin")]
    public string enemyId = "normal";
    public GameObject prefab;

    [Header("Chỉ số chiến đấu")]
    [Min(1)]
    public int maxHP = 60;

    [Min(0.01f)]
    public float speed = 1.2f;

    [Range(0f, 1f)]
    public float armor = 0f;
    public bool floorDamageAfterArmor;
    public bool defeatOnEscape;

    [Header("Thưởng và sát thương căn cứ")]
    [Min(0)]
    public int bounty = 8;
    [Tooltip("Optional bounty for the first waves; later waves use Bounty. Captured on spawn.")]
    public int[] openingWaveBounties = new int[0];
    public int GetBountyForWave(int waveId)
    {
        int index = waveId - 1;
        return openingWaveBounties != null && index >= 0 && index < openingWaveBounties.Length
            ? Mathf.Max(0, openingWaveBounties[index]) : Mathf.Max(0, bounty);
    }

    [Min(1)]
    public int leakDamage = 1;
}