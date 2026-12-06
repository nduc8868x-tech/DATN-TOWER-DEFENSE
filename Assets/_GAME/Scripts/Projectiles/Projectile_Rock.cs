using UnityEngine;

[DisallowMultipleComponent]
public sealed class Projectile_Rock : Projectile
{
    [SerializeField,Min(.1f)] float arcHeight=2.25f;
    [SerializeField] Sprite dust;
    [SerializeField] Sprite[] fragments;
    [SerializeField] Sprite[] impactFrames;
    [SerializeField,Min(.01f)] float impactFrameDuration=.09f;
    RockShotContext shot;CombatResolver combat;BallisticFlight flight;GroundShadow shadow;
    float elapsed;bool launched,rockConsumed;
    public RockShotContext RockContext=>shot;
    public override int SessionId=>shot.SessionId;
    public int ExplosionCount {get;private set;}
    public bool Consumed=>rockConsumed;
    public Vector3 GroundPosition=>flight.GroundPosition(elapsed);
    public float FlightHeight=>flight.Height(elapsed);
    public float FlightDuration=>flight.Duration;
    public event System.Action<RockShotContext> DebugExploded;
    public bool Initialize(RockShotContext snapshot,CombatResolver resolver)
    {
        if(launched||rockConsumed||!Application.isPlaying||!TryValidate(out _)||resolver==null||snapshot.SessionId<=0||snapshot.SessionId!=resolver.SessionId||snapshot.Damage<=0||!Positive(snapshot.Radius)||!Positive(snapshot.Speed)||!Positive(snapshot.Lifetime)||!Finite(snapshot.ImpactPosition.x)||!Finite(snapshot.ImpactPosition.y)||!Finite(snapshot.ImpactPosition.z))return false;
        shot=snapshot;combat=resolver;RemainingLifetime=snapshot.Lifetime;launched=true;
        Vector3 ground=snapshot.HasGroundOrigin?snapshot.GroundOrigin:transform.position;
        float duration=Mathf.Max(.04f,Vector2.Distance(transform.position,shot.ImpactPosition)/shot.Speed);
        flight=new BallisticFlight(transform.position,ground,shot.ImpactPosition,duration,arcHeight);
        var sr=GetComponent<SpriteRenderer>();shadow=new GroundShadow(transform,sr,.38f,.13f);
        shadow.Place(GroundPosition,FlightHeight);combat.RegisterProjectile(this);return true;
    }
    public override bool Initialize(ShotContext snapshot,CombatResolver resolver)=>false;
    protected override void Update()
    {
        if(!launched||rockConsumed)return;
        if(combat==null||combat.SessionId!=SessionId){Cancel();return;}
        float dt=Time.deltaTime;if(Time.timeScale<=0||dt<=0)return;
        elapsed=Mathf.Min(flight.Duration,elapsed+Mathf.Min(dt,RemainingLifetime));RemainingLifetime=Mathf.Max(0,RemainingLifetime-dt);
        transform.position=flight.Position(elapsed);shadow.Place(GroundPosition,FlightHeight);
        if(elapsed>=flight.Duration){transform.position=shot.ImpactPosition;Explode();return;}
        if(RemainingLifetime<=0)Cancel();
    }
    void Explode()
    {
        if(rockConsumed||combat==null||combat.SessionId!=SessionId)return;
        rockConsumed=true;ExplosionCount++;shadow?.Hide();
        var sr=GetComponent<SpriteRenderer>();sr.enabled=false;
        try
        {
            RockImpactEffect.Spawn(combat,shot.ImpactPosition,sr,dust,fragments,impactFrames,impactFrameDuration,shot.Radius);
            var alive=new System.Collections.Generic.List<EnemyHandle>();var hit=new System.Collections.Generic.HashSet<EnemyIdentity>();combat.Registry.CopyAliveTo(alive);
            foreach(var enemy in alive)
                if(enemy.IsAlive&&enemy.Identity.SessionId==SessionId&&((Vector2)(enemy.Position-shot.ImpactPosition)).sqrMagnitude<=shot.Radius*shot.Radius&&hit.Add(enemy.Identity))
                    combat.RequestHit(new HitRequest(enemy.Target,enemy.Identity,shot.Damage,shot.ImpactPosition,shot.Radius));
            DebugExploded?.Invoke(shot);
        }
        finally {RetireRock();}
    }
    public override void Cancel(){if(rockConsumed)return;rockConsumed=true;shadow?.Hide();RetireRock();}
    void RetireRock(){if(combat!=null)combat.UnregisterProjectile(this);gameObject.SetActive(false);Destroy(gameObject);}
    protected override void OnDisable(){rockConsumed=true;if(combat!=null)combat.UnregisterProjectile(this);}
    void OnDrawGizmos()
    {
        if(!launched||rockConsumed)return;Gizmos.color=Color.yellow;var previous=shot.ImpactPosition+Vector3.right*shot.Radius;
        for(int i=1;i<=96;i++){float angle=i*Mathf.PI*2/96;var point=shot.ImpactPosition+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*shot.Radius;Gizmos.DrawLine(previous,point);previous=point;}
    }
    static bool Positive(float v)=>v>0&&Finite(v);
    static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
}
