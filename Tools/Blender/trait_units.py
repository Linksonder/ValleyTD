"""Build the three first affinity units using the soldier's low-poly helpers."""
import importlib.util
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
for key,icon in [('RunekeeperMage','runekeeper_mage'),('ScraplingRunner','scrapling_runner'),('SporebornForager','sporeborn_forager'),('JusticarPaladin','justicar_paladin'),('ScraplingBomber','scrapling_bomber'),('SporebornWizard','sporeborn_wizard'),('WildfangWolf','wildfang_wolf'),('JusticarKnight','justicar_knight'),('RunekeeperGuardian','runekeeper_guardian'),('WildfangBear','wildfang_bear')]:
    if '--unit' in sys.argv and key!=sys.argv[sys.argv.index('--unit')+1]:continue
    spec=importlib.util.spec_from_file_location('unit_art',HERE/'justicar_soldier.py')
    art=importlib.util.module_from_spec(spec);spec.loader.exec_module(art)
    box,prism,mat=art.box,art.prism,art.material
    out=art.ROOT/'Assets/ValleyTD/Shared/Monsters'/key;out.mkdir(parents=True,exist_ok=True)
    gold,blue,brown,dark=art.gold,art.blue,art.leather,art.dark
    skin=mat('Runner lime skin',(.37,.54,.025))
    cream=mat('Forager cream',(.95,.63,.24))
    pink=mat('Forager purple cap',(.46,.035,.28))
    leaf=mat('Forager leaves',(.3,.43,.015))
    red=mat('Runner red scarf',(.61,.065,.018))
    glow=mat('Mage cyan crystal',(.035,.55,.95))
    yellow=mat('Forager eyes',(1,.78,.015))
    for m in [glow,yellow]:
        bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Emission Color'].default_value=m.diffuse_color;bs.inputs['Emission Strength'].default_value=.6
    def ico(name,loc,scale,material,group='Body'):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=loc)
        o=bpy.context.object;o.name=name;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        o.data.materials.append(material);art.groups.setdefault(group,[]).append(o);return o
    def cylinder(name,loc,radius,depth,material,group='Body',axis=None):
        bpy.ops.mesh.primitive_cylinder_add(vertices=10,radius=radius,depth=depth,location=loc)
        o=bpy.context.object;o.name=name
        if axis:o.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler()
        o.data.materials.append(material);art.groups.setdefault(group,[]).append(o);return o
    def diamond(cx,z,size,y,material):
        prism('Rune diamond',[(cx,z+size),(cx+size,z),(cx,z-size),(cx-size,z)],y,.025,material)
    short=key not in ('RunekeeperMage','JusticarPaladin')
    hip=.48 if short else .66
    if key not in ('WildfangWolf','WildfangBear','JusticarKnight','RunekeeperGuardian'):
        for side in [-1,1]:
            g='LeftLeg' if side<0 else 'RightLeg';x=side*.16
            box('Trouser',(x,0,hip-.12),(.23,.25,.27),brown,g,.04)
            box('Boot',(x,-.08,.12),(.25,.36,.22),cream if key=='RunekeeperMage' else brown,g,.04)
    if key=='RunekeeperGuardian':
        stone=mat('Guardian stone',(.24,.18,.14))
        edge=mat('Guardian light stone',(.43,.34,.27))
        ico('Golem core',(0,0,1.08),(.57,.35,.64),stone)
        box('Stone chest',(0,-.10,1.21),(.68,.40,.48),edge,bevel=.10)
        box('Gold belt',(0,-.02,.86),(.77,.49,.11),gold)
        box('Stone head',(0,0,1.82),(.51,.43,.43),edge,bevel=.085)
        box('Shadow face',(0,-.22,1.79),(.34,.035,.23),dark,bevel=.03)
        for side in [-1,1]:
            box('Glowing cyan eye',(side*.105,-.25,1.86),(.12,.02,.08),glow,bevel=.007)
            group='LeftArm' if side<0 else 'RightArm';x=side*.62
            ico('Stone upper arm',(x,0,1.24),(.25,.28,.36),stone,group)
            box('Shoulder gold',(x,0,1.60),(.52,.49,.21),gold,group,.065)
            box('Shoulder navy',(x,-.01,1.68),(.44,.42,.25),blue,group,.075)
            prism('Shoulder rune',[(x,1.79),(x+.11,1.68),(x,1.57),(x-.11,1.68)],-.25,.02,glow,group)
            prism('Rune inset',[(x,1.74),(x+.055,1.68),(x,1.62),(x-.055,1.68)],-.275,.02,blue,group)
            box('Gold bracer',(side*.70,-.06,.97),(.42,.44,.27),gold,group,.06)
            box('Stone fist',(side*.72,-.12,.73),(.40,.42,.39),edge,group,.085)
            for i in [-1,0,1]:box('Stone knuckle',(side*.72+i*.10,-.33,.75),(.085,.075,.17),stone,group,.015)
            group='LeftLeg' if side<0 else 'RightLeg'
            ico('Stone thigh',(side*.25,0,.62),(.23,.26,.30),stone,group)
            box('Stone shin',(side*.27,-.015,.35),(.29,.32,.29),edge,group,.055)
            box('Golem foot',(side*.28,-.10,.14),(.40,.46,.24),edge,group,.045)
        prism('Golem tabard trim',[(-.21,.86),(.21,.86),(.21,.46),(0,.35),(-.21,.46)],-.30,.04,gold)
        prism('Golem tabard navy',[(-.16,.83),(.16,.83),(.16,.49),(0,.41),(-.16,.49)],-.33,.025,blue)
        diamond(0,.63,.10,-.36,gold);diamond(0,.63,.05,-.39,blue)
        box('Crystal plinth',(0,.17,2.01),(.40,.35,.16),edge,bevel=.045)
        ico('Back cyan crystal',(0,.17,2.29),(.17,.17,.34),glow)
        prism('Back banner trim',[(-.24,1.80),(.24,1.80),(.24,.90),(0,.76),(-.24,.90)],.31,.04,gold)
        prism('Back banner navy',[(-.19,1.77),(.19,1.77),(.19,.94),(0,.82),(-.19,.94)],.355,.02,blue)
    elif key=='JusticarKnight':
        ivory=mat('Knight ivory horse',(.66,.53,.44))
        mane=mat('Knight pale mane',(.88,.74,.57))
        hoof=mat('Knight hooves',(.12,.07,.045))
        ico('Horse body',(0,.10,.95),(.36,.72,.35),ivory)
        ico('Horse chest',(0,-.43,1.02),(.34,.35,.40),ivory)
        ico('Horse rump',(0,.58,.93),(.36,.35,.36),ivory)
        neck=ico('Proud horse neck',(0,-.58,1.36),(.23,.27,.52),ivory);neck.rotation_euler.x=-.25
        head=ico('Horse head',(0,-.85,1.63),(.22,.37,.28),ivory);head.rotation_euler.x=.30
        ico('Horse muzzle',(0,-1.12,1.41),(.20,.20,.17),mane)
        for side in [-1,1]:
            x=side*.16
            prism('Horse ear',[(x-.065,1.80),(x,2.01),(x+.065,1.80)],-.80,.08,ivory)
            ico('Horse eye',(side*.205,-.99,1.65),(.025,.045,.03),dark)
            for front in [False,True]:
                g=('LeftArm' if side<0 else 'RightArm') if front else ('LeftLeg' if side<0 else 'RightLeg')
                y=-.46 if front else .59;x=side*.25
                ico('Horse upper leg',(x,y,.67),(.13,.16,.29),ivory,g)
                box('Horse shin',(x,y-.025,.34),(.13,.15,.36),ivory,g,.025)
                box('Dark hoof',(x,y-.055,.105),(.18,.23,.17),hoof,g,.02)
            # Gold-trimmed blue caparison on each flank.
            panel=box('Flank gold cloth',(side*.355,.13,.82),(.04,.93,.58),gold,bevel=.015)
            panel=box('Flank navy cloth',(side*.38,.13,.84),(.025,.84,.48),blue,bevel=.01)
            # Mounted rider's bent legs stay with the torso while the horse walks.
            box('Rider thigh',(side*.33,.03,1.39),(.23,.37,.23),art.steel,bevel=.04)
            box('Rider knee',(side*.42,-.10,1.22),(.19,.22,.21),art.steel,bevel=.045)
            box('Rider boot',(side*.44,-.06,1.00),(.18,.28,.25),brown,bevel=.035)
            box('Gold shoulder',(side*.34,.02,1.94),(.31,.36,.15),gold,bevel=.04)
            box('Steel shoulder',(side*.34,.02,2.01),(.27,.31,.18),art.steel,bevel=.05)
            box('Arm',(side*.38,-.035,1.77),(.20,.25,.27),art.steel,bevel=.035)
            box('Glove',(side*.36,-.17,1.59),(.17,.22,.16),brown,bevel=.025)
        box('Saddle',(0,.04,1.23),(.53,.48,.12),brown,bevel=.025)
        box('Rider torso',(0,.03,1.74),(.50,.34,.47),blue,bevel=.065)
        box('Rider gold belt',(0,-.01,1.51),(.53,.38,.085),gold)
        art.star(0,1.79,.12,-.16)
        box('Knight helmet',(0,.015,2.20),(.44,.39,.43),art.steel,bevel=.075)
        box('Helmet dark slit',(0,-.19,2.24),(.32,.03,.075),dark,bevel=.005)
        box('Knight gold brow',(0,-.205,2.30),(.38,.045,.065),gold,bevel=.01)
        box('Knight nose guard',(0,-.22,2.16),(.055,.04,.28),gold,bevel=.005)
        box('Knight crest',(0,.015,2.46),(.065,.30,.15),gold,bevel=.015)
        # Spear and Justicar standard, held beside the rider.
        cylinder('Standard pole',(-.48,-.17,1.76),.032,2.50,brown)
        for z in [.54,2.81]:cylinder('Standard gold collar',(-.48,-.17,z),.055,.09,gold)
        ico('Spear point',(-.48,-.17,3.10),(.10,.10,.22),gold)
        prism('Banner gold',[(-.46,2.91),(.30,2.87),(.21,2.63),(.32,2.39),(-.46,2.40)],-.18,.035,gold)
        prism('Banner navy',[(-.43,2.87),(.23,2.83),(.15,2.63),(.24,2.44),(-.43,2.44)],-.205,.02,blue)
        art.star(-.09,2.66,.15,-.235)
        box('Horse nose band',(0,-1.19,1.48),(.39,.055,.10),blue,bevel=.01)
        cylinder('Gold collar',(0,-.55,1.02),.36,.10,gold,axis=(0,-1,.3))
        for i in range(4):
            ico('Pale mane',(0,-.38+i*.12,1.46-i*.11),(.10,.15,.19),mane)
        tail=ico('Horse tail',(0,.94,.85),(.13,.18,.38),mane);tail.rotation_euler.x=-.35
        prism('Chest cloth gold',[(-.28,1.0),(.28,1.0),(.30,.65),(0,.50),(-.30,.65)],-.63,.04,gold)
        prism('Chest cloth blue',[(-.23,.97),(.23,.97),(.25,.68),(0,.56),(-.25,.68)],-.66,.02,blue)
        art.star(0,.78,.12,-.69)
    elif key in ('WildfangWolf','WildfangBear'):
        fur=mat('Beast fur',(.20,.075,.025) if key=='WildfangBear' else (.20,.15,.20))
        lightfur=mat('Beast pale fur',(.55,.28,.10) if key=='WildfangBear' else (.73,.55,.31))
        midfur=mat('Beast mane',(.31,.12,.04) if key=='WildfangBear' else (.31,.23,.29))
        black=mat('Wolf nose',(.025,.018,.025))
        ico('Long wolf body',(0,.10,.69),(.34,.66,.30),fur)
        ico('Powerful chest',(0,-.35,.76),(.39,.36,.44),midfur)
        ico('Haunches',(0,.52,.65),(.35,.34,.31),fur)
        ico('Pale chest',(0,-.52,.62),(.26,.17,.28),lightfur)
        ico('Wolf head',(0,-.66,1.08),(.30,.30,.32),fur)
        ico('Forehead',(0,-.78,1.19),(.24,.22,.20),midfur)
        box('Pale muzzle',(0,-.96,.98),(.33,.37,.20),lightfur,bevel=.06)
        box('Open mouth',(0,-1.13,.91),(.27,.055,.10),black,bevel=.01)
        box('Lower jaw',(0,-1.025,.84),(.27,.26,.075),lightfur,bevel=.02)
        ico('Black nose',(0,-1.17,1.00),(.12,.06,.065),black)
        for side in [-1,1]:
            if key=='WildfangBear':
                ico('Rounded bear ear',(side*.26,-.64,1.35),(.12,.095,.13),fur)
                ico('Inner bear ear',(side*.26,-.72,1.35),(.075,.025,.075),lightfur)
            else:
                prism('Pointed wolf ear',[(side*.08,1.28),(side*.25,1.61),(side*.31,1.25)],-.68,.14,fur)
                prism('Inner ear',[(side*.12,1.29),(side*.24,1.52),(side*.265,1.28)],-.705,.025,lightfur)
            box('Amber eye',(side*.17,-.91,1.16),(.085,.04,.055),yellow,bevel=.005)
            box('Eye pupil',(side*.17,-.937,1.16),(.018,.012,.05),black,bevel=.002)
            brow=box('Wolf brow',(side*.18,-.91,1.21),(.18,.075,.055),midfur,bevel=.01);brow.rotation_euler.y=side*-.20
            for i in range(3):
                x=side*(.21+i*.055);z=1.12-i*.105
                prism('Ruff tuft',[(x-side*.11,z+.11),(x+side*.17,z+.035),(x,z-.10)],-.68+i*.045,.17,midfur if i==0 else lightfur)
            prism('Upper fang',[(side*.09-.027,.96),(side*.09+.027,.96),(side*.09,.86)],-1.165,.035,cream)
            prism('Lower fang',[(side*.095-.018,.865),(side*.095+.018,.865),(side*.095,.92)],-1.15,.025,cream)
            for front in [False,True]:
                group=('LeftArm' if side<0 else 'RightArm') if front else ('LeftLeg' if side<0 else 'RightLeg')
                y=-.38 if front else .48;x=side*.25
                ico('Upper leg',(x,y,.51),(.145,.19,.28),fur,group)
                box('Pale shin',(x,y-.025,.28),(.16,.18,.30),lightfur,group,.025)
                box('Wolf paw',(x,y-.12,.105),(.22,.31,.16),lightfur,group,.035)
                for toe in [-1,0,1]:ico('Claw',(x+toe*.06,y-.265,.10),(.022,.055,.035),black,group)
        # Red collar and three ivory fangs make the Wildfang affiliation visible.
        box('Red collar',(0,-.43,.88),(.61,.18,.17),red,bevel=.045)
        for x in [-.20,0,.20]:
            cylinder('Collar gold ring',(x,-.55,.84),.043,.05,gold,axis=(0,-1,0))
            prism('Collar fang',[(x-.045,.81),(x+.045,.81),(x,.59)],-.56,.05,cream)
        if key=='WildfangWolf':
            tail=ico('Bushy tail',(0,.97,.91),(.22,.43,.22),midfur);tail.rotation_euler.x=-.45
            ico('Ivory tail tip',(0,1.25,1.07),(.17,.24,.14),lightfur)
        else:
            ico('Bear shoulder hump',(0,.05,.97),(.43,.56,.27),midfur)
            box('Bear roaring mouth',(0,-1.16,.87),(.35,.07,.22),dark,bevel=.03)
            for side in [-1,1]:
                for y in [-.38,.48]:cylinder('Bear leg band',(side*.25,y,.35),.17,.09,gold,'LeftArm' if side<0 and y<0 else 'RightArm' if y<0 else 'LeftLeg' if side<0 else 'RightLeg')
                ico('Shoulder skull',(side*.35,.03,1.10),(.16,.22,.11),cream)
                for dy in [-.07,.04]:ico('Skull eye',(side*.46,dy,1.12),(.025,.045,.04),dark)
                stripe=box('Red war paint',(side*.19,-.94,1.22),(.075,.035,.22),red,bevel=.008);stripe.rotation_euler.y=side*.4
        for i in range(3):
            prism('Back mane',[(-.15,.94+i*.025),(0,1.15+i*.02),(.15,.94+i*.025)],-.25+i*.20,.13,midfur)
    elif key=='JusticarPaladin':
        box('Armored torso',(0,0,1.02),(.58,.39,.56),blue,bevel=.075)
        box('Chest tabard',(0,-.22,1.03),(.22,.045,.45),cream,bevel=.008)
        art.star(0,1.12,.105,-.255)
        box('Gold belt',(0,-.015,.77),(.63,.43,.105),gold)
        box('Gold buckle',(0,-.265,.77),(.17,.06,.12),gold)
        prism('Tabard gold',[(-.21,.77),(.21,.77),(.23,.36),(-.23,.36)],-.25,.04,gold)
        prism('Tabard cream',[(-.16,.75),(.16,.75),(.18,.40),(-.18,.40)],-.28,.025,cream)
        art.star(0,.54,.105,-.315)
        prism('Cape trim',[(-.32,1.30),(.32,1.30),(.46,.35),(0,.27),(-.46,.35)],.22,.07,gold)
        prism('Blue cape',[(-.27,1.28),(.27,1.28),(.39,.40),(0,.33),(-.39,.40)],.295,.025,blue)
        # Back heraldry faces outward on the cape.
        art.star(0,.86,.24,.325)
        box('Helmet',(0,0,1.57),(.49,.41,.46),art.steel,bevel=.085)
        box('Gold faceplate',(0,-.20,1.54),(.43,.055,.32),gold,bevel=.04)
        box('Black visor',(0,-.24,1.61),(.35,.03,.075),dark,bevel=.008)
        box('Faceplate slit',(0,-.245,1.47),(.026,.035,.16),dark,bevel=.002)
        box('Gold crest',(0,0,1.83),(.07,.34,.15),gold,bevel=.02)
        for side in [-1,1]:
            g='LeftArm' if side<0 else 'RightArm';x=side*.41
            box('Pauldron gold',(x,0,1.30),(.38,.39,.22),gold,g,.065)
            box('Pauldron navy',(x,-.025,1.37),(.32,.33,.23),blue,g,.06)
            box('Arm',(x,0,1.06),(.23,.28,.31),art.steel,g,.045)
            box('Bracer',(x,-.04,.87),(.26,.31,.20),art.steel,g,.035)
            box('Glove',(x,-.07,.72),(.21,.25,.19),brown,g,.03)
            box('Greave',(side*.16,-.03,.34),(.25,.30,.29),art.steel,'LeftLeg' if side<0 else 'RightLeg',.045)
        cylinder('Hammer shaft',(-.49,-.13,.91),.046,1.40,brown,'LeftArm')
        for z in [.23,1.43]:cylinder('Hammer collar',(-.49,-.13,z),.075,.11,gold,'LeftArm')
        box('Warhammer head',(-.49,-.13,1.61),(.62,.32,.38),art.steel,'LeftArm',.065)
        box('Hammer gold face',(-.49,-.31,1.61),(.35,.055,.34),gold,'LeftArm',.035)
        # Four-point emblem on the hammer joins the same animated arm.
        before=len(art.groups['Body']);art.star(-.49,1.61,.12,-.36)
        art.groups['LeftArm'].extend(art.groups['Body'][before:]);del art.groups['Body'][before:]
        bpy.ops.mesh.primitive_torus_add(major_segments=24,minor_segments=6,location=(0,0,2.02),major_radius=.23,minor_radius=.017)
        o=bpy.context.object;o.name='Golden halo';o.data.materials.append(gold);art.groups['Body'].append(o)
    elif key=='RunekeeperMage':
        box('Robe',(0,0,.91),(.52,.34,.58),brown,bevel=.07)
        prism('Cape gold',[(-.3,1.26),(.3,1.26),(.43,.42),(0,.32),(-.43,.42)],.19,.07,gold)
        prism('Cape navy',[(-.25,1.24),(.25,1.24),(.37,.46),(0,.38),(-.37,.46)],.265,.025,blue)
        box('Belt',(0,0,.70),(.56,.39,.09),gold)
        prism('Tabard trim',[(-.18,.72),(.18,.72),(.17,.37),(0,.29),(-.17,.37)],-.23,.035,gold)
        prism('Tabard navy',[(-.14,.70),(.14,.70),(.13,.41),(0,.35),(-.13,.41)],-.26,.02,blue)
        diamond(0,.52,.085,-.29,gold);diamond(0,.52,.047,-.32,blue)
        ico('Hood back',(0,.04,1.48),(.34,.28,.4),blue)
        prism('Hood gold opening',[(-.32,1.38),(0,1.88),(.32,1.38),(.23,1.23),(-.23,1.23)],-.24,.075,gold)
        prism('Hood blue opening',[(-.27,1.39),(0,1.82),(.27,1.39),(.19,1.29),(-.19,1.29)],-.28,.03,blue)
        prism('Shadow face',[(-.19,1.4),(0,1.70),(.19,1.4),(.13,1.3),(-.13,1.3)],-.315,.025,dark)
        for side in [-1,1]:
            box('Cyan eye',(side*.075,-.35,1.46),(.065,.02,.075),glow,bevel=.005)
            g='LeftArm' if side<0 else 'RightArm';x=side*.38
            box('Sleeve',(x,0,1.02),(.25,.30,.34),blue,g,.06)
            box('Shoulder gold',(x,0,1.22),(.32,.33,.15),gold,g,.045)
            box('Hand',(x,-.10,.82),(.17,.22,.19),cream,g,.035)
        cylinder('Staff',(.48,-.10,.90),.037,1.55,brown,'RightArm')
        for z in [.21,1.55,1.64]:cylinder('Staff gold collar',(.48,-.10,z),.07,.08,gold,'RightArm')
        ico('Staff crystal',(.48,-.10,1.91),(.13,.12,.25),glow,'RightArm')
        for side in [-1,1]:
            box('Staff prong',(.48+side*.17,-.1,1.91),(.065,.09,.26),gold,'RightArm',.015)
    elif key in ('ScraplingRunner','ScraplingBomber'):
        box('Vest',(0,0,.70),(.46,.31,.40),brown,bevel=.055)
        box('Backpack',(0,.26,.80),(.43,.25,.39),brown,bevel=.05)
        box('Pack clasp',(0,.405,.84),(.46,.06,.10),art.steel)
        ico('Goblin head',(0,-.015,1.19),(.33,.27,.33),skin)
        box('Muzzle',(0,-.23,1.08),(.30,.16,.17),skin,bevel=.05)
        box('Mouth',(0,-.32,1.10),(.26,.025,.11),dark,bevel=.01)
        for side in [-1,1]:
            prism('Pointed ear',[(side*.22,1.30),(side*.63,1.42),(side*.36,1.08)],-.015,.12,skin)
            box('Eye',(side*.12,-.242,1.29),(.12,.025,.055),yellow,bevel=.004)
            brow=box('Angry brow',(side*.12,-.27,1.33),(.15,.03,.035),skin,bevel=.006);brow.rotation_euler.y=side*-.22
            for dx in [.07,.12]:prism('Fang',[(side*dx-.025,1.15),(side*dx+.025,1.15),(side*dx,1.09)],-.345,.025,cream)
            cylinder('Goggle rim',(side*.15,-.15,1.48),.12,.08,art.steel,axis=(0,-1,.3))
            cylinder('Goggle glass',(side*.15,-.196,1.495),.083,.015,dark,axis=(0,-1,.3))
            g='LeftArm' if side<0 else 'RightArm';x=side*.33
            if key=='ScraplingBomber':
                box('Raised arm',(side*.36,0,1.30),(.17,.20,.53),skin,g,.04)
                box('Raised glove',(side*.43,-.02,1.63),(.21,.23,.20),brown,g,.035)
            else:
                box('Arm',(x,-.015,.71),(.17,.19,.28),skin,g,.04)
                box('Wrist wrap',(x,-.05,.60),(.18,.21,.08),brown,g,.02)
                box('Fist',(x,-.11,.53),(.20,.22,.17),skin,g,.035)
        prism('Scarf',[(-.23,.99),(.23,.99),(0,.76)],-.20,.045,red)
        prism('Head scarf tail',[(.20,1.47),(.59,1.55),(.41,1.34)],.18,.035,red)
        box('Belt',(0,-.02,.52),(.47,.35,.075),brown)
        box('Buckle',(0,-.21,.52),(.12,.04,.09),gold,bevel=.01)
        if key=='ScraplingBomber':
            bomb=mat('Bomber dark iron',(.075,.035,.038),.3)
            ico('Huge faceted bomb',(0,.015,2.13),(.65,.60,.65),bomb)
            cylinder('Bomb fuse socket',(0,.015,2.76),.105,.12,art.steel)
            for i in range(5):
                ico('Curved fuse',(i*.045,.015,2.84+math.sin(i*.25)*.09),(.035,.035,.045),gold)
            art.star(.23,2.91,.105,-.01)
            # Brass gear emblem on the front of the bomb.
            cylinder('Gear emblem',(0,-.565,2.16),.20,.025,gold,axis=(0,-1,0))
            cylinder('Gear center',(0,-.587,2.16),.105,.015,bomb,axis=(0,-1,0))
            for i in range(8):
                a=i*math.pi/4
                tooth=box('Gear tooth',(math.sin(a)*.205,-.57,2.16+math.cos(a)*.205),(.075,.04,.075),gold,bevel=.005)
                tooth.rotation_euler.y=a
    else:
        box('Forager body',(0,0,.65),(.46,.34,.39),brown,bevel=.065)
        ico('Forager head',(0,0,1.03),(.31,.27,.28),brown)
        for side in [-1,1]:
            ico('Glowing eye',(side*.115,-.28,1.12),(.053,.028,.08),yellow)
            g='LeftArm' if side<0 else 'RightArm';x=side*.34
            box('Arm',(x,0,.64),(.18,.22,.23),brown,g,.035)
            ico('Hand',(x,-.06,.51),(.13,.14,.14),cream,g)
        # Faceted mushroom dome with a dark underside and cream spots.
        rings=[(.57,1.16),(.60,1.24),(.46,1.46),(.27,1.65),(.06,1.72)]
        verts=[];n=16
        for radius,z in rings:
            verts += [(math.cos(i*2*math.pi/n)*radius,math.sin(i*2*math.pi/n)*radius,z+.19) for i in range(n)]
        faces=[tuple(range(n-1,-1,-1))]
        for ring in range(len(rings)-1):
            for i in range(n):faces.append((ring*n+i,ring*n+(i+1)%n,(ring+1)*n+(i+1)%n,(ring+1)*n+i))
        faces.append(tuple((len(rings)-1)*n+i for i in range(n)))
        mesh=bpy.data.meshes.new('Mushroom cap');mesh.from_pydata(verts,[],faces);mesh.update()
        o=bpy.data.objects.new('Purple mushroom cap',mesh);bpy.context.collection.objects.link(o);o.data.materials.append(pink);art.groups.setdefault('Body',[]).append(o)
        cylinder('Cap underside',(0,0,1.35),.55,.025,brown)
        for a,z,radius,spot in [(0,1.48,.44,.10),(1.2,1.49,.43,.085),(2.5,1.42,.49,.10),(3.8,1.50,.42,.12),(5,1.35,.53,.085),(0,1.72,0,.09)]:
            x,y=math.cos(a)*radius,math.sin(a)*radius
            cylinder('Cream cap spot',(x,y,z+.19),spot,.014,cream,axis=(x,y,.6))
        for i in range(8):
            a=i*math.pi/4
            o=prism('Leaf collar',[(-.10,.82),(0,.90),(.10,.82),(0,.58)],-.31,.045,leaf)
            o.rotation_euler.z=a
        if key=='SporebornWizard':
            robe=mat('Wizard violet robe',(.25,.035,.16))
            box('Wizard robe',(0,.015,.61),(.53,.37,.45),robe,bevel=.04)
            box('Wizard belt',(0,-.015,.66),(.54,.39,.07),brown)
            box('Wizard buckle',(0,-.225,.66),(.12,.035,.10),gold,bevel=.01)
            prism('Cream beard',[(-.19,1.04),(.19,1.04),(.12,.88),(0,.80),(-.12,.88)],-.305,.04,cream)
            for i in [-1,0,1]:
                prism('Beard tuft',[(i*.09-.05,1.02),(i*.09+.05,1.02),(i*.09,.83+abs(i)*.055)],-.35,.025,cream)
            for x,y,z in [(-.30,.04,1.81),(.17,.12,1.93)]:
                cylinder('Little mushroom stem',(x,y,z),.045,.22,cream)
                ico('Little mushroom cap',(x,y,z+.12),(.15,.15,.07),pink)
            # Crooked wooden staff with a luminous spore held in its crook.
            for i in range(5):
                x=.43+math.sin(i*1.1)*.025
                box('Staff wood',(x,-.08,.27+i*.27),(.055,.065,.30),brown,'RightArm',.012)
            for i in range(7):
                a=math.pi*(.05+i*.22)
                ico('Staff crook',(.43+math.sin(a)*.18,-.08,1.53+math.cos(a)*.18),(.065,.065,.075),brown,'RightArm')
            ico('Glowing spore orb',(.51,-.08,1.51),(.09,.09,.09),yellow,'RightArm')
            for i in range(3):
                a=i*math.pi*2/3
                ico('Floating spore',(.52+math.cos(a)*.23,-.08,1.52+math.sin(a)*.23),(.025,.025,.025),yellow,'RightArm')
            for part in art.groups['RightArm']:
                if part.name.startswith(('Staff wood','Staff crook','Glowing spore orb','Floating spore')):
                    part.location.x+=.22;part.location.y-=.15
            box('Staff holding forearm',(.48,-.10,.60),(.30,.18,.13),cream,'RightArm',.025)
    if key=='WildfangBear':
        for objects in art.groups.values():
            for obj in objects:obj.location.x*=1.35;obj.location.y*=1.12;obj.location.z*=1.15;obj.scale.x*=1.35;obj.scale.y*=1.12;obj.scale.z*=1.15
    pivots={'Body':(0,0,0),'LeftLeg':(-.16,0,hip),'RightLeg':(.16,0,hip),'LeftArm':(-.34,0,1.15 if not short else .79),'RightArm':(.34,0,1.15 if not short else .79)}
    if key=='WildfangWolf':pivots={'Body':(0,0,0),'LeftLeg':(-.25,.48,.65),'RightLeg':(.25,.48,.65),'LeftArm':(-.25,-.38,.68),'RightArm':(.25,-.38,.68)}
    if key=='JusticarKnight':pivots={'Body':(0,0,0),'LeftLeg':(-.25,.59,.9),'RightLeg':(.25,.59,.9),'LeftArm':(-.25,-.46,.92),'RightArm':(.25,-.46,.92)}
    if key=='WildfangBear':pivots={'Body':(0,0,0),'LeftLeg':(-.3375,.5376,.7475),'RightLeg':(.3375,.5376,.7475),'LeftArm':(-.3375,-.4256,.782),'RightArm':(.3375,-.4256,.782)}
    if key=='RunekeeperGuardian':pivots={'Body':(0,0,0),'LeftLeg':(-.25,0,.78),'RightLeg':(.25,0,.78),'LeftArm':(-.62,0,1.48),'RightArm':(.62,0,1.48)}
    for name,objects in art.groups.items():
        bpy.ops.object.select_all(action='DESELECT')
        for o in objects:o.select_set(True)
        bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
        bpy.context.scene.cursor.location=pivots[name];bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=16
    scene.render.resolution_x=512;scene.render.resolution_y=512;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.render.film_transparent=True;scene.world.color=(.35,.35,.35)
    bpy.ops.object.camera_add(location=(2.7,-5,2.7));camera=bpy.context.object
    camera.rotation_euler=(Vector((0,0,1.25 if key=='RunekeeperGuardian' else .95 if key=='WildfangBear' else 1.55 if key=='JusticarKnight' else 1.45 if key=='ScraplingBomber' else 1.05 if key=='SporebornWizard' else 1 if not short else .87))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=3.1 if key=='RunekeeperGuardian' else 3.2 if key=='WildfangBear' else 3.85 if key=='JusticarKnight' else 2.85 if key=='WildfangWolf' else 3.35 if key=='ScraplingBomber' else 2.5 if key=='SporebornWizard' else 2.45 if not short else 2.2 if key=='SporebornForager' else 2.0;scene.camera=camera
    for loc,power,size in [((1,-3,5),550,4),((-3,-1,2),350,3),((1,3,4),650,3)]:
        bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size
        o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
    scene.view_settings.view_transform='AgX';source=out/'Source~';source.mkdir(exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(source/(key+'.blend')))
    scene.render.filepath=str(art.ROOT/'Assets/ValleyTD/Shared/Resources/UI/Monsters'/(icon+'.png'));bpy.ops.render.render(write_still=True)
