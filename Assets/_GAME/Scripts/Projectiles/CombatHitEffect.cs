using UnityEngine;

// Transient, session-owned rendering only. Never invokes damage or awards rewards.
public sealed class CombatHitEffect : MonoBehaviour
{
    CombatResolver combat;int sessionId;float elapsed;
    SpriteRenderer[] particles;Vector3[] velocity;Color tint;
    public int SessionId=>sessionId;
    public static void Spawn(CombatResolver resolver,Vector3 position,SpriteRenderer source,EnemyCombatPresentation.HitStyle style)
    {
        if(source==null)return;
        var go=new GameObject("Hit Feedback");go.transform.position=position;
        var effect=go.AddComponent<CombatHitEffect>();effect.combat=resolver;effect.sessionId=resolver.SessionId;
        effect.tint=style==EnemyCombatPresentation.HitStyle.Blood?new Color(.7f,.035f,.025f,.9f):style==EnemyCombatPresentation.HitStyle.Dust?new Color(.55f,.52f,.42f,.8f):new Color(1,.75f,.15f,.95f);
        int count=style==EnemyCombatPresentation.HitStyle.Blood?6:5;effect.particles=new SpriteRenderer[count];effect.velocity=new Vector3[count];
        for(int i=0;i<count;i++)
        {
            var dot=new GameObject(style+" Particle");dot.transform.SetParent(go.transform,false);
            var sr=dot.AddComponent<SpriteRenderer>();sr.sprite=GroundShadow.Circle;sr.sharedMaterial=source.sharedMaterial;sr.color=effect.tint;sr.sortingLayerID=source.sortingLayerID;sr.sortingOrder=source.sortingOrder+3;
            float size=Random.Range(.035f,.085f);dot.transform.localScale=new Vector3(size,size*.65f,1);
            float angle=Random.Range(0,Mathf.PI*2);effect.velocity[i]=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle)+.35f,0)*Random.Range(.4f,1.2f);effect.particles[i]=sr;
        }
        resolver.RegisterHitEffect(effect);
    }
    void Update()
    {
        if(combat==null||combat.SessionId!=sessionId){Cancel();return;}
        if(Time.deltaTime<=0||Time.timeScale<=0)return;
        elapsed+=Time.deltaTime;if(elapsed>=.38f){Cancel();return;}
        for(int i=0;i<particles.Length;i++)
        {particles[i].transform.localPosition=velocity[i]*elapsed+Vector3.down*(2*elapsed*elapsed);particles[i].color=new Color(tint.r,tint.g,tint.b,tint.a*(1-elapsed/.38f));}
    }
    public void Cancel(){if(combat!=null)combat.UnregisterHitEffect(this);gameObject.SetActive(false);Destroy(gameObject);}
    void OnDisable(){if(combat!=null)combat.UnregisterHitEffect(this);}
}
