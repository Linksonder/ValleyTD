from pathlib import Path
import subprocess,os,xml.etree.ElementTree as ET
out=Path('Temp/ProgressionChecks')
source=out/'HexLootRunner.cs';source.write_text('using System; using System.Linq; using System.Reflection; public static class Runner { public static int Main(){int count=0; foreach(var m in typeof(ValleyTD.Match.Tests.HexLootTests).GetMethods().Where(m=>m.GetCustomAttributes(false).Any(a=>a.GetType().Name=="TestAttribute"))){try{m.Invoke(new ValleyTD.Match.Tests.HexLootTests(),null);count++;}catch(Exception e){Console.WriteLine(m.Name+": "+e.InnerException);return 1;}}Console.WriteLine("PASS: "+count+" hex loot regression tests");return 0;}}')
args=(out/'checks.rsp').read_text().replace('ProgressionChecks.exe','HexLootChecks.exe').replace('"Tools/Validation/ProgressionChecks.cs"','"'+str(source)+'"\n"Assets/ValleyTD/Shared/Match/Tests/Editor/HexLootTests.cs"')
tree=ET.parse('ValleyTD.Match.Tests.csproj');nunit=next(h.text for h in tree.findall('.//Reference/HintPath') if 'nunit.framework' in h.text)
args+='\n"/reference:'+nunit+'"';rsp=out/'hex.rsp';rsp.write_text(args)
r=subprocess.run(['dotnet','C:/Program Files/dotnet/sdk/9.0.101/Roslyn/bincore/csc.dll','@'+str(rsp)],capture_output=True,text=True);print(r.stdout)
if r.returncode:raise SystemExit(r.returncode)
env=os.environ.copy();env['MONO_PATH']=str(out.resolve())+';'+str(Path(nunit).parent.resolve())+';C:/Program Files/Unity/Hub/Editor/6000.0.43f1/Editor/Data/Managed/UnityEngine'
r=subprocess.run(['C:/Program Files/Unity/Hub/Editor/6000.0.43f1/Editor/Data/MonoBleedingEdge/bin/mono.exe',str(out/'HexLootChecks.exe')],env=env,capture_output=True,text=True);print(r.stdout,r.stderr);raise SystemExit(r.returncode)
