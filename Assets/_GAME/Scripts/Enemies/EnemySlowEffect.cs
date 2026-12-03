using UnityEngine;
using UnityEngine.Splines;

public sealed class EnemySlowEffect : MonoBehaviour
{
    private struct Slow
    {
        public float Fraction;
        public float Remaining;
    }

    private readonly System.Collections.Generic.List<Slow> active = new System.Collections.Generic.List<Slow>();
    private SplineAnimate movement;
    private Enemy enemy;
    private float baseSpeed;
    private float speedMultiplier=1f;
    public float SpeedMultiplier => speedMultiplier;
    public float BaseSpeed => baseSpeed;
    public void Initialize(float speed)
    {baseSpeed=speed;speedMultiplier=1f;active.Clear();RefreshSpeed();}
    public void SetSpeedMultiplier(float multiplier)
    {speedMultiplier=Mathf.Max(.01f,multiplier);RefreshSpeed();}

    private void Awake()
    {
        movement = GetComponent<SplineAnimate>();
        enemy = GetComponent<Enemy>();
        if (movement != null) baseSpeed = movement.MaxSpeed;
    }

    public void Apply(float fraction, float duration)
    {
        if (movement == null || enemy == null || !enemy.IsAlive) return;
        active.Add(new Slow { Fraction = Mathf.Clamp(fraction, 0f, 0.95f), Remaining = duration });
        RefreshSpeed();
    }

    private void Update()
    {
        if (enemy == null || !enemy.IsAlive)
        {
            active.Clear();
            RefreshSpeed();
            return;
        }
        if (Time.deltaTime <= 0f) return;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var slow = active[i];
            slow.Remaining -= Time.deltaTime;
            if (slow.Remaining <= 0f) active.RemoveAt(i);
            else active[i] = slow;
        }
        RefreshSpeed();
    }

    private void RefreshSpeed()
    {
        if (movement == null) return;
        float strongest = 0f;
        foreach (var slow in active) strongest = Mathf.Max(strongest, slow.Fraction);
        float desired=baseSpeed*speedMultiplier*(1f-strongest);
        if (Mathf.Approximately(desired, movement.MaxSpeed)) return;
        float progress = movement.NormalizedTime;
        movement.MaxSpeed = desired;
        movement.NormalizedTime = progress;

    }

    private void OnDisable()
    {
        active.Clear();
        speedMultiplier=1f;
        RefreshSpeed();
    }
}
