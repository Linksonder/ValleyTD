from pathlib import Path
import xml.etree.ElementTree as ET
import subprocess
out=Path('Temp/ProgressionChecks');out.mkdir(parents=True,exist_ok=True)
for name in ['ValleyTD.Match.Core','ValleyTD.Towers','ValleyTD.Monsters','Assembly-CSharp','Assembly-CSharp-Editor']:
 tree=ET.parse(name+'.csproj'); args=['/nologo','/target:library','/langversion:9','/nostdlib+','/out:'+str(out/(name+'.dll'))]
 defs=tree.find('.//DefineConstants');args+=['/define:'+defs.text]
 for hint in tree.findall('.//Reference/HintPath'):
  p=Path(hint.text);args+=['/reference:'+str(p)]
 for ref in tree.findall('.//ProjectReference'):
  args+=['/reference:'+str(out/(Path(ref.attrib['Include']).stem+'.dll'))]
 sources = [c.attrib['Include'] for c in tree.findall('.//Compile')]
 # Unity may not have regenerated its IDE project after a new shop partial was added.
 if name in ['Assembly-CSharp','ValleyTD.Match.Core']:
  known = {str(Path(source)).replace('\\', '/').lower() for source in sources}
  sources += [str(path) for folder in (['Assets/ValleyTD/Shared/Shop','Assets/ValleyTD/Shared/Towers/Runtime','Assets/ValleyTD/Shared/Map/Runtime'] if name == 'Assembly-CSharp' else ['Assets/ValleyTD/Shared/Match/Core']) for path in Path(folder).glob('*.cs') if path.as_posix().lower() not in known]
 if name == 'Assembly-CSharp-Editor':
  known = {str(Path(source)).replace('\\', '/').lower() for source in sources}
  sources += [str(path) for path in Path('Assets/ValleyTD/Playtests/WaveTester/Editor').glob('*.cs') if path.as_posix().lower() not in known]
 args += sources
 rsp=out/(name+'.rsp');rsp.write_text('\n'.join('"'+a+'"' for a in args),encoding='utf-8')
 result=subprocess.run(['dotnet','C:/Program Files/dotnet/sdk/9.0.101/Roslyn/bincore/csc.dll','@'+str(rsp)],capture_output=True,text=True)
 print(name,result.returncode,result.stdout if result.returncode else "compiled",result.stderr[:1000])
 if result.returncode:break


