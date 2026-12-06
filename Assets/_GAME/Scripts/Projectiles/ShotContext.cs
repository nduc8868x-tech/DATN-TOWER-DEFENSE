public readonly struct ShotContext
{
    public readonly EnemyHandle Target;
    public readonly int SessionId, Damage;
    public readonly float Speed, Lifetime;
    public readonly UnityEngine.Vector3 GroundOrigin;
    public readonly bool HasGroundOrigin;
    public ShotContext(EnemyHandle target, int sessionId, int damage, float speed, float lifetime)
    {
        GroundOrigin=default; HasGroundOrigin=false;
        Target = target; SessionId = sessionId; Damage = damage; Speed = speed; Lifetime = lifetime;
    }
    public ShotContext(EnemyHandle target,int sessionId,int damage,float speed,float lifetime,UnityEngine.Vector3 groundOrigin):this(target,sessionId,damage,speed,lifetime)
    { GroundOrigin=groundOrigin;HasGroundOrigin=true; }
}
