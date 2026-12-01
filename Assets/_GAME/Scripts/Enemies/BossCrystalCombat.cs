using UnityEngine;

/// <summary>Lv2 crystal boss. Melee owns damage; this component owns animation and a single shield.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Enemy),typeof(EnemyHealth),typeof(EnemyMelee))]
public sealed class BossCrystalCombat : MonoBehaviour
{
    public enum ShieldPhase { Ready, Channeling, Shielded, Spent }
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private LineRenderer shieldRing;
    [Header("One shield per spawn; gameplay seconds")]
    [SerializeField] private bool enableShield=true;
    [SerializeField,Range(.01f,1f)] private float triggerHealthFraction=.5f;
    [SerializeField,Min(.1f)] private float channelSeconds=.8f;
    [SerializeField,Min(.1f)] private float shieldSeconds=4f;
    [SerializeField,Range(0f,.95f)] private float damageReduction=.2f;
    [SerializeField] private ShieldPhase phase;
    private Enemy enemy;
    private EnemyHealth health;
    private EnemyMovement movement;
    private EnemyMelee melee;
    private SpriteRenderer direction;
    private Animator animator;
    private float elapsed,visualHold;
    private bool resumeAfterChannel;
    private string playing;
    private Vector3 ringCenter;
    public ShieldPhase Phase => phase;
    public float PhaseTime => elapsed;
    public event System.Action ShieldActivated;
    private void Awake()
    {
        enemy=GetComponent<Enemy>();health=GetComponent<EnemyHealth>();movement=GetComponent<EnemyMovement>();
        melee=GetComponent<EnemyMelee>();animator=GetComponent<Animator>();direction=GetComponent<SpriteRenderer>();
        if(shieldRing!=null){shieldRing.enabled=false;ringCenter=shieldRing.transform.localPosition;}
    }
    private void OnEnable(){health.HealthChanged+=HealthChanged;enemy.Resolved+=Resolved;melee.AttackStarted+=Attack;}
    private void OnDisable()
    {
        health.HealthChanged-=HealthChanged;enemy.Resolved-=Resolved;melee.AttackStarted-=Attack;
        bool resume=phase==ShieldPhase.Channeling&&resumeAfterChannel&&gameObject.activeInHierarchy&&enemy.IsAlive;
        ClearShield();if(resume)movement.StartMovement();
        resumeAfterChannel=false;visualHold=0;elapsed=0;if(phase!=ShieldPhase.Ready)phase=ShieldPhase.Spent;
    }
    private void HealthChanged(int hp,int max)
    {
        if(hp<=0||!enemy.IsAlive)return;
        if(enableShield&&phase==ShieldPhase.Ready&&hp<max&&hp<=max*triggerHealthFraction)
        {
            phase=ShieldPhase.Channeling;elapsed=0;visualHold=0;resumeAfterChannel=movement.IsMoving;
            movement.StopMovement();Play("Idle",true);if(shieldRing!=null)shieldRing.enabled=true;return;
        }
        if(phase!=ShieldPhase.Channeling&&visualHold<=0){Play("Hurt");visualHold=.25f;}
    }
    private void Attack()
    {
        if(enemy.IsAlive&&phase!=ShieldPhase.Channeling){Play("Attack",true);visualHold=1f;}
    }
    private void Resolved(Enemy resolved)
    {
        ClearShield();phase=ShieldPhase.Spent;elapsed=0;visualHold=0;resumeAfterChannel=false;
        if(resolved.State==EnemyState.Dead)Play("Die",true);
    }
    private void Update()
    {
        if(!enemy.IsAlive||Time.deltaTime<=0)return;
        if(phase==ShieldPhase.Channeling)
        {
            movement.StopMovement();elapsed+=Time.deltaTime;UpdateGlow();
            if(elapsed>=channelSeconds)
            {
                phase=ShieldPhase.Shielded;elapsed=0;health.SetDamageTakenMultiplier(1f-damageReduction);
                if(resumeAfterChannel)movement.StartMovement();ShieldActivated?.Invoke();
            }
            else return;
        }
        else if(phase==ShieldPhase.Shielded)
        {
            elapsed+=Time.deltaTime;
            if(elapsed>=shieldSeconds){phase=ShieldPhase.Spent;elapsed=0;ClearShield();}
            else UpdateGlow();
        }
        visualHold=Mathf.Max(0,visualHold-Time.deltaTime);
        if(visualHold<=0)Play(movement.IsMoving?"Walk":"Idle");
    }
    private void UpdateGlow()
    {
        float pulse=.5f+.5f*Mathf.Sin(elapsed*8f);
        if(shieldRing!=null)
        {
            var c=new Color(.2f,.9f,1f,.45f+.3f*pulse);shieldRing.startColor=c;shieldRing.endColor=c;
        }
        if(visual!=null)visual.color=Color.Lerp(Color.white,new Color(.7f,1f,1f,1),.4f+.3f*pulse);
    }
    private void ClearShield()
    {
        health.SetDamageTakenMultiplier(1f);if(shieldRing!=null)shieldRing.enabled=false;
        if(visual!=null)visual.color=Color.white;
    }
    private void LateUpdate()
    {
        if(direction==null)return;
        if(visual!=null)visual.flipX=direction.flipX;
        if(shieldRing!=null)
        {var center=ringCenter;if(direction.flipX)center.x=-center.x;shieldRing.transform.localPosition=center;}
    }
    private void Play(string state,bool restart=false)
    {if(!restart&&playing==state)return;playing=state;animator.Play(state,0,0);}
}
