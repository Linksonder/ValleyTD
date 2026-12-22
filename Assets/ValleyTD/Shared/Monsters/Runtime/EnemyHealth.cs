using System.Collections.Generic;
using MonsterStats = ValleyTD.Match.MonsterStats;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyHealth : MonoBehaviour
{
    private static readonly HashSet<EnemyHealth> activeEnemies = new HashSet<EnemyHealth>();
    private static readonly HashSet<EnemyHealth> speedSources = new HashSet<EnemyHealth>();
    private static readonly HashSet<EnemyHealth> healers = new HashSet<EnemyHealth>();
    private static readonly HashSet<EnemyHealth> wolves = new HashSet<EnemyHealth>();
    private static readonly HashSet<EnemyHealth> activeGuardians = new HashSet<EnemyHealth>();
    public static event System.Action<int> Killed;
    public static event System.Action<EnemyHealth> ReachedGoal;
    public static event System.Action<Transform, int, bool> TowerHit;
    [SerializeField, Min(0)] private int goldReward = 1;
    public static IEnumerable<EnemyHealth> ActiveEnemies => activeEnemies;
    [SerializeField, Min(1)] private int maxHealth = 50;
    [SerializeField, Min(0)] private int physicalArmor;
    private int magicResistance;
    private int projectileShieldRadius;
    private float guardianCooldown=MonsterStats.GuardianInterval,guardianRemaining;
    private GuardianBubbleVisual guardianVisual;
    public void SetProjectileShield(int radius)=>projectileShieldRadius=radius;
    public static bool ProjectileShielded(Vector3 point,UnityEngine.SceneManagement.Scene scene)
    {
        foreach(var guardian in activeGuardians)
            if(guardian.IsAlive&&guardian.guardianRemaining>0&&guardian.gameObject.scene==scene&&
                ValleyTD.Match.HexRange.Contains(guardian.transform.position,point,guardian.projectileShieldRadius))return true;
        return false;
    }
    private void TickGuardianShield()
    {
        if(projectileShieldRadius<=0)return;
        bool wasActive=guardianRemaining>0;
        guardianRemaining=Mathf.Max(0,guardianRemaining-Time.deltaTime);guardianCooldown-=Time.deltaTime;
        while(guardianCooldown<=0)
        {
            guardianRemaining=Mathf.Max(0,MonsterStats.GuardianDuration+guardianCooldown);
            guardianCooldown+=MonsterStats.GuardianInterval;
        }
        if(wasActive!=(guardianRemaining>0))Register(activeGuardians,guardianRemaining>0);
        if(guardianRemaining>0&&guardianVisual==null)guardianVisual=GuardianBubbleVisual.Create(transform,projectileShieldRadius);
        if(guardianVisual!=null)guardianVisual.SetRemaining(guardianRemaining);
    }
    private bool packWolf;
    public void SetPackWolf(bool value){packWolf=value;Register(wolves,value);}
    private int PackBonus
    {
        get
        {
            if(!packWolf||!IsAlive)return 0;int bonus=0;
            foreach(var other in wolves)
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
    public void SetSpeedAura(float bonus,int radius){speedAuraBonus=bonus;speedAuraRadius=radius;Register(speedSources,bonus>0);}
    public float MovementSpeedMultiplier
    {
        get
        {
            float bonus=0;
            foreach(var source in speedSources)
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
    public void SetHealingAura(int amount,int radius){auraHealAmount=amount;auraHealRadius=radius;Register(healers,amount>0);}
    private void Update()
    {
        if(!IsAlive)return;
        TickGuardianShield();TickSporeShield();
        auraHealRemaining=Mathf.Max(0,auraHealRemaining-Time.deltaTime);
        if(auraHealRemaining>0)return;
        int heal=0;EnemyHealth healer=null;
        foreach(var source in healers)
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
    private Vector3 impactAxis;
    private float impactTime = -1f;
    private float impactAngle;

    public void ReactToImpact(Vector3 direction, float angle = 24f)
    {
        impactAxis = Vector3.Cross(Vector3.up, direction).normalized;
        impactTime = Time.time;
        impactAngle = angle;
    }

    public Quaternion ImpactTilt
    {
        get
        {
            float age = Time.time - impactTime;
            if (age >= .29f) return Quaternion.identity;
            float kick = age < .045f ? Mathf.SmoothStep(0f, 1f, age / .045f)
                : 1f - Mathf.SmoothStep(0f, 1f, (age - .045f) / .245f);
            return Quaternion.AngleAxis(impactAngle * kick, impactAxis);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        activeEnemies.Clear(); speedSources.Clear(); healers.Clear(); wolves.Clear(); activeGuardians.Clear();
        Killed = null; ReachedGoal = null; TowerHit = null;
    }
    private void Awake() => CurrentHealth = maxHealth;
    // Test lanes configure abilities after Instantiate, while reused units already have their stats.
    private void Register(HashSet<EnemyHealth> group, bool applies)
    {
        if(applies && isActiveAndEnabled) group.Add(this);
        else group.Remove(this);
    }
    private void OnEnable()
    {
        activeEnemies.Add(this);
        Register(speedSources,speedAuraBonus>0);
        Register(healers,auraHealAmount>0);
        Register(wolves,packWolf);
        Register(activeGuardians,guardianRemaining>0);
    }
    private void OnDisable()
    {
        activeEnemies.Remove(this); speedSources.Remove(this); healers.Remove(this);
        wolves.Remove(this); activeGuardians.Remove(this);
    }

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
        if (Event.current.type != EventType.Repaint || !IsAlive || CurrentHealth == maxHealth) return;
        Camera camera = Camera.main;
        if (camera == null) return;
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
    private ValleyTD.ProjectileLab.ProjectileGroundFlash flash;
    private readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
    private float age,radius;
    public static void Show(Vector3 position,Transform parent,int hexes)
    {
        var go=new GameObject("Bomber stun explosion");go.transform.SetParent(parent,false);go.transform.localPosition=position;
        var effect=go.AddComponent<BomberBlastVisual>();effect.radius=hexes*Mathf.Sqrt(3f);
        effect.flash=ValleyTD.ProjectileLab.ProjectileGroundFlash.TryCreate(go.transform,new Color(1f,.34f,.04f),effect.radius*.48f,1.8f,.2f);
        effect.ring=go.AddComponent<LineRenderer>();effect.ring.useWorldSpace=false;effect.ring.loop=true;effect.ring.positionCount=32;
        effect.ring.sharedMaterial=Resources.Load<Material>("GameplayUnlit");effect.ring.startWidth=effect.ring.endWidth=.10f;
        effect.ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go,.5f);
    }
    private void Update()
    {
        age+=Time.deltaTime;float t=Mathf.Clamp01(age/.5f);
        if(flash!=null&&!flash.Tick(age))flash=null;
        var colour=Color.Lerp(new Color(1.6f,1.25f,.46f),new Color(.92f,.19f,.04f),Mathf.Clamp01(t*2));
        properties.SetColor("_BaseColor",colour);properties.SetColor("_Color",colour);ring.SetPropertyBlock(properties);
        ring.startWidth=ring.endWidth=.135f*(1-t)*(1-t);
        float size=radius*(1-Mathf.Pow(1-t,4));
        for(int i=0;i<32;i++)
        {
            float angle=i*Mathf.PI/16;
            float edge=size*(i%2==0?1f:.90f+.1f*t);
            ring.SetPosition(i,new Vector3(Mathf.Cos(angle)*edge,.08f,Mathf.Sin(angle)*edge));
        }
    }
    void OnDestroy()=>flash?.Dispose();
}

public sealed class SporeShieldVisual : MonoBehaviour
{
    private float height,age;
    private Transform satellite;
    private void OnEnable()=>age=0;
    public static Transform Create(Transform parent,float height)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Spore Shield orb";go.transform.SetParent(parent,false);
        var collider=go.GetComponent<Collider>();if(collider!=null)Destroy(collider);
        go.transform.localScale=Vector3.one*.085f;go.transform.localPosition=Vector3.up*height;
        var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=Resources.Load<Material>("GameplayUnlit");
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var properties=new MaterialPropertyBlock();var colour=new Color(.65f,1,.05f);
        properties.SetColor("_BaseColor",colour);properties.SetColor("_Color",colour);renderer.SetPropertyBlock(properties);
        var satellite=new GameObject("Orbiting spore",typeof(MeshFilter),typeof(MeshRenderer));
        satellite.transform.SetParent(go.transform,false);
        satellite.GetComponent<MeshFilter>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;
        var small=satellite.GetComponent<MeshRenderer>();
        small.sharedMaterial=renderer.sharedMaterial;
        small.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        satellite.transform.localScale=Vector3.one*.52f;
        small.SetPropertyBlock(properties);
        var effect=go.AddComponent<SporeShieldVisual>();
        effect.height=height;effect.satellite=satellite.transform;
        return go.transform;
    }
    private void Update()
    {
        age+=Time.deltaTime;
        float phase=age*4f;
        float pulse=Mathf.Sin(Mathf.Clamp01(age/.32f)*Mathf.PI);
        transform.localPosition=new Vector3(Mathf.Cos(phase)*.065f,height+Mathf.Sin(phase*2f)*.024f,Mathf.Sin(phase)*.065f);
        transform.localScale=Vector3.one*(.085f+.055f*pulse+.008f*Mathf.Sin(phase));
        satellite.localPosition=new Vector3(Mathf.Cos(phase*2f),Mathf.Sin(phase*2f)*.48f,Mathf.Sin(phase*2f))*.98f;
    }
}

public sealed class GuardianBubbleVisual : MonoBehaviour
{
    private static readonly HashSet<GuardianBubbleVisual> active=new HashSet<GuardianBubbleVisual>();
    private int radius;
    private Transform crystal;
    private Mesh facets;
    private Material glass, edge;
    private LineRenderer boundary, band, pulse;
    private float age, diameter;
    private void OnEnable(){age=0;active.Add(this);}
    private void OnDisable()=>active.Remove(this);

    public static bool Covers(Vector3 point,UnityEngine.SceneManagement.Scene scene)
    {
        foreach(var bubble in active)
            if(bubble!=null && bubble.gameObject.scene==scene &&
                ValleyTD.Match.HexRange.Contains(bubble.transform.position,point,bubble.radius))return true;
        return false;
    }

    public static GuardianBubbleVisual Create(Transform parent,int radius,float height=.85f)
    {
        var root=new GameObject("Guardian projectile shield");
        root.transform.SetParent(parent,false);
        var shield=root.AddComponent<GuardianBubbleVisual>();
        shield.radius=radius;
        shield.diameter=Mathf.Max(1.15f,height*1.65f);
        shield.glass=ValleyTD.ProjectileLab.ProjectileLabMaterials.Transparent(new Color(.08f,1.12f,1.75f),.42f,true);
        shield.edge=ValleyTD.ProjectileLab.ProjectileLabMaterials.Transparent(new Color(.52f,1.6f,2f),.95f);
        var shell=new GameObject("Crystal ward",typeof(MeshFilter),typeof(MeshRenderer));
        shield.crystal=shell.transform;
        shield.crystal.SetParent(root.transform,false);
        shield.facets=ValleyTD.ProjectileLab.SporeMortarVisual.FacetedSphere(1);
        shell.GetComponent<MeshFilter>().sharedMesh=shield.facets;
        var renderer=shell.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=shield.glass;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;

        // Split the difference between the one-ring footprint's notches and tips.
        float reach=radius*(2f+Mathf.Sqrt(7f))*.5f;
        const int segments=64;
        shield.boundary=shield.Ring("Shield perimeter",segments);
        shield.pulse=shield.Ring("Shield ignition",segments);
        shield.band=shield.Ring("Rising crystal edge",segments);
        for(int i=0;i<segments;i++)
        {
            float angle=i*2f*Mathf.PI/segments;
            var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var point=direction*reach+Vector3.up*.045f;
            shield.boundary.SetPosition(i,point);
            shield.pulse.SetPosition(i,point);
            shield.band.SetPosition(i,direction);
        }
        return shield;
    }

    LineRenderer Ring(string label,int count)
    {
        var line=new GameObject(label,typeof(LineRenderer)).GetComponent<LineRenderer>();
        line.transform.SetParent(transform,false);
        line.loop=true;line.useWorldSpace=false;line.positionCount=count;
        line.sharedMaterial=edge;
        line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows=false;
        return line;
    }

    public void SetRemaining(float remaining)
    {
        gameObject.SetActive(remaining>0);
        age=MonsterStats.GuardianDuration-remaining;
    }

    void LateUpdate()=>Draw();
    void Draw()
    {
        transform.rotation=Quaternion.identity;
        transform.localScale=Vector3.one/Mathf.Max(.001f,transform.parent.lossyScale.y);
        float t=Mathf.Clamp01(age/MonsterStats.GuardianDuration);
        float open=Mathf.SmoothStep(0,1,age/.15f);
        float fade=Mathf.SmoothStep(0,1,(MonsterStats.GuardianDuration-age)/.19f);
        float wave=Mathf.Clamp01(age/.36f);
        pulse.enabled=wave<1f;
        float reach=Mathf.Lerp(.16f,1f,1-(1-wave)*(1-wave));
        pulse.transform.localScale=new Vector3(reach,1,reach);
        pulse.widthMultiplier=.135f*(1-wave);
        float shimmer=.5f+.5f*Mathf.Cos(4f*Mathf.PI*t);
        float size=diameter*(.55f+.45f*open)*(.78f+.22f*fade);
        crystal.localPosition=Vector3.up*(diameter*.43f);
        crystal.localScale=new Vector3(.9f,1,.9f)*size;
        crystal.localRotation=Quaternion.Euler(0,90*t,0);
        float scan=-.85f*Mathf.Cos(2f*Mathf.PI*t);
        band.transform.localPosition=crystal.localPosition+Vector3.up*(scan*size*.5f);
        band.transform.localScale=Vector3.one*(.46f*size*Mathf.Sqrt(1-scan*scan));
        band.widthMultiplier=.065f*fade;
        boundary.widthMultiplier=.046f+.018f*shimmer;
        ValleyTD.ProjectileLab.ProjectileLabMaterials.Opacity(glass,(.34f+.09f*shimmer+.22f*(1-wave))*fade);
        ValleyTD.ProjectileLab.ProjectileLabMaterials.Opacity(edge,.28f+.65f*fade);
    }

    void OnDestroy(){Destroy(facets);Destroy(glass);Destroy(edge);}
}

public sealed class HealingAuraVisual : MonoBehaviour
{
    private LineRenderer ring;
    private Transform cross;
    private readonly LineRenderer[] rays=new LineRenderer[2];
    private float age;
    private readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
    public static HealingAuraVisual Create(Transform parent)
    {
        var go=new GameObject("Paladin healing aura");go.transform.SetParent(parent,false);
        var effect=go.AddComponent<HealingAuraVisual>();effect.ring=go.AddComponent<LineRenderer>();
        effect.ring.useWorldSpace=false;effect.ring.loop=true;effect.ring.positionCount=40;
        effect.ring.sharedMaterial=Resources.Load<Material>("GameplayUnlit");
        effect.ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;effect.ring.receiveShadows=false;
        effect.cross=new GameObject("Healing pulse").transform;
        effect.cross.SetParent(go.transform,false);
        for(int axis=0;axis<2;axis++)
        {
            var stroke=effect.rays[axis]=new GameObject("Gold ray",typeof(LineRenderer)).GetComponent<LineRenderer>();
            stroke.transform.SetParent(effect.cross,false);
            stroke.useWorldSpace=false;stroke.positionCount=2;
            stroke.sharedMaterial=effect.ring.sharedMaterial;
            stroke.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            stroke.startWidth=stroke.endWidth=.035f;
            var d=(axis==0?Vector3.right:Vector3.forward)*.10f;
            stroke.SetPosition(0,-d);stroke.SetPosition(1,d);
            effect.properties.SetColor("_BaseColor",new Color(1.4f,1.18f,.37f));
            stroke.SetPropertyBlock(effect.properties);
        }
        go.SetActive(false);return effect;
    }
    public void Pulse(){age=0;gameObject.SetActive(true);Draw();}
    private void Update()
    {
        age+=Time.deltaTime;if(age>=.65f){gameObject.SetActive(false);return;}Draw();
    }
    private void Draw()
    {
        float t=Mathf.Clamp01(age/.65f),radius=Mathf.Lerp(.14f,.68f,1-(1-t)*(1-t));
        cross.localPosition=Vector3.up*(.57f+.31f*t);
        cross.localScale=Vector3.one*Mathf.Sin(t*Mathf.PI);
        foreach(var ray in rays)ray.widthMultiplier=.04f*Mathf.Sin(t*Mathf.PI);
        var yellow=new Color(1,.83f,.15f,1-t);
        ring.startColor=ring.endColor=yellow;ring.startWidth=ring.endWidth=.064f*(1-t);
        properties.SetColor("_BaseColor",yellow);properties.SetColor("_Color",yellow);ring.SetPropertyBlock(properties);
        for(int i=0;i<40;i++){float angle=i*Mathf.PI/20;ring.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,.06f+t*.10f,Mathf.Sin(angle)*radius));}
    }
}
