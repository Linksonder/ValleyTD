"""Package authored geometry as native Unity meshes, materials, prefab and card.

Uses existing project serialization templates. Does not launch or refresh Unity.
Run after generate.py with any Python 3 interpreter.
"""
from pathlib import Path
import json, re, struct, hashlib, sys

ROOT=next(p for p in Path(__file__).resolve().parents if (p/'ProjectSettings').is_dir())
SHARED=ROOT/'Assets/ValleyTD/Shared'
CONFIG=Path(sys.argv[1]).resolve()
config=json.loads(CONFIG.read_text())
HOME=CONFIG.parent.parent
slug=config['slug']
data=json.loads((HOME/'Models'/(slug+'.geometry.json')).read_text())
def guid(path):
 meta=Path(str(path)+'.meta')
 if meta.exists():return re.search(r'guid: (\w+)',meta.read_text())[1]
 return hashlib.md5(path.relative_to(ROOT).as_posix().encode()).hexdigest()
def save(path,text,kind=''):
 path.parent.mkdir(parents=True,exist_ok=True);path.write_text(text)
 meta=Path(str(path)+'.meta')
 if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+guid(path)+'\n'+kind)
 return guid(path)
def vec(v):return '{x: %s, y: %s, z: %s}'%tuple(format(f,'.9g') for f in v)
header='%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
common='  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'

materials={}
template=(SHARED/'Towers/01_Justicars/Shared/Blue.mat').read_text()
# Keep the project's current URP Lit shader and serialization schema.
template=header+template.split('--- !u!21',1)[1].split('--- !u!114',1)[0].join(['--- !u!21',''])
for mat in data['materials']:
 name=mat['name'];s=re.sub(r'  m_Name: .*','  m_Name: '+name,template)
 s=re.sub(r'm_Shader: .*','m_Shader: {fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}',s)
 s=s.replace('m_EnableInstancingVariants: 0','m_EnableInstancingVariants: 1')
 s=re.sub(r'(- _Smoothness:) .*',r'\1 0.18',s)
 color=[12.92*c if c<=.0031308 else 1.055*c**(1/2.4)-.055 for c in mat['color'][:3]]
 c='{r: %s, g: %s, b: %s, a: 1}'%tuple(color)
 for prop in ['_BaseColor','_Color']:s=re.sub(r'(- '+prop+r': )\{[^}]+\}',lambda m:m[1]+c,s)
 if mat['emission']:
  s=s.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _EMISSION')
  s=s.replace('m_LightmapFlags: 4','m_LightmapFlags: 2')
  emission=mat.get('emissionColor',[1,.58,.04,1]);ec='{r: %s, g: %s, b: %s, a: 1}'%tuple(x*mat['emission'] for x in emission[:3])
  s=s.replace('    m_Colors:\n','    m_Colors:\n    - _EmissionColor: '+ec+'\n')
 materials[name]=save(HOME/'Materials'/(name+'.mat'),s,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

groups={}
for part in data['parts']:groups.setdefault((part['weapon'],part.get('spin',False),part['material']),[]).append(part)
mesh_template=(SHARED/'Towers/01_Justicars/Shared/Banner.asset').read_text()
meshes=[]
for (moving,spin,material),parts in groups.items():
 vertices=[];normals=[]
 for part in parts:vertices+=part['vertices'];normals+=part['normals']
 # Moving geometry is stored relative to its actual yaw pivot.
 if moving:
  origin=config['rotor'] if spin else config['pivot']
  for i in range(0,len(vertices),3):
   for axis in range(3):vertices[i+axis]-=origin[axis]
 count=len(vertices)//3
 assert count<65536 and count%3==0
 # Preserve outward normals: the x,z,-y conversion is a proper rotation.
 indices=list(range(count))
 raw=b''.join(struct.pack('<6f',*(vertices[i:i+3]+normals[i:i+3])) for i in range(0,len(vertices),3))
 center=[(max(vertices[a::3])+min(vertices[a::3]))/2 for a in range(3)]
 extent=[(max(vertices[a::3])-min(vertices[a::3]))/2 for a in range(3)]
 name=('Rotor ' if spin else 'Weapon ' if moving else 'Structure ')+material
 s=mesh_template.replace('m_Name: Banner','m_Name: '+name)
 s=re.sub(r'indexCount: \d+',f'indexCount: {count}',s)
 s=re.sub(r'vertexCount: \d+',f'vertexCount: {count}',s)
 s=re.sub(r'm_VertexCount: \d+',f'm_VertexCount: {count}',s)
 s=re.sub(r'm_IndexBuffer: .*','m_IndexBuffer: '+struct.pack('<'+'H'*count,*indices).hex(),s)
 s=re.sub(r'm_DataSize: \d+',f'm_DataSize: {len(raw)}',s)
 s=re.sub(r'_typelessdata: .*','_typelessdata: '+raw.hex(),s)
 s=re.sub(r'm_Center: \{[^}]+\}','m_Center: '+vec(center),s)
 s=re.sub(r'm_Extent: \{[^}]+\}','m_Extent: '+vec(extent),s)
 g=save(HOME/'Meshes'/(name+'.asset'),s,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 4300000\n')
 meshes.append((name,moving,g,materials[material],spin))

objects=[]
def obj(n,tid,parent=0,pos=(0,0,0),components=(),children=()):
 gid=tid-1
 objects.append(f'--- !u!1 &{gid}\nGameObject:\n'+common+'  serializedVersion: 6\n  m_Component:\n'+''.join(f'  - component: {{fileID: {c}}}\n' for c in [tid,*components])+f'  m_Layer: 0\n  m_Name: {n}\n  m_TagString: Untagged\n  m_IsActive: 1\n')
 objects.append(f'--- !u!4 &{tid}\nTransform:\n'+common+f'  m_GameObject: {{fileID: {gid}}}\n  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: '+vec(pos)+'\n  m_LocalScale: {x: 1, y: 1, z: 1}\n'+('  m_Children:\n'+''.join(f'  - {{fileID: {c}}}\n' for c in children) if children else '  m_Children: []\n')+f'  m_Father: {{fileID: {parent}}}\n')
def script(fid,scriptname,fields):
 scriptguid=guid(SHARED/'Towers/Runtime'/(scriptname+'.cs'))
 objects.append(f'--- !u!114 &{fid}\nMonoBehaviour:\n'+common+f'  m_GameObject: {{fileID: 1000}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {scriptguid}, type: 3}}\n  m_Name: \n  m_EditorClassIdentifier: \n'+fields)
static=[2001+10*i for i,m in enumerate(meshes) if not m[1]]
moving=[2001+10*i for i,m in enumerate(meshes) if m[1] and not m[4]]
rotating=[2001+10*i for i,m in enumerate(meshes) if m[4]]
obj(config['name'],1001,components=(1100,1101,1102,1103,1104)+((1105,) if rotating else ()),children=(1201,))
obj('Tower Parts',1201,1001,children=(*static,1301,1401))
obj('Weapon Pivot',1301,1201,config['pivot'],children=(*moving,1501)+((1601,) if rotating else ()))
if rotating:obj('Saw Rotor',1601,1301,tuple(config['rotor'][i]-config['pivot'][i] for i in range(3)),children=rotating)
obj('Goblin Occupant Socket',1401,1201,config['occupant'])
obj('Muzzle',1501,1301,config['muzzle'])
for i,(name,moving,g,mat,spin) in enumerate(meshes):
 tid=2001+10*i;obj(name,tid,1601 if spin else 1301 if moving else 1201,components=(tid+1,tid+2))
 objects.append(f'--- !u!33 &{tid+1}\nMeshFilter:\n'+common+f'  m_GameObject: {{fileID: {tid-1}}}\n  m_Mesh: {{fileID: 4300000, guid: {g}, type: 2}}\n')
 objects.append(f'--- !u!23 &{tid+2}\nMeshRenderer:\n'+common+f'  m_GameObject: {{fileID: {tid-1}}}\n  m_Enabled: 1\n  m_CastShadows: 1\n  m_ReceiveShadows: 1\n  m_LightProbeUsage: 1\n  m_ReflectionProbeUsage: 1\n  m_RenderingLayerMask: 1\n  m_Materials:\n  - {{fileID: 2100000, guid: {mat}, type: 2}}\n  m_ScaleInLightmap: 1\n')
script(1100,'ModularTower','  generatedRoot: {fileID: 1201}\n  occupantSocket: {fileID: 1401}\n  projectileMuzzle: {fileID: 1501}\n')
if config.get('projectileLauncher'):
 objects[-1]+=f"  projectilePrefab: {{fileID: 1002, guid: {guid(ROOT/config['projectileLauncher'])}, type: 3}}\n"
if config.get('projectilePreset'):
 objects[-1]+=f"  projectilePreset: {{fileID: 11400000, guid: {guid(ROOT/config['projectilePreset'])}, type: 2}}\n"
script(1101,'TowerIdentity','  kind: '+str(config['kind'])+'\n')
script(1102,'TowerWeaponView','  weaponPivot: {fileID: 1301}\n  muzzle: {fileID: 1501}\n')
script(1103,'ArrowTower',f"  damage: {config['damage']}\n  range: {config['range']}\n  shotsPerSecond: {1/config['interval']}\n  arrowSpeed: 14\n")
if rotating:script(1105,'TowerIdleMotion','  rotatingParts:\n  - Saw Rotor\n  degreesPerSecond: 420\n  rotationAxis: {x: 0, y: 0, z: 1}\n  risingRings: []\n')
objects.append('--- !u!136 &1104\nCapsuleCollider:\n'+common+'  m_GameObject: {fileID: 1000}\n  m_Material: {fileID: 0}\n  m_IsTrigger: 0\n  m_Enabled: 1\n  serializedVersion: 2\n  m_Radius: 0.48\n  m_Height: HEIGHT\n  m_Direction: 1\n  m_Center: CENTER\n')
prefab=HOME/(slug+'.prefab');pg=save(prefab,(header+''.join(objects)).replace('HEIGHT',str(config['height'])).replace('CENTER',vec((0,config['height']/2,0))),'PrefabImporter:\n  externalObjects: {}\n')
definition=(SHARED/'Towers/Wildfang/FangBallista/TowerDefinition.asset').read_text()
for key,value in dict(id=config['id'],name=config['name'],description=config['description'],prefabResource=config['resource'],kind=config['kind'],trait=4,tier=config['tier'],attack=config['attack'],card=config['card'],price=config['price'],affinityRequired=config['affinity'],damage=config['damage'],interval=config['interval'],range=config['range'],splashRadius=config['splash']).items():
 definition=re.sub(r'(?m)^    '+key+r': .*','    '+key+': '+str(value),definition)
definition=re.sub(r'  prefab: .*',f'  prefab: {{fileID: 1000, guid: {pg}, type: 3}}',definition)
dg=save(HOME/'TowerDefinition.asset',definition,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n')
catalog=SHARED/'Resources/Towers/Justicars/Progression.asset';s=catalog.read_text()
if dg not in s:catalog.write_text(s.replace('  shardsPerLevel:',f'  - {{fileID: 11400000, guid: {dg}, type: 2}}\n  shardsPerLevel:'))
icon=SHARED/'Resources/UI/Towers'/(slug+'.png');imeta=Path(str(icon)+'.meta')
if not imeta.exists():
 s=(SHARED/'Resources/UI/Towers/ArrowTower.png.meta').read_text();s=re.sub(r'guid: \w+','guid: '+guid(icon),s);imeta.write_text(s)
gear=SHARED/'Resources/UI/Scraplings/Gear.png'
if gear.exists() and not Path(str(gear)+'.meta').exists():
 s=(SHARED/'Resources/UI/Towers/ArrowTower.png.meta').read_text();s=re.sub(r'guid: \w+','guid: '+guid(gear),s);Path(str(gear)+'.meta').write_text(s)
gear_folder=gear.parent
if gear_folder.exists() and not Path(str(gear_folder)+'.meta').exists():
 Path(str(gear_folder)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(gear_folder)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
# Deterministic metadata for all new asset folders and raw source files.
for p in sorted(HOME.parent.rglob('*')):
 if p.suffix=='.meta' or 'Source~' in p.parts:continue
 meta=Path(str(p)+'.meta')
 if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+guid(p)+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n' if p.is_dir() else ''))
folder=HOME.parent;meta=Path(str(folder)+'.meta')
if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+guid(folder)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
print('SCRAPLINGS_PACKAGE_OK',len(meshes),'batched meshes; native prefab, materials, card and catalogue registered')
