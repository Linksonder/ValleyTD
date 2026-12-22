using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ModularTower))]
public sealed class ArrowTower : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage = 20;
    [SerializeField, Min(0)] private int range = 2;
    [SerializeField, Min(0.1f)] private float shotsPerSecond = 1f;
    [SerializeField, Min(0.1f)] private float arrowSpeed = 10f;
    private ModularTower tower;
    private TowerWeaponView weapon;
    private ValleyTD.Match.TowerFormDefinition scraplingAttack;
    [SerializeField, Min(0), Tooltip("Number of inner hex rings excluded from targeting.")] private int minimumRange;
    private ValleyTD.Match.TowerFormDefinition Definition=>(tower!=null?tower:GetComponent<ModularTower>()).Stats;
    public int MaximumRange=>Definition?.range??range;
    public int MinimumRange=>Mathf.Clamp(Definition?.minimumRange??minimumRange,0,MaximumRange);
    private EnemyHealth target;
    private float arcaneCharge;private int arcanePulse;
    private TowerIdleMotion chargeMotion;
    private float nextShot;
    private float fangDraw;
    private TowerBuffReceiver buffs;
    public float EffectiveShotsPerSecond=>(Definition!=null?1f/Mathf.Max(.01f,Definition.interval):shotsPerSecond)*(1+(buffs!=null?buffs.AttackSpeedBonus:0));
    public int EffectiveDamage=>Mathf.RoundToInt((Definition?.damage??damage)*(1+(buffs!=null?buffs.DamageBonus:0)));

    private void Awake()
    {
        tower=GetComponent<ModularTower>();chargeMotion=GetComponent<TowerIdleMotion>();weapon=GetComponent<TowerWeaponView>();buffs=TowerBuffReceiver.Ensure(gameObject);
        var kind=TowerIdentity.Read(tower);
        if(kind==ValleyTD.Match.TowerKind.ScraplingBoomcannon||kind==ValleyTD.Match.TowerKind.ScraplingSawspitter)
            scraplingAttack=new ValleyTD.Match.TowerProgressionSettings().Find(kind);
    }

    private bool InRange(EnemyHealth enemy)
    {
        if (enemy == null || !enemy.IsAlive) return false;
        return TowerRange.Contains(transform,enemy.transform.position,MaximumRange,MinimumRange);
    }

    private void Update()
    {
        if(buffs!=null&&buffs.IsStunned){nextShot=Time.time;return;}
        bool weaver=Definition?.attack==ValleyTD.Match.TowerAttack.RunePulse;
        if(weaver)UpdateRuneWaves(Time.deltaTime);
        bool arcane=weaver||Definition?.kind==ValleyTD.Match.TowerKind.ArcaneBurst;
        if (arcane||!InRange(target))
        {
            target = null;
            float nearest = float.PositiveInfinity;
            foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
            {
                if (!InRange(enemy)) continue;
                float distance = (enemy.transform.position - transform.position).sqrMagnitude;
                if(arcane&&target!=null&&(enemy.CurrentHealth<target.CurrentHealth||enemy.CurrentHealth==target.CurrentHealth&&distance>=nearest))continue;
                if(!arcane&&distance>=nearest)continue;
                nearest = distance;
                target = enemy;
            }
        }
        if (weapon != null) weapon.Step(Time.deltaTime);
        if(target==null)
        {
            if(fangDraw>0){weapon?.Draw(0);fangDraw=0;}
            nextShot=Time.time;arcaneCharge=0;chargeMotion?.SetCharge(0,arcanePulse);return;
        }
        if (weapon != null)
        {
            weapon.Aim(target.transform.position);
        }
        if(arcane)
        {
            arcaneCharge+=Time.deltaTime*(1+(buffs!=null?buffs.AttackSpeedBonus:0))/Mathf.Max(.1f,Definition.chargeDuration);
            chargeMotion?.SetCharge(Mathf.Clamp01(arcaneCharge),arcanePulse);
            if(arcaneCharge<1)return;
            arcaneCharge=0;arcanePulse++;chargeMotion?.SetCharge(0,arcanePulse);
        }
        else if(Definition?.kind==ValleyTD.Match.TowerKind.FangBallista && weapon!=null)
        {
            if(Time.time < nextShot - weapon.DrawDuration)return;
            fangDraw+=Time.deltaTime;
            weapon.Draw(fangDraw);
            if(fangDraw<weapon.DrawDuration || Time.time<nextShot)return;
        }
        else if(Time.time<nextShot)return;
        if(weaver){EmitRuneWave();return;}
        if(weapon!=null&&weapon.UsesSmoothAim&&!weapon.IsAimed)return;
        Vector3 origin = arcane&&tower.ProjectileMuzzle!=null?tower.ProjectileMuzzle.position:weapon != null && weapon.Muzzle != null ? weapon.Muzzle.position :
            tower.OccupantSocket != null ? tower.OccupantSocket.position + Vector3.up * .15f : transform.position + Vector3.up * 1.15f;
        ArrowProjectile.Launch(origin, target, EffectiveDamage, arrowSpeed, transform, Definition??scraplingAttack);
        if(fangDraw>0){nextShot=Time.time;fangDraw=0;}
        weapon?.PlayShot();
        float interval=1f/Mathf.Max(.1f,EffectiveShotsPerSecond);
        nextShot=nextShot>Time.time-interval?nextShot+interval:Time.time+interval;
    }

    sealed class StandaloneRuneWave
    {
        public GameObject root;public LineRenderer cyan,gold;public Vector3 center;public float age,radius,duration;
        public int damage,stacks;public readonly System.Collections.Generic.HashSet<EnemyHealth> hit=new System.Collections.Generic.HashSet<EnemyHealth>();
    }
    readonly System.Collections.Generic.List<StandaloneRuneWave> runeWaves=new System.Collections.Generic.List<StandaloneRuneWave>();
    Material runeWaveMaterial,goldWaveMaterial;
    void EmitRuneWave()
    {
        if(runeWaveMaterial==null){runeWaveMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(.12f,1.4f,1.6f)};goldWaveMaterial=new Material(runeWaveMaterial){color=new Color(1,.8f,.3f)};}
        var root=new GameObject("Rune Weaver contact wave");root.layer=gameObject.layer;root.transform.SetParent(transform,false);
        LineRenderer Ring(string name,Material material)
        {
            var go=new GameObject(name,typeof(LineRenderer));go.layer=gameObject.layer;go.transform.SetParent(root.transform,false);var line=go.GetComponent<LineRenderer>();
            line.sharedMaterial=material;line.useWorldSpace=true;line.loop=true;line.positionCount=48;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;return line;
        }
        var center=transform.TransformPoint(Vector3.up*1.4f);
        var wave=new StandaloneRuneWave{root=root,center=center,radius=ValleyTD.Match.HexRange.WorldReach(MaximumRange),duration=Definition.pulseDuration,damage=Definition.runeDamage,stacks=Definition.maxRuneStacks};
        wave.cyan=Ring("Cyan wave",runeWaveMaterial);wave.gold=Ring("Gold edge",goldWaveMaterial);
        for(int p=0;p<48;p++){wave.cyan.SetPosition(p,center);wave.gold.SetPosition(p,center);}runeWaves.Add(wave);
    }
    void UpdateRuneWaves(float dt)
    {
        for(int i=runeWaves.Count-1;i>=0;i--)
        {
            var wave=runeWaves[i];float inner=wave.radius*Mathf.Clamp01(wave.age/wave.duration);wave.age+=dt;
            float t=Mathf.Clamp01(wave.age/wave.duration),outer=wave.radius*t;
            foreach(var enemy in EnemyHealth.ActiveEnemies)
            {
                if(enemy==null||!enemy.IsAlive||wave.hit.Contains(enemy))continue;
                var offset=enemy.transform.position-wave.center;offset.y=0;float distance=offset.magnitude;
                if(distance-.15f>outer||distance+.15f<inner)continue;
                wave.hit.Add(enemy);enemy.ApplyRune(wave.damage,wave.stacks);
            }
            float fade=Mathf.Clamp01((1-t)*4);wave.cyan.startWidth=wave.cyan.endWidth=.23f*fade;wave.gold.startWidth=wave.gold.endWidth=.07f*fade;
            for(int p=0;p<48;p++){float angle=p*Mathf.PI*2/48;var direction=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));wave.cyan.SetPosition(p,wave.center+direction*outer);wave.gold.SetPosition(p,wave.center+Vector3.up*.025f+direction*Mathf.Max(0,outer-wave.radius*.045f));}
            if(t>=1){Destroy(wave.root);runeWaves.RemoveAt(i);}
        }
    }
    void OnDisable(){arcaneCharge=0;foreach(var wave in runeWaves)if(wave.root!=null)Destroy(wave.root);runeWaves.Clear();}
    void OnDestroy(){if(runeWaveMaterial!=null)Destroy(runeWaveMaterial);if(goldWaveMaterial!=null)Destroy(goldWaveMaterial);}
}
