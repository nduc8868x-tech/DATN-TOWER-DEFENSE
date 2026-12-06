public readonly struct HitRequest
{
    public Enemy Target { get; }
    public EnemyIdentity Identity { get; }
    public int RawDamage { get; }
    public bool HasAreaConstraint {get;}
    public UnityEngine.Vector3 ImpactPosition {get;}
    public float ImpactRadius {get;}
    public bool IsInsideImpactArea => !HasAreaConstraint || (Target!=null && ((UnityEngine.Vector2)(Target.transform.position-ImpactPosition)).sqrMagnitude<=ImpactRadius*ImpactRadius);

    public HitRequest(
        Enemy target,
        EnemyIdentity identity,
        int rawDamage)
    {
        HasAreaConstraint=false; ImpactPosition=default; ImpactRadius=0;
        Target = target;
        Identity = identity;
        RawDamage = rawDamage;
    }
    public HitRequest(Enemy target,EnemyIdentity identity,int rawDamage,UnityEngine.Vector3 impactPosition,float impactRadius):this(target,identity,rawDamage)
    { HasAreaConstraint=true;ImpactPosition=impactPosition;ImpactRadius=UnityEngine.Mathf.Max(0,impactRadius); }
}