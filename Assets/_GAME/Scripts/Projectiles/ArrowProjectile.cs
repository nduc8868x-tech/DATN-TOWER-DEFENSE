using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArrowProjectile : Projectile
{
    [SerializeField,Min(.05f)] float arcHeight=.65f;
    [SerializeField,Min(.01f)] float contactRadius=.2f;
    ShotContext shot;CombatResolver combat;BallisticFlight flight;GroundShadow shadow;
    float elapsed;bool launched,retired;
    public Vector3 ImpactPosition=>flight.End;
    public Vector3 GroundPosition=>flight.GroundPosition(elapsed);
    public float FlightHeight=>flight.Height(elapsed);
    public override int SessionId=>shot.SessionId;
    public override ShotContext Context=>shot;
    public override bool Initialize(ShotContext snapshot,CombatResolver resolver)
    {
        if(launched||retired||!Application.isPlaying||!TryValidate(out _)||resolver==null||snapshot.SessionId<=0||snapshot.SessionId!=resolver.SessionId||!snapshot.Target.IsAlive||snapshot.Target.Identity.SessionId!=snapshot.SessionId||snapshot.Damage<=0||!Positive(snapshot.Speed)||!Positive(snapshot.Lifetime))return false;
        shot=snapshot;combat=resolver;
        var end=BallisticFlight.Aim(snapshot.Target,transform.position,snapshot.Speed,out float duration);
        var ground=snapshot.HasGroundOrigin?snapshot.GroundOrigin:transform.position;
        flight=new BallisticFlight(transform.position,ground,end,duration,arcHeight);
        RemainingLifetime=snapshot.Lifetime;launched=true;elapsed=0;
        var sr=GetComponent<SpriteRenderer>();shadow=new GroundShadow(transform,sr,.28f,.09f,.24f);
        FaceFlight();shadow.Place(GroundPosition,FlightHeight);combat.RegisterProjectile(this);return true;
    }
    protected override void Update()
    {
        if(!launched||retired)return;
        if(combat==null||combat.SessionId!=SessionId){Cancel();return;}
        float dt=Time.deltaTime;if(dt<=0||Time.timeScale<=0)return;
        elapsed=Mathf.Min(flight.Duration,elapsed+Mathf.Min(dt,RemainingLifetime));RemainingLifetime=Mathf.Max(0,RemainingLifetime-dt);
        transform.position=flight.Position(elapsed);FaceFlight();shadow.Place(GroundPosition,FlightHeight);
        if(elapsed>=flight.Duration)
        {
            // The arrow can miss a target that changed speed/died after launch. No remote or homing hit.
            if(shot.Target.IsAlive&&shot.Target.Identity.SessionId==SessionId&&((Vector2)(shot.Target.Position-flight.End)).sqrMagnitude<=contactRadius*contactRadius)
            {HitRequests++;combat.RequestHit(new HitRequest(shot.Target.Target,shot.Target.Identity,shot.Damage,flight.End,contactRadius));}
            Cancel();return;
        }
        if(RemainingLifetime<=0)Cancel();
    }
    static bool Positive(float value)=>value>0&&!float.IsNaN(value)&&!float.IsInfinity(value);
    void FaceFlight(){var v=flight.Velocity(elapsed);if(((Vector2)v).sqrMagnitude>.000001f)transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);}
    public override void Cancel()
    {
        if(retired)return;retired=true;shadow?.Hide();if(combat!=null)combat.UnregisterProjectile(this);gameObject.SetActive(false);Destroy(gameObject);
    }
    protected override void OnDisable(){retired=true;if(combat!=null)combat.UnregisterProjectile(this);}
}
