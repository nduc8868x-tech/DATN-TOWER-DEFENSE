using UnityEngine;

/// <summary>Lv3 golem only. Melee owns damage; this component owns animation and the single roll.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Enemy),typeof(EnemyHealth),typeof(EnemyMelee))]
public sealed class BossGolemCombat : MonoBehaviour
{
    public enum RollPhase { Ready, Windup, Rolling, Spent }
    [Header("Visual child; root remains the spline target")]
    [SerializeField] private SpriteRenderer visual;
    [Header("One roll per spawn")]
    [SerializeField] private bool enableRoll=true;
    [SerializeField,Range(.01f,1f)] private float triggerHealthFraction=.5f;
    [SerializeField,Min(.1f)] private float windupSeconds=.75f;
    [SerializeField,Min(.1f)] private float rollSeconds=2f;
    [SerializeField,Min(1f)] private float rollSpeedMultiplier=1.4f;
    [SerializeField] private RollPhase phase;
    private Enemy enemy;
    private EnemyHealth health;
    private EnemyMovement movement;
    private EnemyMelee melee;
    private EnemySlowEffect speed;
    private SpriteRenderer direction;
    private Animator animator;
    private float elapsed,visualHold;
    private bool resumeAfterWindup;
    private string playing;
    public RollPhase Phase => phase;
    public bool HasRolled => phase!=RollPhase.Ready;
    public float PhaseTime => elapsed;
    public event System.Action RollStarted;
    private void Awake()
    {
        enemy=GetComponent<Enemy>();health=GetComponent<EnemyHealth>();movement=GetComponent<EnemyMovement>();
        melee=GetComponent<EnemyMelee>();animator=GetComponent<Animator>();direction=GetComponent<SpriteRenderer>();
        speed=GetComponent<EnemySlowEffect>();if(speed==null)speed=gameObject.AddComponent<EnemySlowEffect>();
    }
    private void OnEnable(){health.HealthChanged+=HealthChanged;enemy.Resolved+=Resolved;melee.AttackStarted+=Attack;}
    private void OnDisable()
    {
        health.HealthChanged-=HealthChanged;enemy.Resolved-=Resolved;melee.AttackStarted-=Attack;
        speed.SetSpeedMultiplier(1);elapsed=0;visualHold=0;resumeAfterWindup=false;
        if(phase!=RollPhase.Ready)phase=RollPhase.Spent;
        if(animator!=null)animator.speed=1;
    }
    private void HealthChanged(int hp,int max)
    {
        if(hp<=0||!enemy.IsAlive)return;
        if(enableRoll && phase==RollPhase.Ready && hp<=max*triggerHealthFraction)
        {
            phase=RollPhase.Windup;elapsed=0;visualHold=0;resumeAfterWindup=movement.IsMoving;
            movement.StopMovement();Play("Specialty",1f/Mathf.Max(.1f,windupSeconds));return;
        }
        // Hurt never restarts an attack or interrupts the roll.
        if((phase==RollPhase.Ready||phase==RollPhase.Spent)&&visualHold<=0)
        {Play("Hurt");visualHold=.25f;}
    }
    private void Attack()
    {
        if(enemy.IsAlive&&(phase==RollPhase.Ready||phase==RollPhase.Spent))
        {Play("Attack",1,true);visualHold=1f;}
        // During rolling, the same melee hit is represented by contact with the rock; no extra damage.
    }
    private void Resolved(Enemy resolved)
    {
        speed.SetSpeedMultiplier(1);phase=RollPhase.Spent;elapsed=0;visualHold=0;resumeAfterWindup=false;
        if(resolved.State==EnemyState.Dead)Play("Die",1,true);
    }
    private void Update()
    {
        if(!enemy.IsAlive||Time.deltaTime<=0)return;
        if(phase==RollPhase.Windup)
        {
            movement.StopMovement();elapsed+=Time.deltaTime;
            if(elapsed>=windupSeconds)
            {
                phase=RollPhase.Rolling;elapsed=0;speed.SetSpeedMultiplier(rollSpeedMultiplier);
                if(resumeAfterWindup)movement.StartMovement();Play("Roll");RollStarted?.Invoke();
            }
            return;
        }
        if(phase==RollPhase.Rolling)
        {
            elapsed+=Time.deltaTime;
            if(elapsed<rollSeconds)return;
            phase=RollPhase.Spent;elapsed=0;speed.SetSpeedMultiplier(1);
        }
        visualHold=Mathf.Max(0,visualHold-Time.deltaTime);
        if(visualHold<=0)Play(movement.IsMoving?"Walk":"Idle");
    }
    private void LateUpdate(){if(visual!=null&&direction!=null)visual.flipX=direction.flipX;}
    private void Play(string state,float rate=1,bool restart=false)
    {
        animator.speed=rate;if(!restart&&playing==state)return;
        playing=state;animator.Play(state,0,0);
    }
}
