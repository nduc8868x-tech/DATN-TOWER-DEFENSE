using UnityEngine;

// Value-only launch snapshot. Intentionally no EnemyHandle or mutable TowerData reference.
public readonly struct RockShotContext
{
    public readonly Vector3 ImpactPosition;
    public readonly int SessionId, Damage;
    public readonly float Radius, Speed, Lifetime;
    public readonly UnityEngine.Vector3 GroundOrigin;
    public readonly bool HasGroundOrigin;
    public RockShotContext(Vector3 impactPosition, int sessionId, int damage, float radius, float speed, float lifetime)
    {
        GroundOrigin=default; HasGroundOrigin=false;
        ImpactPosition = impactPosition; SessionId = sessionId; Damage = damage;
        Radius = radius; Speed = speed; Lifetime = lifetime;
    }
    public RockShotContext(Vector3 impactPosition,int sessionId,int damage,float radius,float speed,float lifetime,Vector3 groundOrigin):this(impactPosition,sessionId,damage,radius,speed,lifetime)
    { GroundOrigin=groundOrigin;HasGroundOrigin=true; }
}
