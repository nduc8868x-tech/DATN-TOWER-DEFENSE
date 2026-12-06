using UnityEngine;

public enum EnemyState
{
    Alive,
    Dead,
    Escaped
}

[DisallowMultipleComponent]
public class Enemy : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private EnemyMovement movement;

    [Header("Runtime")]
    [SerializeField] private EnemyState state = EnemyState.Alive;

    [SerializeField, Min(0f)] private float corpseHoldTime = .35f;
    [SerializeField, Min(.1f)] private float corpseFadeTime = .4f;
    private EnemyHealth health;
    private EnemyVisualEffects visualEffects;

    private static readonly int DieTrigger =
        Animator.StringToHash("Die");

    public EnemyState State => state;
    public bool IsAlive => state == EnemyState.Alive;

    public event System.Action<Enemy> Resolved;

    public float Progress => movement != null ? movement.Progress : 0f; 

    private CombatResolver combatResolver;

public EnemyIdentity Identity { get; private set; }

public void BindCombat(CombatResolver resolver, EnemyIdentity identity)
{
    combatResolver = resolver;
    Identity = identity;
    GetComponent<EnemyCombatPresentation>()?.BindCombat(resolver);
}

public void RequestHit(int rawDamage)
{
    if (!IsAlive || rawDamage <= 0)
        return;

    if (combatResolver == null)
    {
        Debug.LogWarning($"{name}: Chưa đăng ký với CombatResolver.", this);
        return;
    }

    combatResolver.RequestHit(new HitRequest(this, Identity, rawDamage));
}

internal void ApplyResolvedHit(int rawDamage)
{
    if (IsAlive && health != null)
        health.TakeDamage(rawDamage);
}

    public void PlayHitEffect()
    {
        if (visualEffects != null) visualEffects.PlayHit();
    }

internal void ApplyResolvedEscape()
{
    if (!IsAlive)
        return;

    state = EnemyState.Escaped;
    RemoveFromRegistry();

    if (movement != null)
        movement.StopMovement();

    Debug.Log(
        $"{name}: Đã tới đích, chuyển sang Escaped.",
        this
    );

    Resolved?.Invoke(this);

    if (this != null)
        gameObject.SetActive(false);
}

    private void Awake()
    {
        state = EnemyState.Alive;

        health = GetComponent<EnemyHealth>();

        if (movement == null)
            movement = GetComponent<EnemyMovement>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // Prefabs with combat presentation already generate a shadow and a hit effect.
        if (GetComponent<EnemyCombatPresentation>() == null)
            visualEffects = GetComponent<EnemyVisualEffects>() ?? gameObject.AddComponent<EnemyVisualEffects>();
    }

    private void OnEnable()
    {
        if (health != null)
            health.Died += HandleDeath;

        if (movement != null)
            movement.ReachedEnd += HandleReachedEnd;
    }

    private void OnDisable()
    {
        RemoveFromRegistry();

        if (health != null)
            health.Died -= HandleDeath;

        if (movement != null)
            movement.ReachedEnd -= HandleReachedEnd;
    }

    private void HandleDeath()
    {
        if (!IsAlive)
            return;

        state = EnemyState.Dead;

        RemoveFromRegistry();
        
        if (movement != null)
            movement.StopMovement();

        if (animator != null)
            animator.SetTrigger(DieTrigger);
        else
            Debug.LogWarning($"{name}: Chưa gán Animator.", this);

        Debug.Log($"{name}: Đã chuyển sang trạng thái Dead.", this);

        Resolved?.Invoke(this);
        StartCoroutine(RetireCorpse());
    }


    private System.Collections.IEnumerator RetireCorpse()
    {
        float deathDuration = 1.7f;
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name.ToLowerInvariant().Contains("die") || clip.name.ToLowerInvariant().Contains("death"))
                    deathDuration = Mathf.Max(deathDuration, clip.length / Mathf.Max(.01f, Mathf.Abs(animator.speed)));
        yield return new WaitForSeconds(deathDuration + corpseHoldTime);
        var renderers = GetComponentsInChildren<SpriteRenderer>();
        var colors = new Color[renderers.Length];
        for (int i = 0; i < colors.Length; i++) colors[i] = renderers[i].color;
        float elapsed = 0;
        while (elapsed < corpseFadeTime)
        {
            elapsed += Time.deltaTime;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null)
                {
                    var color = colors[i]; color.a *= 1 - Mathf.Clamp01(elapsed / corpseFadeTime);
                    renderers[i].color = color;
                }
            yield return null;
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void HandleReachedEnd(EnemyMovement source)
{
    if (!IsAlive || source != movement)
        return;

    if (combatResolver == null)
    {
        Debug.LogWarning($"{name}: Chưa đăng ký với CombatResolver.", this);
        return;
    }

    combatResolver.RequestEscape(new EscapeRequest(this, Identity));
}

private void RemoveFromRegistry()
{
    if (combatResolver != null && Identity.IsValid)
        combatResolver.Registry.Remove(Identity);
}
}
