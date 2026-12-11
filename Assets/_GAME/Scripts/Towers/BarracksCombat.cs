using UnityEngine;
using UnityEngine.Splines;

[DisallowMultipleComponent]
public sealed class BarracksCombat : MonoBehaviour
{
    public AlliedSoldier soldierPrefab;
    public Sprite levelOneSprite,levelTwoSprite;
    public SpriteRenderer body;
    public int level=1;
    public int[] soldierHP={90,130},soldierDamage={8,12};
    public float[] attackInterval={1.1f,1f},respawnSeconds={12,9},engagementRange={1.2f,1.4f};
    private readonly AlliedSoldier[] soldiers=new AlliedSoldier[3];
    private readonly float[] respawn=new float[3];
    private EnemyRegistry registry;
    private Tower tower;
    private TextMesh timerLabel;
    private Vector3 rally;
    [SerializeField,Min(.5f)] private float rallyMoveRange=3.5f;
    public float RallyPlacementRange=>rallyMoveRange;
    public bool TrySetRally(Vector3 position)
    {
        if(!CanFight || float.IsNaN(position.x)||float.IsNaN(position.y)||float.IsInfinity(position.x)||float.IsInfinity(position.y)||((Vector2)(position-transform.position)).sqrMagnitude>rallyMoveRange*rallyMoveRange)return false;
        position.z=transform.position.z;rally=position;foreach(var soldier in soldiers)if(soldier!=null&&soldier.IsAlive)soldier.Disengage();return true;
    }
    private readonly System.Collections.Generic.List<EnemyHandle> candidates=new System.Collections.Generic.List<EnemyHandle>();
    public Vector3 RallyPosition=>rally;
    public float EngagementRange=>engagementRange[level-1];
    public bool CanFight=>tower!=null && tower.IsActive && Time.deltaTime>0;
    public int AliveSoldiers{get{int n=0;foreach(var s in soldiers)if(s!=null&&s.IsAlive)n++;return n;}}
    public float RespawnRemaining(int slot)=>respawn[slot];
    public void Initialize(Tower source,EnemyRegistry enemies,int initialLevel)
    {
        Cleanup();tower=source;registry=enemies;level=initialLevel;ChooseRally();
        var labelObject=new GameObject("Squad Status");labelObject.transform.SetParent(transform,false);
        labelObject.transform.position=transform.position+Vector3.up*.9f;timerLabel=labelObject.AddComponent<TextMesh>();labelObject.AddComponent<GameTypography>().role=GameTypography.Role.Body;
        timerLabel.fontSize=40;timerLabel.characterSize=.05f;timerLabel.anchor=TextAnchor.MiddleCenter;timerLabel.color=new Color(.6f,1,.7f);
        ApplyAppearance();
    }
    private void ChooseRally()
    {
        float best=float.PositiveInfinity;rally=transform.position+Vector3.down;
        foreach(var path in FindObjectsByType<SplineContainer>(FindObjectsSortMode.None))for(int i=0;i<=200;i++)
        {Vector3 p=path.EvaluatePosition(i/200f);float d=((Vector2)(p-transform.position)).sqrMagnitude;if(d<best){best=d;rally=p;}}
        rally.z=transform.position.z;
    }
    public void SetRally(Vector3 position) { rally=position; }
    public Vector3 SlotPosition(int index)=>rally+new Vector3((index-1)*.3f,-.15f,0);
    public EnemyHandle FindTarget()
    {
        registry.CopyAliveTo(candidates);EnemyHandle best=default;float distance=float.PositiveInfinity;
        foreach(var e in candidates)
        {var f=e.IsAlive?e.Target.GetComponent<EnemyMelee>():null;if(f==null || !f.Available)continue;float d=Vector2.Distance(e.Position,rally);if(d<=EngagementRange&&d<distance){distance=d;best=e;}}
        return best;
    }
    public void ApplyLevel(int next)
    {
        level=next;ApplyAppearance();
        for(int i=0;i<3;i++)if(soldiers[i]!=null&&soldiers[i].IsAlive)soldiers[i].Upgrade(soldierHP[level-1],soldierDamage[level-1],attackInterval[level-1]);
        // Pending slots retain their elapsed progress; an upgrade never revives a dead soldier immediately.
    }
    private void ApplyAppearance(){if(body!=null && (tower==null || !tower.Data.HasLevelPrefab(level)))body.sprite=level==1?levelOneSprite:levelTwoSprite;}
    private void Update()
    {
        if(!CanFight)return;
        string status="";
        for(int i=0;i<level+1;i++)
        {
            if(soldiers[i]!=null&&soldiers[i].IsAlive)continue;
            respawn[i]=Mathf.Max(0,respawn[i]-Time.deltaTime);
            if(respawn[i]<=0 && soldierPrefab!=null)
            {var unit=Instantiate(soldierPrefab,SlotPosition(i),Quaternion.identity,transform);unit.transform.localScale=Vector3.one;unit.Initialize(this,i,soldierHP[level-1],soldierDamage[level-1],attackInterval[level-1]);soldiers[i]=unit;}
            else status+=(i+1)+":"+Mathf.CeilToInt(respawn[i])+"s ";
        }
        if(timerLabel!=null)timerLabel.text=status.Length>0?status:AliveSoldiers+" / "+(level+1);
    }
    public void SoldierDied(int index,AlliedSoldier unit)
    {if(soldiers[index]!=unit)return;soldiers[index]=null;respawn[index]=respawnSeconds[level-1];}
    internal void TransferSquadTo(BarracksCombat next)
    {
        next.rally = rally;
        foreach (var unit in GetComponentsInChildren<AlliedSoldier>(true))
        { unit.transform.SetParent(next.transform, true); unit.Rebind(next); }
        for (int i = 0; i < soldiers.Length; i++)
        {
            next.soldiers[i] = soldiers[i];
            next.respawn[i] = respawn[i];
            soldiers[i] = null;
        }
        next.ApplyLevel(next.level);
    }

    public void Cleanup()
    {
        foreach(var soldier in GetComponentsInChildren<AlliedSoldier>(true))if(soldier!=null){soldier.gameObject.SetActive(false);Destroy(soldier.gameObject);}
        for(int i=0;i<3;i++){soldiers[i]=null;respawn[i]=0;}
        if(timerLabel!=null)Destroy(timerLabel.gameObject);
    }
    private void OnDisable()=>Cleanup();
}
