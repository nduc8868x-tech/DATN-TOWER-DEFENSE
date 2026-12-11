using UnityEngine;
using UnityEngine.UI;

// Scene-specific tutorial and boss HUD. No state changes or combat callbacks originate here.
public sealed class Level02Presentation : MonoBehaviour
{
    public LevelHUD hud;
    public string bossDisplayName = "VỆ BINH PHA LÊ";
    private Text notice,bossLabel;
    private Image bossFill;
    private GameObject bossPanel;
    private EnemyHealth bossHealth;
    private int observedSession;
    private BuildPoint[] points;
    private readonly System.Collections.Generic.Dictionary<BuildPoint,TextMesh> locks=new System.Collections.Generic.Dictionary<BuildPoint,TextMesh>();
    private void Start()
    {
        if(hud==null)hud=GetComponent<LevelHUD>();
        notice=TdGuiScreen.Label(transform,"BG2 Notice","",new Vector2(1000,55),new Vector2(0,420),26);
        var panel=TdGuiScreen.Rect(transform,"Boss Health",new Vector2(700,75),new Vector2(0,330));bossPanel=panel.gameObject;
        var bg=TdGuiScreen.Picture(panel,"Track",null,new Vector2(620,20),new Vector2(0,-15));bg.color=new Color(.12f,.04f,.2f,.9f);
        bossFill=TdGuiScreen.Picture(panel,"HP",null,new Vector2(610,14),new Vector2(0,-15));bossFill.color=new Color(.7f,.25f,1);bossFill.type=Image.Type.Filled;bossFill.fillMethod=Image.FillMethod.Horizontal;
        // Image without a sprite ignores fillAmount. Supply a small runtime solid sprite.
        bossFill.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),new Vector2(.5f,.5f),Texture2D.whiteTexture.width);
        bossLabel=TdGuiScreen.Label(panel,"Name","",new Vector2(700,40),new Vector2(0,15),25);bossPanel.SetActive(false);
        points=FindObjectsByType<BuildPoint>(FindObjectsSortMode.None);
        if(hud!=null && hud.builds.rules!=null && hud.builds.rules.useWaveUnlocks)
        foreach(var point in points)
        {
            var go=new GameObject("Unlock "+point.PointId);go.transform.SetParent(point.transform,false);go.transform.position=point.MenuPosition+Vector3.up*.45f;
            var text=go.AddComponent<TextMesh>();go.AddComponent<GameTypography>().role=GameTypography.Role.Body;text.anchor=TextAnchor.MiddleCenter;text.fontSize=42;text.characterSize=.045f;text.color=new Color(1,.85f,.35f);locks.Add(point,text);
        }
    }
    private void LateUpdate()
    {
        if(hud==null || hud.flow==null || hud.flow.Session==null || hud.builds.rules==null)return;
        var session=hud.flow.Session;var rules=hud.builds.rules;
        if(observedSession!=session.SessionId){observedSession=session.SessionId;bossHealth=null;bossPanel.SetActive(false);}
        int index=Mathf.Clamp(hud.builds.AvailableWave-1,0,rules.preparationMessages.Length-1);
        notice.gameObject.SetActive(session.State==GameState.Preparing || session.State==GameState.Running);
        notice.text=rules.preparationMessages.Length>0?rules.preparationMessages[index]:"";
        foreach(var point in points)
        {
            var marker=point.GetComponent<SpriteRenderer>();
            if(marker!=null)marker.enabled=!point.IsOccupied;
        }
        foreach(var pair in locks)
        {
            bool locked=!hud.builds.PointUnlocked(pair.Key);pair.Value.gameObject.SetActive(locked);
            int i=System.Array.IndexOf(rules.pointIds,pair.Key.PointId);pair.Value.text=i>=0?"W"+rules.pointUnlockWaves[i]:"LOCK";
        }
        if(bossHealth==null)foreach(var enemy in FindObjectsByType<EnemyMelee>(FindObjectsSortMode.None))if(enemy.boss && enemy.GetComponent<Enemy>().IsAlive){bossHealth=enemy.GetComponent<EnemyHealth>();break;}
        bool alive=bossHealth!=null && !bossHealth.IsDead;bossPanel.SetActive(alive);
        if(alive){bossFill.fillAmount=bossHealth.CurrentHP/(float)bossHealth.MaxHP;bossLabel.text=bossDisplayName+"  "+bossHealth.CurrentHP+" / "+bossHealth.MaxHP;}
    }
    private void OnDestroy(){if(bossFill!=null && bossFill.sprite!=null)Destroy(bossFill.sprite);}
}
