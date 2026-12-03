using System.Linq;
using UnityEngine;

/// <summary>Lv4 only: one telegraphed counter. Animation and pulse sprites never apply damage.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Enemy),typeof(EnemyHealth),typeof(EnemyMelee))]
public sealed class BossSealGuardianCombat : MonoBehaviour
{
    public enum CounterPhase { Ready, Windup, Casting, Recovery, Spent }
    [SerializeField] private SpriteRenderer visual,pulse;
    [SerializeField] private LineRenderer warning;
    [SerializeField] private Sprite[] pulseFrames;
    [SerializeField,Min(.001f)] private float pulseVisibleWidth=1f;
    [Header("One counter per spawn; gameplay seconds")]
    [SerializeField] private bool enableCounter=true;
    [SerializeField,Range(.01f,1f)] private float triggerHealthFraction=.5f;
    [SerializeField,Min(.1f)] private float windupSeconds=.6f;
    [SerializeField,Min(.1f)] private float castSeconds=1f;
    [SerializeField,Min(0f)] private float impactDelay=.6f;
    [SerializeField,Min(.1f)] private float recoverySeconds=.1f;
    [SerializeField,Min(.1f)] private float radius=1.1f;
    [SerializeField,Min(0)] private int burstDamage=15;
    [SerializeField,Range(1,3)] private int maxTargets=3;
    [SerializeField] private CounterPhase phase;
    private Enemy enemy;
    private EnemyHealth health;
    private EnemyMovement movement;
    private EnemyMelee melee;
    private SpriteRenderer direction;
    private Animator animator;
    private float elapsed,visualHold,pulseTime;
    private bool resumeAfterCast,released;
    private string playing;
    public CounterPhase Phase => phase;
    public float PhaseTime => elapsed;
    public bool HasReleased => released;
    public int LastBurstTargets { get; private set; }
    public event System.Action<int> CounterReleased;
    private void Awake()
    {
        enemy=GetComponent<Enemy>();health=GetComponent<EnemyHealth>();movement=GetComponent<EnemyMovement>();
        melee=GetComponent<EnemyMelee>();animator=GetComponent<Animator>();direction=GetComponent<SpriteRenderer>();
        if(warning!=null)
        {
            warning.useWorldSpace=false;warning.loop=true;warning.positionCount=64;
            float localRadius=radius/Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.x));
            for(int i=0;i<64;i++){float a=2*Mathf.PI*i/64;warning.SetPosition(i,new Vector3(Mathf.Cos(a)*localRadius,Mathf.Sin(a)*localRadius,0));}
            warning.enabled=false;
        }
        if(pulse!=null)
        {
            pulse.transform.localScale=Vector3.one*(2*radius/(pulseVisibleWidth*Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.x))));
            pulse.enabled=false;
        }
    }
    private void OnEnable(){health.HealthChanged+=HealthChanged;enemy.Resolved+=Resolved;melee.AttackStarted+=Attack;}
    private void OnDisable()
    {
        health.HealthChanged-=HealthChanged;enemy.Resolved-=Resolved;melee.AttackStarted-=Attack;
        bool resume=resumeAfterCast&&phase!=CounterPhase.Ready&&phase!=CounterPhase.Spent&&gameObject.activeInHierarchy&&enemy.IsAlive;
        ClearEffects();if(resume)movement.StartMovement();resumeAfterCast=false;elapsed=visualHold=0;
        if(phase!=CounterPhase.Ready)phase=CounterPhase.Spent;
        if(animator!=null)animator.speed=1;
    }
    private void HealthChanged(int hp,int max)
    {
        if(hp<=0||!enemy.IsAlive)return;
        if(enableCounter&&phase==CounterPhase.Ready&&hp<max&&hp<=max*triggerHealthFraction)
        {
            phase=CounterPhase.Windup;elapsed=visualHold=0;resumeAfterCast=movement.IsMoving;movement.StopMovement();
            Play("Guard",1f/windupSeconds,true);if(warning!=null)warning.enabled=true;TintWarning();return;
        }
        if((phase==CounterPhase.Ready||phase==CounterPhase.Spent)&&visualHold<=0){Play("Hurt");visualHold=.25f;}
    }
    private void Attack()
    {
        if(enemy.IsAlive&&(phase==CounterPhase.Ready||phase==CounterPhase.Spent)){Play("Attack",1,true);visualHold=1f;}
    }
    private void Resolved(Enemy resolved)
    {
        ClearEffects();phase=CounterPhase.Spent;elapsed=visualHold=0;resumeAfterCast=false;
        if(resolved.State==EnemyState.Dead)Play("Die",1,true);
    }
    private void ReleaseCounter()
    {
        if(released||!enemy.IsAlive)return;released=true;LastBurstTargets=0;
        // Unique soldier components, nearest first, at most three actual hits. No projectile or damage callback on VFX.
        var soldiers=FindObjectsByType<AlliedSoldier>(FindObjectsSortMode.None)
            .Where(s=>s.IsAlive&&Vector2.Distance(transform.position,s.transform.position)<=radius)
            .OrderBy(s=>(s.transform.position-transform.position).sqrMagnitude).ToArray();
        foreach(var soldier in soldiers)
        {
            if(LastBurstTargets>=maxTargets)break;
            int before=soldier.Health;soldier.TakeDamage(burstDamage);if(soldier.Health<before)LastBurstTargets++;
        }
        if(warning!=null)warning.enabled=false;
        if(pulse!=null&&pulseFrames!=null&&pulseFrames.Length>0){pulseTime=0;pulse.sprite=pulseFrames[0];pulse.enabled=true;}
        CounterReleased?.Invoke(LastBurstTargets);
    }
    private void Update()
    {
        if(!enemy.IsAlive||Time.deltaTime<=0)return;
        if(pulse!=null&&pulse.enabled)
        {
            pulseTime+=Time.deltaTime;int frame=(int)(pulseTime*20f);
            if(frame>=pulseFrames.Length)pulse.enabled=false;else pulse.sprite=pulseFrames[frame];
        }
        if(phase==CounterPhase.Windup)
        {
            movement.StopMovement();elapsed+=Time.deltaTime;TintWarning();
            if(elapsed>=windupSeconds){phase=CounterPhase.Casting;elapsed=0;Play("Counter",1f/castSeconds,true);}return;
        }
        if(phase==CounterPhase.Casting)
        {
            movement.StopMovement();elapsed+=Time.deltaTime;
            if(elapsed>=Mathf.Min(impactDelay,castSeconds))ReleaseCounter();
            if(elapsed>=castSeconds){phase=CounterPhase.Recovery;elapsed=0;Play("Idle");}return;
        }
        if(phase==CounterPhase.Recovery)
        {
            elapsed+=Time.deltaTime;
            if(elapsed<recoverySeconds)return;
            ClearEffects();phase=CounterPhase.Spent;elapsed=0;if(resumeAfterCast)movement.StartMovement();
        }
        visualHold=Mathf.Max(0,visualHold-Time.deltaTime);
        if(visualHold<=0)Play(movement.IsMoving?"Walk":"Idle");
    }
    private void TintWarning()
    {
        if(warning==null)return;var c=new Color(1f,.35f,.05f,.6f+.2f*Mathf.Sin(elapsed*10));warning.startColor=c;warning.endColor=c;
    }
    private void ClearEffects(){if(warning!=null)warning.enabled=false;if(pulse!=null)pulse.enabled=false;}
    private void LateUpdate(){if(visual!=null&&direction!=null)visual.flipX=direction.flipX;}
    private void Play(string state,float rate=1f,bool restart=false)
    {animator.speed=rate;if(!restart&&playing==state)return;playing=state;animator.Play(state,0,0);}
}
