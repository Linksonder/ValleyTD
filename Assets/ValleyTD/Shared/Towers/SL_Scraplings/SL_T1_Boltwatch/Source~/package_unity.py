"""Package authored geometry as native Unity meshes, materials, prefab and card.

Uses existing project serialization templates. Does not launch or refresh Unity.
Run after generate.py with any Python 3 interpreter.
"""
from pathlib import Path
import json, re, struct, hashlib

ROOT=next(p for p in Path(__file__).resolve().parents if (p/'ProjectSettings').is_dir())
SHARED=ROOT/'Assets/ValleyTD/Shared'
HOME=Path(__file__).resolve().parent.parent
data=json.loads((HOME/'Models/Boltwatch.geometry.json').read_text())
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
  s=s.replace('    m_Colors:\n','    m_Colors:\n    - _EmissionColor: {r: 2, g: 1.16, b: 0.08, a: 1}\n')
 materials[name]=save(HOME/'Materials'/(name+'.mat'),s,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

groups={}
for part in data['parts']:groups.setdefault((part['weapon'],part['material']),[]).append(part)
mesh_template=(SHARED/'Towers/01_Justicars/Shared/Banner.asset').read_text()
meshes=[]
for (moving,material),parts in groups.items():
 vertices=[];normals=[]
 for part in parts:vertices+=part['vertices'];normals+=part['normals']
 # Moving geometry is stored relative to its actual yaw pivot.
 if moving:
  for i in range(0,len(vertices),3):vertices[i+1]-=1.56;vertices[i+2]-=.17
 count=len(vertices)//3
 assert count<65536 and count%3==0
 # Preserve outward normals: the x,z,-y conversion is a proper rotation.
 indices=list(range(count))
 raw=b''.join(struct.pack('<6f',*(vertices[i:i+3]+normals[i:i+3])) for i in range(0,len(vertices),3))
 center=[(max(vertices[a::3])+min(vertices[a::3]))/2 for a in range(3)]
 extent=[(max(vertices[a::3])-min(vertices[a::3]))/2 for a in range(3)]
 name=('Weapon ' if moving else 'Structure ')+material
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
 meshes.append((name,moving,g,materials[material]))

objects=[]
def obj(n,tid,parent=0,pos=(0,0,0),components=(),children=()):
 gid=tid-1
 objects.append(f'--- !u!1 &{gid}\nGameObject:\n'+common+'  serializedVersion: 6\n  m_Component:\n'+''.join(f'  - component: {{fileID: {c}}}\n' for c in [tid,*components])+f'  m_Layer: 0\n  m_Name: {n}\n  m_TagString: Untagged\n  m_IsActive: 1\n')
 objects.append(f'--- !u!4 &{tid}\nTransform:\n'+common+f'  m_GameObject: {{fileID: {gid}}}\n  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: '+vec(pos)+'\n  m_LocalScale: {x: 1, y: 1, z: 1}\n'+('  m_Children:\n'+''.join(f'  - {{fileID: {c}}}\n' for c in children) if children else '  m_Children: []\n')+f'  m_Father: {{fileID: {parent}}}\n')
def script(fid,scriptname,fields):
 scriptguid=guid(SHARED/'Towers/Runtime'/(scriptname+'.cs'))
 objects.append(f'--- !u!114 &{fid}\nMonoBehaviour:\n'+common+f'  m_GameObject: {{fileID: 1000}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {scriptguid}, type: 3}}\n  m_Name: \n  m_EditorClassIdentifier: \n'+fields)
static=[2001+10*i for i,m in enumerate(meshes) if not m[1]]
moving=[2001+10*i for i,m in enumerate(meshes) if m[1]]
obj('Scrapling Boltwatch',1001,components=(1100,1101,1102,1103,1104),children=(1201,))
obj('Tower Parts',1201,1001,children=(*static,1301,1401))
obj('Weapon Pivot',1301,1201,(0,1.56,.17),children=(*moving,1501))
obj('Goblin Occupant Socket',1401,1201,(0,1.105,-.14))
obj('Muzzle',1501,1301,(0,.175,.64))
for i,(name,moving,g,mat) in enumerate(meshes):
 tid=2001+10*i;obj(name,tid,1301 if moving else 1201,components=(tid+1,tid+2))
 objects.append(f'--- !u!33 &{tid+1}\nMeshFilter:\n'+common+f'  m_GameObject: {{fileID: {tid-1}}}\n  m_Mesh: {{fileID: 4300000, guid: {g}, type: 2}}\n')
 objects.append(f'--- !u!23 &{tid+2}\nMeshRenderer:\n'+common+f'  m_GameObject: {{fileID: {tid-1}}}\n  m_Enabled: 1\n  m_CastShadows: 1\n  m_ReceiveShadows: 1\n  m_LightProbeUsage: 1\n  m_ReflectionProbeUsage: 1\n  m_RenderingLayerMask: 1\n  m_Materials:\n  - {{fileID: 2100000, guid: {mat}, type: 2}}\n  m_ScaleInLightmap: 1\n')
script(1100,'ModularTower','  generatedRoot: {fileID: 1201}\n  occupantSocket: {fileID: 1401}\n  projectileMuzzle: {fileID: 1501}\n')
script(1101,'TowerIdentity','  kind: 31\n')
script(1102,'TowerWeaponView','  weaponPivot: {fileID: 1301}\n  muzzle: {fileID: 1501}\n')
script(1103,'ArrowTower','  damage: 24\n  range: 4.5\n  shotsPerSecond: 0.8333333\n  arrowSpeed: 22\n')
objects.append('--- !u!136 &1104\nCapsuleCollider:\n'+common+'  m_GameObject: {fileID: 1000}\n  m_Material: {fileID: 0}\n  m_IsTrigger: 0\n  m_Enabled: 1\n  serializedVersion: 2\n  m_Radius: 0.48\n  m_Height: 2.06\n  m_Direction: 1\n  m_Center: {x: 0, y: 1.03, z: 0}\n')
prefab=HOME/'SL_T1_Boltwatch.prefab';pg=save(prefab,header+''.join(objects),'PrefabImporter:\n  externalObjects: {}\n')
definition=(SHARED/'Towers/Wildfang/FangBallista/TowerDefinition.asset').read_text()
for key,value in dict(id='scrapling_boltwatch',name='Scrapling Boltwatch',description='A ramshackle Scraplings lookout fires heavy scrap bolts at single creatures.',prefabResource='Towers/Scraplings/Boltwatch',kind=31,trait=4,tier=1,attack=0,card=37,price=10,affinityRequired=0,damage=24,interval=1.2,range=4.5).items():
 definition=re.sub(r'(?m)^    '+key+r': .*','    '+key+': '+str(value),definition)
definition=re.sub(r'  prefab: .*',f'  prefab: {{fileID: 1000, guid: {pg}, type: 3}}',definition)
dg=save(HOME/'SL_T1_Boltwatch.asset',definition,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n')
catalog=SHARED/'Resources/Towers/Justicars/Progression.asset';s=catalog.read_text()
if dg not in s:catalog.write_text(s.replace('  shardsPerLevel:',f'  - {{fileID: 11400000, guid: {dg}, type: 2}}\n  shardsPerLevel:'))
icon=SHARED/'Resources/UI/Towers/ScraplingBoltwatch.png';imeta=Path(str(icon)+'.meta')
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
