using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyCombatPresentation : MonoBehaviour
{
    public enum HitStyle { Blood, Dust, Sparks }
    [SerializeField] SpriteRenderer body;
    [SerializeField] HitStyle hitStyle;
    [SerializeField,Min(.1f)] float shadowWidth=.55f;
    [SerializeField,Min(.02f)] float shadowDepth=.16f;
    [SerializeField] Vector2 shadowOffset=new Vector2(0,-.08f);
    Enemy enemy;EnemyHealth health;GroundShadow shadow;int previousHP;CombatResolver combat;
    public void BindCombat(CombatResolver resolver){combat=resolver;}
    public bool HasShadow=>shadow!=null&&shadow.Renderer!=null&&shadow.Renderer.enabled;
    public int HitEffects {get;private set;}
    void Awake()
    {
        enemy=GetComponent<Enemy>();health=GetComponent<EnemyHealth>();
        if(body==null)foreach(var sr in GetComponentsInChildren<SpriteRenderer>(true))if(sr.enabled&&sr.sprite!=null&&!sr.name.Contains("Health")&&!sr.name.Contains("HP")){body=sr;break;}
        if(body!=null){shadow=new GroundShadow(transform,body,shadowWidth,shadowDepth);shadow.Place(transform.position+(Vector3)shadowOffset);}
    }
    void OnEnable(){if(health!=null){previousHP=health.CurrentHP;health.HealthChanged+=Changed;}}
    void OnDisable(){if(health!=null)health.HealthChanged-=Changed;}
    void LateUpdate()
    {
        if(shadow==null)return;
        if(enemy==null||!enemy.IsAlive){shadow.Hide();return;}
        shadow.Place(transform.position+(Vector3)shadowOffset);
    }
    void Changed(int hp,int maximum)
    {
        if(hp<previousHP&&enemy!=null&&enemy.Identity.IsValid)
        {
            if(combat==null)foreach(var candidate in FindObjectsByType<CombatResolver>(FindObjectsSortMode.None))if(candidate.SessionId==enemy.Identity.SessionId){combat=candidate;break;}
            if(combat!=null&&combat.SessionId==enemy.Identity.SessionId){CombatHitEffect.Spawn(combat,body!=null?body.bounds.center:transform.position,body,hitStyle);HitEffects++;}
        }
        previousHP=hp;
    }
}
