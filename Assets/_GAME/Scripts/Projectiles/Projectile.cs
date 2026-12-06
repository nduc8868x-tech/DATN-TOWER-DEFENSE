using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class Projectile : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float lifetime = 5f;
    [SerializeField, Min(0f)] private float hitRadius = 0.05f;
    [SerializeField, Min(0.01f)] private float gravity = 9.81f;
    [SerializeField, Min(0.01f)] private float minimumArcHeight = 0.8f;
    private ShotContext context;
    private CombatResolver resolver;
    private bool initialized, consumed;
    private Vector3 launchPosition, impactPosition;
    private Vector2 launchVelocity, gravityAcceleration;
    private float flightDuration, flightElapsed;
    public float Lifetime => lifetime;
    public float RemainingLifetime { get; protected set; }
    public virtual int SessionId => context.SessionId;
    public int HitRequests { get; protected set; }
    public virtual ShotContext Context => context;
    protected virtual bool UsesBallisticTrajectory => true;
    protected virtual float SpriteForwardOffsetDegrees => 0f;

    public virtual bool TryValidate(out string error)
    {
        error = !gameObject.activeSelf || !enabled || !Positive(lifetime) ||
            !Positive(gravity) || !Positive(minimumArcHeight) ||
            hitRadius < 0f || float.IsNaN(hitRadius) || float.IsInfinity(hitRadius) ||
            GetComponent<SpriteRenderer>().sprite == null
            ? $"{name}: projectile requires an active component, sprite, positive finite lifetime/gravity/arc height, and a finite non-negative hit radius." : string.Empty;
        return error.Length == 0;
    }
    private static bool Positive(float value) => value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);

    public virtual bool Initialize(ShotContext shot, CombatResolver combatResolver)
    {
        if (initialized || consumed || !Application.isPlaying || !TryValidate(out _) ||
            combatResolver == null || shot.SessionId != combatResolver.SessionId ||
            !shot.Target.IsAlive || shot.Target.Identity.SessionId != shot.SessionId ||
            shot.Damage <= 0 || !Positive(shot.Speed) || !Positive(shot.Lifetime)) return false;
        context = shot; resolver = combatResolver;
        RemainingLifetime = shot.Lifetime;
        if (UsesBallisticTrajectory) PrepareBallisticTrajectory(shot);
        else FaceTarget(shot.Target.Position);
        initialized = true;
        resolver.RegisterProjectile(this);
        return true;
    }

    protected virtual void Update()
    {
        if (!initialized || consumed) return;
        if (resolver == null || resolver.SessionId != context.SessionId ||
            !context.Target.IsAlive || context.Target.Identity.SessionId != context.SessionId)
        { Cancel(); return; }
        if (Time.timeScale <= 0f || Time.deltaTime <= 0f) return;

        if (UsesBallisticTrajectory)
        {
            UpdateBallisticFlight(Time.deltaTime);
            return;
        }

        RemainingLifetime -= Time.deltaTime;
        if (RemainingLifetime <= 0f) { Cancel(); return; }
        Vector3 destination = context.Target.Position;
        destination.z = transform.position.z; // Sorting depth must not change flight or hit distance.
        Vector3 direction = destination - transform.position;
        FaceTarget(destination);
        float step = context.Speed * Time.deltaTime;
        if (direction.sqrMagnitude <= Mathf.Max(step, hitRadius) * Mathf.Max(step, hitRadius))
        {
            ResolveHit(destination);
            return;
        }
        transform.position = Vector3.MoveTowards(transform.position, destination, step);
    }

    private void PrepareBallisticTrajectory(ShotContext shot)
    {
        launchPosition = transform.position;
        gravityAcceleration = Vector2.down * gravity;

        // Aim at where the enemy will be when the arrow arrives, following its actual spline
        // instead of extrapolating a straight line through a bend.
        var movement = shot.Target.Target.GetComponent<EnemyMovement>();
        impactPosition = shot.Target.Position;
        for (int i = 0; i < 3; i++)
        {
            impactPosition.z = launchPosition.z;
            float estimate = CalculateFlightDuration(shot, impactPosition);
            if (movement != null) impactPosition = movement.PredictPosition(estimate);
        }
        impactPosition.z = launchPosition.z; // Keep render sorting separate from the 2D flight plane.

        Vector2 displacement = (Vector2)(impactPosition - launchPosition);
        flightDuration = CalculateFlightDuration(shot, impactPosition);
        flightElapsed = 0f;

        // Solve v0 from p(t) = p0 + v0*t + 0.5*g*t^2 so the arrow lands at the predicted intercept.
        launchVelocity = (displacement - 0.5f * gravityAcceleration * flightDuration * flightDuration) / flightDuration;
        FaceDirection(launchVelocity);
    }

    private float CalculateFlightDuration(ShotContext shot, Vector3 destination)
    {
        Vector2 displacement = (Vector2)(destination - launchPosition);
        float distance = displacement.magnitude;
        // Pick enough airtime for a visible arc and to ensure the arrow is descending at impact,
        // even when the target sits noticeably higher or lower on screen.
        float arcHeight = Mathf.Max(minimumArcHeight, Mathf.Abs(displacement.y) * 0.3f + 0.1f);
        float arcDuration = Mathf.Sqrt(8f * arcHeight / gravity);
        return Mathf.Min(shot.Lifetime, Mathf.Max(distance / shot.Speed, arcDuration));
    }

    private void UpdateBallisticFlight(float deltaTime)
    {
        float flightStep = Mathf.Min(deltaTime, RemainingLifetime);
        flightElapsed += flightStep;
        RemainingLifetime -= deltaTime;

        if (flightElapsed >= flightDuration)
        {
            ResolveHit(impactPosition);
            return;
        }

        Vector2 position = (Vector2)launchPosition + launchVelocity * flightElapsed
            + 0.5f * gravityAcceleration * flightElapsed * flightElapsed;
        Vector2 velocity = launchVelocity + gravityAcceleration * flightElapsed;
        transform.position = new Vector3(position.x, position.y, launchPosition.z);
        FaceDirection(velocity);

        if (RemainingLifetime <= 0f) Cancel();
    }

    private void ResolveHit(Vector3 destination)
    {
        consumed = true; // Guard before enqueue; only this path can send a hit.
        transform.position = destination;
        HitRequests++;
        resolver.RequestHit(new HitRequest(context.Target.Target, context.Target.Identity, context.Damage));
        try { OnHit(context, resolver); }
        finally { Retire(); }
    }

    private void FaceTarget(Vector3 destination)
    {
        Vector2 direction = (Vector2)(destination - transform.position);
        FaceDirection(direction);
    }

    private void FaceDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.000001f)
            transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + SpriteForwardOffsetDegrees);
    }

    protected virtual void OnHit(ShotContext shot, CombatResolver combatResolver) { }

    public virtual void Cancel() { consumed = true; Retire(); }
    private void Retire()
    {
        if (resolver != null) resolver.UnregisterProjectile(this);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
    protected virtual void OnDisable()
    {
        consumed = true;
        if (resolver != null) resolver.UnregisterProjectile(this);
    }
}
