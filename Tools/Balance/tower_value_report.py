"""Read shipped tower assets and report idealized value at an explicit crowd density."""
import argparse, csv, math
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--csv',required=True);p.add_argument('--markdown');p.add_argument('--units-per-hex',type=float,default=5);p.add_argument('--pack-cap',type=float,default=5);args=p.parse_args()
root=Path(__file__).resolve().parents[2]
area=3*math.sqrt(3)/2;density=args.units_per_hex/area
rows=[]
for file in (root/'Assets/ValleyTD/Shared/Resources/Towers/Roster/Definitions').glob('*.asset'):
    d={line.strip().split(': ',1)[0]:line.strip().split(': ',1)[1] for line in file.read_text(encoding='utf-8').splitlines() if line.startswith('    ') and ': ' in line}
    attack=int(d['attack']);interval=float(d['interval']);price=int(d['price']);raw=int(d['damage'])/interval
    hits=max(1,density*math.pi*float(d['splashRadius'])**2) if attack==2 else max(1,density*.44*float(d['range'])) if attack==1 else 1
    support=int(d['blessingDamage'])/interval if attack==4 else 0
    row=dict(trait=['Justicars','Wildfang','Runekeepers','Sporeborn'][int(d['trait'])],tier=int(d['tier']),tower=d['name'],gold=price,attack=['Arrow','Pierce','Splash','Beam','Support'][attack],damage=int(d['damage']),interval=interval,range=float(d['range']),targets_est=round(hits,3),single_dps=round(raw,3),dense_dps=round(raw*hits,3),dense_dps_per_gold=round(raw*hits/price,3),five_unit_pack_dps=round(raw*min(hits,args.pack_cap),3),five_unit_pack_dps_per_gold=round(raw*min(hits,args.pack_cap)/price,3),support_single_bonus_dps=round(support,3))
    rows.append(row)
rows.sort(key=lambda r:(r['trait'],r['tier'],r['tower']))
out=Path(args.csv);out.parent.mkdir(parents=True,exist_ok=True)
with out.open('w',newline='',encoding='utf-8')as f:
    writer=csv.DictWriter(f,fieldnames=rows[0]);writer.writeheader();writer.writerows(rows)
if args.markdown:
    lines=['# Tower DPS / gold comparison','',f'Level 1 tower stats. Density: **{args.units_per_hex:g} units per hex**. A radius-1 hex has area {area:.3f}; density is {density:.3f} units per square unit.','',
    'Splash hits = density × pi × radius². Piercing hits = density × range × 0.44 (the implemented full line width). Both have a minimum of one target. The pack column caps that estimate at five creatures. Single-target arrows and beams always hit one.','',
    'These are idealized capacity estimates, not measured combat DPS: terrain occupancy, overkill, cooldown timing, target changes, crowd blocking and slow effects alter real outcomes. Large splash circles need multiple crowded hexes to reach their dense estimate. No shard-level damage multipliers are included. Support is separate; do not rank its zero direct DPS as zero value.','',
    '| Trait | Tier | Tower | Gold | Single DPS | Est. hits | Dense DPS | Dense DPS/gold | 5-unit pack DPS/gold |','|---|---:|---|---:|---:|---:|---:|---:|---:|']
    for r in rows:
        lines.append(f"| {r['trait']} | {r['tier']} | {r['tower']} | {r['gold']} | {r['single_dps']:.1f} | {r['targets_est']:.1f} | {r['dense_dps']:.1f} | {r['dense_dps_per_gold']:.2f} | {r['five_unit_pack_dps_per_gold']:.2f} |")
        if r['attack']=='Support':support=r
    lines+=['',f"{support['tower']}: no direct attack. Its actual benefit is +{support['support_single_bonus_dps']:.1f} bonus DPS to a single-target ally if each blessing is consumed on time. Splash/piercing allies can multiply that bonus by the number they hit; unused or overlapping blessings reduce it."]
    Path(args.markdown).write_text('\n'.join(lines)+'\n',encoding='utf-8')
print(f'{len(rows)} towers exported; density={args.units_per_hex:g}/hex, pack cap={args.pack_cap:g}')
