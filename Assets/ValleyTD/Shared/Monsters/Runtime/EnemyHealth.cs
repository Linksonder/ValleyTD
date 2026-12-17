using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyHealth : MonoBehaviour
{
    private static readonly HashSet<EnemyHealth> activeEnemies = new HashSet<EnemyHealth>();
    public static event System.Action<int> Killed;
    public static event System.Action<EnemyHealth> ReachedGoal;
    public static event System.Action<Transform, int, bool> TowerHit;
    [SerializeField, Min(0)] private int goldReward = 1;
    public static IEnumerable<EnemyHealth> ActiveEnemies => activeEnemies;
    [SerializeField, Min(1)] private int maxHealth = 50;
    [SerializeField, Min(0)] private int physicalArmor;
    private int magicResistance;
    private int projectileShieldRadius;
    private float guardianCooldown=5,guardianRemaining;
    private Transform guardianVisual;
    public void SetProjectileShield(int radius)=>projectileShieldRadius=radius;
    public static bool ProjectileShielded(Vector3 point,UnityEngine.SceneManagement.Scene scene)
    {
        foreach(var guardian in activeEnemies)
            if(guardian.IsAlive&&guardian.guardianRemaining>0&&guardian.gameObject.scene==scene&&
                ValleyTD.Match.HexRange.Contains(guardian.transform.position,point,guardian.projectileShieldRadius))return true;
        return false;
    }
    private void TickGuardianShield()
    {
        if(projectileShieldRadius<=0)return;
        guardianRemaining=Mathf.Max(0,guardianRemaining-Time.deltaTime);guardianCooldown-=Time.deltaTime;
        while(guardianCooldown<=0){guardianRemaining=Mathf.Max(0,.75f+guardianCooldown);guardianCooldown+=5;}
        if(guardianRemaining>0&&guardianVisual==null)guardianVisual=GuardianBubbleVisual.Create(transform,projectileShieldRadius);
        if(guardianVisual!=null)guardianVisual.gameObject.SetActive(guardianRemaining>0);
    }
    private bool packWolf;
    public void SetPackWolf(bool value)=>packWolf=value;
    private int PackBonus
    {
        get
        {
            if(!packWolf||!IsAlive)return 0;int bonus=0;
            foreach(var other in activeEnemies)
            {
                if(other==this||!other.packWolf||!other.IsAlive||other.gameObject.scene!=gameObject.scene)continue;
                int distance=ValleyTD.Match.HexRange.Distance(transform.position,other.transform.position);
                if(distance<=2)bonus+=distance<=1?2:1;
                if(bonus>=6)return 6;
            }
            return bonus;
        }
    }
    private float speedAuraBonus;
    private int speedAuraRadius=2;
    public void SetSpeedAura(float bonus,int radius){speedAuraBonus=bonus;speedAuraRadius=radius;}
    public float MovementSpeedMultiplier
    {
        get
        {
            float bonus=0;
            foreach(var source in activeEnemies)
                if(source.IsAlive&&source.speedAuraBonus>0&&source.gameObject.scene==gameObject.scene&&
                    ValleyTD.Match.HexRange.Contains(source.transform.position,transform.position,source.speedAuraRadius))bonus=Mathf.Max(bonus,source.speedAuraBonus);
            return 1+PackBonus*.025f+bonus;
        }
    }
    private bool healsFromSporeborn;
    public void SetDefenses(int armor,int resistance,bool sporeHealing){SetPhysicalArmor(armor);magicResistance=Mathf.Max(0,resistance);healsFromSporeborn=sporeHealing;}
    public void SetPhysicalArmor(int value)=>physicalArmor=Mathf.Max(0,value);
    private int sporeShieldAmount,sporeShieldRadius=2,shield;
    private float sporeShieldRemaining=4;
    private Transform shieldVisual;
    public void SetSporeShield(int amount,int radius){sporeShieldAmount=amount;sporeShieldRadius=radius;}
    private void TickSporeShield()
    {
        if(sporeShieldAmount<=0)return;
        sporeShieldRemaining-=Time.deltaTime;if(sporeShieldRemaining>0)return;
        sporeShieldRemaining=4;EnemyHealth target=null;
        foreach(var candidate in activeEnemies)
            if(candidate.IsAlive&&candidate.shield==0&&candidate.gameObject.scene==gameObject.scene&&
                ValleyTD.Match.HexRange.Contains(transform.position,candidate.transform.position,sporeShieldRadius)&&
                (target==null||(long)candidate.CurrentHealth*target.maxHealth<(long)target.CurrentHealth*candidate.maxHealth))target=candidate;
        if(target!=null)target.shield=sporeShieldAmount;
    }
    private int deathStunRadius;
    public void SetDeathStun(int radius)=>deathStunRadius=radius;
    private HealingAuraVisual healingVisual;
    private int auraHealAmount;
    private int auraHealRadius=2;
    private float auraHealRemaining=2;
    public void SetHealingAura(int amount,int radius){auraHealAmount=amount;auraHealRadius=radius;}
    private void Update()
    {
        if(!IsAlive)return;
        TickGuardianShield();TickSporeShield();
        auraHealRemaining=Mathf.Max(0,auraHealRemaining-Time.deltaTime);
        if(auraHealRemaining>0)return;
        int heal=0;EnemyHealth healer=null;
        foreach(var source in activeEnemies)
            if(source.IsAlive&&source.gameObject.scene==gameObject.scene&&source.auraHealAmount>heal&&
                ValleyTD.Match.HexRange.Contains(source.transform.position,transform.position,source.auraHealRadius)){heal=source.auraHealAmount;healer=source;}
        if(heal==0)return;
        if(CurrentHealth<maxHealth&&healer!=null)
        {
            if(healer.healingVisual==null)healer.healingVisual=HealingAuraVisual.Create(healer.transform);
            healer.healingVisual.Pulse();
        }
        CurrentHealth=(int)System.Math.Min(maxHealth,(long)CurrentHealth+heal);auraHealRemaining=2;
    }
    public int CurrentHealth { get; private set; }
    public bool IsAlive => CurrentHealth > 0 && isActiveAndEnabled;
    private readonly List<int> runes=new List<int>();
    private LineRenderer runeMark;private Material runeMaterial;private float runePop=1;
    public int RuneCount=>runes.Count;
    public void ApplyRune(int damage,int maximum)
    {
        if(!IsAlive||runes.Count>=maximum)return;runes.Add(Mathf.Max(0,damage));runePop=0;
        if(runeMark==null)
        {
            var go=new GameObject("Enemy Runes",typeof(LineRenderer));go.layer=gameObject.layer;go.transform.SetParent(transform,false);
            runeMark=go.GetComponent<LineRenderer>();runeMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(.1f,1.1f,1.4f)};
            runeMark.sharedMaterial=runeMaterial;runeMark.useWorldSpace=false;runeMark.loop=false;runeMark.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;runeMark.receiveShadows=false;
        }
    }
    void LateUpdate()
    {
        if(shield>0&&shieldVisual==null)shieldVisual=SporeShieldVisual.Create(transform,.60f);
        if(shieldVisual!=null)shieldVisual.gameObject.SetActive(shield>0);
        if(runeMark==null)return;runeMark.gameObject.SetActive(runes.Count>0);if(runes.Count==0)return;
        runePop+=Time.deltaTime;float pop=Mathf.Sin(Mathf.Clamp01(runePop/.4f)*Mathf.PI);
        var camera=Camera.main;runeMark.transform.position=AimPosition+Vector3.up*.3f;if(camera!=null)runeMark.transform.rotation=camera.transform.rotation;
        runeMark.transform.localScale=Vector3.one*(1+pop*.65f);runeMark.startWidth=runeMark.endWidth=.027f+pop*.025f;
        int count=Mathf.Min(runes.Count,6);runeMark.positionCount=count*5;
        for(int i=0;i<count;i++)for(int p=0;p<5;p++){float a=p*Mathf.PI*.5f;runeMark.SetPosition(i*5+p,new Vector3((i-(count-1)*.5f)*.15f+Mathf.Sin(a)*.065f,Mathf.Cos(a)*.09f,0));}
    }
    void OnDestroy(){if(runeMaterial!=null)Destroy(runeMaterial);}
    public Vector3 AimPosition => transform.position + Vector3.up * 0.45f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() { activeEnemies.Clear(); Killed = null; ReachedGoal = null; TowerHit = null; }
    private void Awake() => CurrentHealth = maxHealth;
    private void OnEnable() => activeEnemies.Add(this);
    private void OnDisable() => activeEnemies.Remove(this);

    public void TakeDamage(int damage) => TakeDamage(damage, null);

    public void TakeDamage(int damage, Transform source)
    {
        if (!IsAlive || damage <= 0) return;
        int runeDamage=0;var tower=source!=null?source.GetComponentInParent<ModularTower>():null;
        int trait=tower!=null?(tower.Stats?.trait??TowerPresentation.Trait(TowerIdentity.Read(tower))):-1;
        if(healsFromSporeborn&&trait==3){CurrentHealth=(int)System.Math.Min(maxHealth,(long)CurrentHealth+damage);return;}
        bool magic=tower!=null&&(tower.Stats?.trait??TowerPresentation.Trait(TowerIdentity.Read(tower)))==2;
        if(!magic&&source!=null&&runes.Count>0){runeDamage=runes[0];runes.RemoveAt(0);}
        damage=Mathf.RoundToInt(damage*SunspireBeaconTower.DamageMultiplierFor(this,source));
        damage=ValleyTD.Match.MonsterStats.ReduceDamage(damage,(magic?magicResistance:physicalArmor)+PackBonus);
        ApplyHealthDamage(damage,source);
        if(IsAlive&&runeDamage>0)ApplyHealthDamage(ValleyTD.Match.MonsterStats.ReduceDamage(runeDamage,magicResistance+PackBonus),source);
    }
    private void ApplyHealthDamage(int damage,Transform source)
    {
        if(!IsAlive||damage<=0)return;
        int absorbed=Mathf.Min(shield,damage);shield-=absorbed;damage-=absorbed;
        int applied = Mathf.Min(CurrentHealth, damage);
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        if (source != null) TowerHit?.Invoke(source, applied, CurrentHealth == 0);
        if (CurrentHealth != 0) return;
        if(deathStunRadius>0)
        {
            foreach(var tower in FindObjectsByType<ModularTower>(FindObjectsSortMode.None))
                if(tower.gameObject.scene==gameObject.scene&&ValleyTD.Match.HexRange.Contains(transform.position,tower.transform.position,deathStunRadius))
                    TowerBuffReceiver.Ensure(tower.gameObject).Stun(1);
            BomberBlastVisual.Show(transform.position,null,deathStunRadius);
        }
        Killed?.Invoke(goldReward);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public void ReachGoal()
    {
        if (!IsAlive) return;
        CurrentHealth = 0;
        ReachedGoal?.Invoke(this);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnGUI()
    {
        Camera camera = Camera.main;
        if (!IsAlive || camera == null || CurrentHealth == maxHealth) return;
        Vector3 screen = camera.WorldToScreenPoint(AimPosition + Vector3.up * 0.55f);
        if (screen.z <= 0f) return;
        Color previous = GUI.color;
        var rect = new Rect(screen.x - 18f, Screen.height - screen.y, 36f, 4f);
        GUI.color = new Color(0.12f, 0.12f, 0.12f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        rect.width *= (float)CurrentHealth / maxHealth;
        GUI.color = new Color(0.3f, 0.9f, 0.25f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}


// Shared short-lived visual for standalone and simulation-controlled bomb deaths.
public sealed class BomberBlastVisual : MonoBehaviour
{
    private LineRenderer ring;
    private float age,radius;
    public static void Show(Vector3 position,Transform parent,int hexes)
    {
        var go=new GameObject("Bomber stun explosion");go.transform.SetParent(parent,false);go.transform.localPosition=position;
        var effect=go.AddComponent<BomberBlastVisual>();effect.radius=hexes*Mathf.Sqrt(3f);
        effect.ring=go.AddComponent<LineRenderer>();effect.ring.useWorldSpace=false;effect.ring.loop=true;effect.ring.positionCount=32;
        effect.ring.sharedMaterial=Resources.Load<Material>("GameplayUnlit");effect.ring.startWidth=effect.ring.endWidth=.10f;
        effect.ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go,.5f);
    }
    private void Update()
    {
        age+=Time.deltaTime;float t=Mathf.Clamp01(age/.5f);
        var colour=new Color(1,.48f,.05f,1-t);ring.startColor=ring.endColor=colour;
        var properties=new MaterialPropertyBlock();properties.SetColor("_BaseColor",colour);properties.SetColor("_Color",colour);ring.SetPropertyBlock(properties);
        float size=radius*Mathf.Sin(t*Mathf.PI*.5f);
        for(int i=0;i<32;i++){float angle=i*Mathf.PI/16;ring.SetPosition(i,new Vector3(Mathf.Cos(angle)*size,.08f,Mathf.Sin(angle)*size));}
    }
}

public sealed class SporeShieldVisual : MonoBehaviour
{
    private float height;
    public static Transform Create(Transform parent,float height)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Spore Shield orb";go.transform.SetParent(parent,false);
        var collider=go.GetComponent<Collider>();if(collider!=null)Destroy(collider);
        go.transform.localScale=Vector3.one*.085f;go.transform.localPosition=Vector3.up*height;
        var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=Resources.Load<Material>("GameplayUnlit");
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var properties=new MaterialPropertyBlock();var colour=new Color(.65f,1,.05f);
        properties.SetColor("_BaseColor",colour);properties.SetColor("_Color",colour);renderer.SetPropertyBlock(properties);
        go.AddComponent<SporeShieldVisual>().height=height;return go.transform;
    }
    private void Update()
    {
        float phase=Time.time*3;
        transform.localPosition=new Vector3(Mathf.Cos(phase)*.07f,height+Mathf.Sin(phase)*.025f,Mathf.Sin(phase)*.07f);
        transform.localScale=Vector3.one*(.085f+Mathf.Sin(phase)*.009f);
    }
}

public sealed class GuardianBubbleVisual : MonoBehaviour
{
    private static readonly HashSet<GuardianBubbleVisual> active=new HashSet<GuardianBubbleVisual>();
    private int radius;
    private void OnEnable()=>active.Add(this);
    private void OnDisable()=>active.Remove(this);
    public static bool Covers(Vector3 point,UnityEngine.SceneManagement.Scene scene)
    {
        foreach(var bubble in active)
            if(bubble!=null&&bubble.gameObject.scene==scene&&ValleyTD.Match.HexRange.Contains(Vector3.zero,bubble.transform.InverseTransformPoint(point),bubble.radius))return true;
        return false;
    }
    public static Transform Create(Transform parent,int radius)
    {
        var root=new GameObject("Guardian projectile shield");root.transform.SetParent(parent,false);root.AddComponent<GuardianBubbleVisual>().radius=radius;
        float reach=radius*Mathf.Sqrt(3f);
        for(int ring=0;ring<3;ring++)
        {
            var go=new GameObject("Cyan shield arc");go.transform.SetParent(root.transform,false);
            var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.loop=ring==0;line.positionCount=33;
            line.sharedMaterial=Resources.Load<Material>("GameplayUnlit");line.startWidth=line.endWidth=.035f;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var colour=new Color(.12f,.8f,1f);line.startColor=line.endColor=colour;
            var properties=new MaterialPropertyBlock();properties.SetColor("_BaseColor",colour);properties.SetColor("_Color",colour);line.SetPropertyBlock(properties);
            for(int i=0;i<33;i++)
            {
                float angle=i*(ring==0?Mathf.PI*2:Mathf.PI)/32;
                line.SetPosition(i,ring==0?new Vector3(Mathf.Cos(angle)*reach,.08f,Mathf.Sin(angle)*reach):
                    ring==1?new Vector3(Mathf.Cos(angle)*reach,.08f+Mathf.Sin(angle)*1.2f,0):new Vector3(0,.08f+Mathf.Sin(angle)*1.2f,Mathf.Cos(angle)*reach));
            }
        }
        return root.transform;
    }
}

public sealed class HealingAuraVisual : MonoBehaviour
{
    private LineRenderer ring;
    private float age;
    private readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
    public static HealingAuraVisual Create(Transform parent)
    {
        var go=new GameObject("Paladin healing aura");go.transform.SetParent(parent,false);
        var effect=go.AddComponent<HealingAuraVisual>();effect.ring=go.AddComponent<LineRenderer>();
        effect.ring.useWorldSpace=false;effect.ring.loop=true;effect.ring.positionCount=40;
        effect.ring.sharedMaterial=Resources.Load<Material>("GameplayUnlit");
        effect.ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;effect.ring.receiveShadows=false;
        go.SetActive(false);return effect;
    }
    public void Pulse(){age=0;gameObject.SetActive(true);Draw();}
    private void Update()
    {
        age+=Time.deltaTime;if(age>=.65f){gameObject.SetActive(false);return;}Draw();
    }
    private void Draw()
    {
        float t=Mathf.Clamp01(age/.65f),radius=Mathf.Lerp(.30f,.65f,t);
        var yellow=new Color(1,.83f,.15f,1-t);
        ring.startColor=ring.endColor=yellow;ring.startWidth=ring.endWidth=.10f*(1-t);
        properties.SetColor("_BaseColor",yellow);properties.SetColor("_Color",yellow);ring.SetPropertyBlock(properties);
        for(int i=0;i<40;i++){float angle=i*Mathf.PI/20;ring.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,.06f+t*.10f,Mathf.Sin(angle)*radius));}
    }
}
