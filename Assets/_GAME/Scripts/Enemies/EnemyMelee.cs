using System.Collections.Generic;
using UnityEngine;

// BG2-only melee. A normal enemy is blocked by one soldier; bosses keep moving.
[DisallowMultipleComponent]
public sealed class EnemyMelee : MonoBehaviour
{
    public int damage=10;
    public float attackInterval=1.2f;
    public bool boss;
    private readonly List<AlliedSoldier> opponents=new List<AlliedSoldier>();
    private Enemy enemy;
    private EnemyMovement movement;
    private float cooldown;
    [Min(0f)] public float attackWindup;
    public event System.Action AttackStarted;
    private AlliedSoldier pendingTarget;
    private bool attacking;
    private void Awake(){enemy=GetComponent<Enemy>();movement=GetComponent<EnemyMovement>();}
    public bool Available => enemy!=null && enemy.IsAlive && opponents.Count<(boss?3:1);
    public bool TryEngage(AlliedSoldier soldier)
    {
        if(!Available || soldier==null || opponents.Contains(soldier))return false;
        if(opponents.Count==0){cooldown=attackInterval;attacking=false;pendingTarget=null;}
        opponents.Add(soldier);
        if(!boss)movement.StopMovement();
        return true;
    }
    public void Release(AlliedSoldier soldier)
    {
        if(!opponents.Remove(soldier))return;
        if(pendingTarget==soldier || opponents.Count==0){pendingTarget=null;attacking=false;cooldown=attackInterval;}
        if(!boss && opponents.Count==0 && enemy!=null && enemy.IsAlive && isActiveAndEnabled)movement.StartMovement();
    }
    private void Update()
    {
        foreach(var soldier in opponents.ToArray())if(soldier==null || !soldier.IsAlive)Release(soldier);
        if(opponents.Count==0 || !enemy.IsAlive || Time.deltaTime<=0)return;
        if(boss)
        {
            var slow=GetComponent<EnemySlowEffect>();
            if(slow==null)slow=gameObject.AddComponent<EnemySlowEffect>();
            slow.Apply(.25f,Time.deltaTime+.05f);
        }
        AlliedSoldier target=null;float distance=.65f;
        foreach(var soldier in opponents)if(soldier!=null && soldier.IsAlive)
        {float d=Vector2.Distance(transform.position,soldier.transform.position);if(d<=distance){distance=d;target=soldier;}}
        if(target==null && !attacking)return;
        cooldown-=Time.deltaTime;
        if(!attacking && target!=null && cooldown<=Mathf.Min(attackWindup,attackInterval))
        {attacking=true;pendingTarget=target;AttackStarted?.Invoke();}
        if(cooldown<=0)
        {
            cooldown=attackInterval;var victim=pendingTarget;attacking=false;pendingTarget=null;
            if(victim!=null && victim.IsAlive && opponents.Contains(victim) && Vector2.Distance(transform.position,victim.transform.position)<=.65f)
                victim.TakeDamage(damage);
        }
    }
    private void OnDisable(){foreach(var soldier in opponents.ToArray())if(soldier!=null)soldier.Disengage();opponents.Clear();pendingTarget=null;attacking=false;}
}
