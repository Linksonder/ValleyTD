from pathlib import Path
import subprocess,os,xml.etree.ElementTree as ET
out=Path('Temp/ProgressionChecks')
source=out/'HordeRunner.cs'
tests=out/'HordeMovementTests.cs'
tests.write_text(Path('Assets/ValleyTD/Shared/Match/Tests/Editor/HordeMovementTests.cs').read_text().replace('TestContext.WriteLine','Console.WriteLine'))
source.write_text('''using System;using System.Linq;using NUnit.Framework;public static class Runner{public static int Main(){int failed=0,count=0;var instance=new ValleyTD.Match.Tests.HordeMovementTests();foreach(var m in instance.GetType().GetMethods()){var cases=m.GetCustomAttributes(typeof(TestCaseAttribute),false).Cast<TestCaseAttribute>().ToArray();if(cases.Length==0&&!m.IsDefined(typeof(TestAttribute),false))continue;foreach(var args in cases.Length>0?cases.Select(c=>c.Arguments):new[]{new object[0]}){try{m.Invoke(instance,args);Console.WriteLine("PASS "+m.Name+" "+string.Join(",",args));count++;}catch(Exception e){Console.WriteLine("FAIL "+m.Name+": "+(e.InnerException??e));failed++;}}}Console.WriteLine($"{count} passed, {failed} failed");return failed==0?0:1;}}''')
args=(out/'ValleyTD.Match.Core.rsp').read_text().splitlines()
args=[a for a in args if not a.strip('"').endswith('.cs') and '/out:' not in a and '/target:' not in a]
tree=ET.parse('ValleyTD.Match.Tests.csproj');nunit=next(h.text for h in tree.findall('.//Reference/HintPath') if 'nunit.framework' in h.text)
args+=['"/target:exe"','"/out:Temp/ProgressionChecks/HordeChecks.exe"','"/reference:Temp/ProgressionChecks/ValleyTD.Match.Core.dll"','"/reference:'+nunit+'"','"'+str(source)+'"','"Temp/ProgressionChecks/HordeMovementTests.cs"']
rsp=out/'horde.rsp';rsp.write_text('\n'.join(args))
r=subprocess.run(['dotnet','C:/Program Files/dotnet/sdk/9.0.101/Roslyn/bincore/csc.dll','@'+str(rsp)],capture_output=True,text=True);print(r.stdout)
if r.returncode:raise SystemExit(r.returncode)
env=os.environ.copy();env['MONO_PATH']=str(out.resolve())+';'+str(Path(nunit).parent.resolve())+';C:/Program Files/Unity/Hub/Editor/6000.0.43f1/Editor/Data/Managed/UnityEngine'
r=subprocess.run(['C:/Program Files/Unity/Hub/Editor/6000.0.43f1/Editor/Data/MonoBleedingEdge/bin/mono.exe',str(out/'HordeChecks.exe')],env=env);raise SystemExit(r.returncode)
