using UnityEngine;

[CreateAssetMenu(menuName="Tower Defense/Level Rules")]
public sealed class LevelRules : ScriptableObject
{
    public bool useWaveUnlocks = true;
    public int upgradeWave = 3;
    public string[] pointIds = { "P1", "P2", "P3", "P4" };
    public int[] pointUnlockWaves = { 1, 2, 4, 5 };
    public string[] towerIds = { "arrow", "rock", "magic", "barracks" };
    public int[] towerUnlockWaves = { 1, 2, 4, 5 };
    [TextArea] public string[] preparationMessages;
    public bool PointAvailable(string id, int wave)
    {
        for(int i=0;i<pointIds.Length;i++) if(pointIds[i]==id)
            return !useWaveUnlocks || (i<pointUnlockWaves.Length && wave>=pointUnlockWaves[i]);
        return false;
    }
    public bool TowerAvailable(string id,int wave)
    {
        for(int i=0;i<towerIds.Length;i++) if(towerIds[i]==id)
            return !useWaveUnlocks || (i<towerUnlockWaves.Length && wave>=towerUnlockWaves[i]);
        return false;
    }
}
