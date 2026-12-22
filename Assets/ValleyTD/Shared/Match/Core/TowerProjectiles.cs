using System.Collections.Generic;
using UnityEngine;

namespace ValleyTD.Match
{
    public sealed partial class BoardSimulation
    {
        private void LaunchShot(TowerKind kind, TowerAttack attack, TowerFormDefinition form, int damage, int sourceCell, SimMinion target,
            Vector3 from, Vector3 to,int magic=0)
        {
            var shot = shotPool.Count > 0 ? shotPool.Pop() : new SimShot();
            shot.id = ++shotId;
            shot.kind = kind;
            shot.range = AttackRange(sourceCell);
            shot.attack = attack;
            shot.form = form;
            shot.damage = damage;shot.magicDamage=magic;
            shot.sourceCell = sourceCell;
            bool tracks = TowerStats.TracksProjectileTarget(kind, attack, form);
            shot.targetId = tracks||attack==TowerAttack.Arrow ? target.id : 0;
            shot.trackingTarget = attack==TowerAttack.Arrow||tracks&&attack==TowerAttack.Splash ? target : null;
            shot.from = from;
            shot.to = to;
            shot.duration = TowerStats.ProjectileFlightTime(kind, attack, from, to);
            shot.age = 0f;
            shot.remaining = shot.duration + .6f;
            if (attack == TowerAttack.Pierce)
            {
                if (shot.hits == null) shot.hits = new HashSet<int>();
                else shot.hits.Clear();
            }
            Shots.Add(shot);
        }

        private void AdvanceShots(float dt)
        {
            int expired = 0;
            foreach (var shot in Shots)
            {
                float previous = shot.age;
                shot.age += dt;
                shot.remaining -= dt;
                if (previous < shot.duration)
                {
                    if(shot.attack==TowerAttack.Arrow&&shot.age>=shot.duration)
                    {
                        var victim=shot.trackingTarget;
                        if(victim!=null&&victim.id==shot.targetId&&victim.hp>0&&!ProjectileShielded(victim.position))
                            Damage(victim,shot.damage,shot.sourceCell,shot.form,shot.magicDamage,true);
                    }
                    if (shot.attack == TowerAttack.Pierce) SweepPierce(shot, previous);
                    else if (shot.attack == TowerAttack.Splash && shot.age >= shot.duration) ResolveSplash(shot);
                }
                if (shot.remaining <= 0f)
                {
                    shot.trackingTarget = null;
                    shotPool.Push(shot);
                    expired++;
                }
            }
            // Shots are read in launch order by the presentation and by the damage simulation.
            if (expired > 0) Shots.RemoveAll(shot => shot.remaining <= 0f);
        }

        private void ResolveSplash(SimShot shot)
        {
            float radius = Progression.shardUpgrades.BlastRadius(shot.form,Modifier(shot.sourceCell,UpgradeStat.AreaRadius));
            Vector3 padding = new Vector3(radius, 0f, radius);
            var target = shot.trackingTarget;
            Vector3 center = target != null && target.id == shot.targetId && target.hp > 0 && Minions.Contains(target)
                ? target.position : shot.to;
            if(ProjectileShielded(center)){shot.remaining=0;return;}
            var min = Bucket(center - padding);
            var max = Bucket(center + padding);
            for (int x = min.x; x <= max.x; x++)
            for (int y = min.y; y <= max.y; y++)
                if (spatial.TryGetValue(new Vector2Int(x, y), out var bucket))
                    foreach (var victim in bucket)
                        if (FlatDistanceSquared(victim.position, center) <= radius * radius)
                        {
                            bool secondary=shot.form?.UsesCharge==true&&victim.id!=shot.targetId;
                            int damage=secondary?Mathf.RoundToInt(shot.damage*shot.form.splashDamageFraction):shot.damage;
                            int magic=secondary?Mathf.RoundToInt(shot.magicDamage*shot.form.splashDamageFraction):shot.magicDamage;
                            Damage(victim,damage,shot.sourceCell,shot.form,magic,true);
                        }
        }

        const float FangBodyAllowance = .14f;
        static float FangHitWidth(SimMinion unit) => TowerStats.PierceHalfWidth + Mathf.Min(FangBodyAllowance,unit.groundRadius);

        private void SweepPierce(SimShot shot, float previous)
        {
            Vector3 direction = Vector3.ProjectOnPlane(shot.to - shot.from, Vector3.up);
            float length = direction.magnitude;
            if (length <= .0001f) return;
            direction /= length;
            float start = length * (previous / shot.duration);
            float end = length * Mathf.Clamp01(shot.age / shot.duration);
            Vector3 a = shot.from + direction * start, b = shot.from + direction * end;
            bool fang = shot.kind == TowerKind.FangBallista;
            float width = TowerStats.PierceHalfWidth + (fang ? FangBodyAllowance : 0f);
            Vector3 padding = new Vector3(width, 0f, width);
            var min = Bucket(Vector3.Min(a, b) - padding);
            var max = Bucket(Vector3.Max(a, b) + padding);
            for (int x = min.x; x <= max.x; x++)
            for (int y = min.y; y <= max.y; y++)
                if (spatial.TryGetValue(new Vector2Int(x, y), out var bucket))
                    foreach (var victim in bucket)
                    {
                        Vector3 offset = victim.position - shot.from;
                        float along = Vector3.Dot(offset, direction);
                        float across = offset.x * direction.z - offset.z * direction.x;
                        if (victim.hp > 0 && HexRange.Contains(Definition.Cells[shot.sourceCell].position,victim.position,shot.range) && along >= start && along <= end && Mathf.Abs(across) <= (fang ? FangHitWidth(victim) : width) &&
                            shot.hits.Add(victim.id))
                        {
                            if(ProjectileShielded(victim.position)){shot.remaining=0;return;}
                            Damage(victim,shot.damage,shot.sourceCell,shot.form,shot.magicDamage,true);
                        }
                    }
        }
    }
}
