using UnityEngine;

[DisallowMultipleComponent]
public sealed class AlliedSoldier : MonoBehaviour
{
    public Sprite[] idleFrames,walkFrames,attackFrames,deathFrames;
    public enum Motion { Idle, Walking, Attacking, Dying }
    public Motion CurrentMotion {get;private set;}
    private void SetMotion(Motion value){if(CurrentMotion!=value){CurrentMotion=value;animationTime=0;}}
    public float framesPerSecond=10f;
    private BarracksCombat owner;
    private EnemyHandle target;
    private EnemyMelee melee;
    private SpriteRenderer visual;
    private SpriteRenderer bar;
    private int slot,hp,maxHP,damage;
    private float attackInterval,remaining,animationTime,deathTime;
    private bool dead;
    public bool IsAlive=>!dead && hp>0;
    public int Health=>hp;
    public void Initialize(BarracksCombat source,int index,int maximum,int power,float interval)
    {
        owner=source;slot=index;hp=maxHP=maximum;damage=power;attackInterval=interval;
        visual=GetComponentInChildren<SpriteRenderer>();
        var barObject=new GameObject("Soldier HP");barObject.transform.SetParent(transform,false);
        barObject.transform.localPosition=new Vector3(0,.55f,0);bar=barObject.AddComponent<SpriteRenderer>();
        bar.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),new Vector2(0,.5f),Texture2D.whiteTexture.width);
        bar.color=new Color(.2f,1,.4f);bar.sortingOrder=45;
        RefreshBar();
    }
    internal void Rebind(BarracksCombat source) { owner = source; }
    public void Upgrade(int maximum,int power,float interval)
    {hp=Mathf.Max(1,Mathf.CeilToInt(hp/(float)maxHP*maximum));maxHP=maximum;damage=power;attackInterval=interval;RefreshBar();}
    private void RefreshBar(){if(bar!=null)bar.transform.localScale=new Vector3(.5f*hp/Mathf.Max(1f,maxHP),.045f,1);}
    private void Update()
    {
        if(Time.deltaTime<=0 || owner==null)return;
        if(dead){SetMotion(Motion.Dying);deathTime+=Time.deltaTime;Animate(deathFrames,deathTime,false);if(deathTime>1f)Destroy(gameObject);return;}
        if(!owner.CanFight)return;
        animationTime+=Time.deltaTime;
        if(!target.IsAlive || Vector2.Distance(target.Position,owner.RallyPosition)>owner.EngagementRange+.2f)Disengage();
        if(!target.IsAlive)
        {
            var candidate=owner.FindTarget();
            if(candidate.IsAlive)
            {
                var fighter=candidate.Target.GetComponent<EnemyMelee>();
                if(fighter!=null && fighter.TryEngage(this)){target=candidate;melee=fighter;remaining=attackInterval;}
            }
        }
        Vector3 destination=target.IsAlive?target.Position+Vector3.left*.25f:owner.SlotPosition(slot);
        float distance=Vector2.Distance(transform.position,destination);
        transform.position=Vector3.MoveTowards(transform.position,destination,2.8f*Time.deltaTime);
        if(visual!=null && Mathf.Abs(destination.x-transform.position.x)>.01f)visual.flipX=destination.x<transform.position.x;
        bool striking=target.IsAlive&&distance<.35f;
        SetMotion(striking?Motion.Attacking:distance>.08f?Motion.Walking:Motion.Idle);
        if(CurrentMotion==Motion.Idle)
        {var idle=idleFrames!=null&&idleFrames.Length>0?idleFrames:walkFrames;Animate(idle,0,false);}
        else Animate(CurrentMotion==Motion.Walking?walkFrames:attackFrames,animationTime,true);
        if(target.IsAlive && distance<.35f)
        {
            remaining-=Time.deltaTime;
            if(remaining<=0){remaining=attackInterval;target.Target.RequestHit(damage);}
        }
    }
    private void Animate(Sprite[] frames,float time,bool loop)
    {if(visual==null || frames==null || frames.Length==0)return;int n=(int)(time*framesPerSecond);visual.sprite=frames[loop?n%frames.Length:Mathf.Min(n,frames.Length-1)];}
    public void TakeDamage(int value)
    {
        if(!IsAlive || owner==null || !owner.CanFight || value<=0)return;
        hp=Mathf.Max(0,hp-value);RefreshBar();
        if(hp!=0)return;
        dead=true;Disengage();owner.SoldierDied(slot,this);if(bar!=null)bar.enabled=false;
    }
    public void Disengage(){SetMotion(Motion.Idle);remaining=attackInterval;var previous=melee;melee=null;target=default;if(previous!=null)previous.Release(this);}
    private void OnDisable()=>Disengage();
    private void OnDestroy(){if(bar!=null && bar.sprite!=null)Destroy(bar.sprite);}
}
