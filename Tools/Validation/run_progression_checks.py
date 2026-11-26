from pathlib import Path
import subprocess,os
out=Path('Temp/ProgressionChecks')
args=(out/'ValleyTD.Match.Core.rsp').read_text().splitlines()
args=[a for a in args if not a.strip('"').endswith('.cs') and '/out:' not in a and '/target:' not in a]
args+=['"/target:exe"','"/out:Temp/ProgressionChecks/ProgressionChecks.exe"','"/reference:Temp/ProgressionChecks/ValleyTD.Match.Core.dll"','"Tools/Validation/ProgressionChecks.cs"']
rsp=out/'checks.rsp';rsp.write_text('\n'.join(args))
r=subprocess.run(['dotnet','C:/Program Files/dotnet/sdk/9.0.101/Roslyn/bincore/csc.dll','@'+str(rsp)],capture_output=True,text=True);print(r.stdout)
if r.returncode:raise SystemExit(r.returncode)
env=os.environ.copy();env['MONO_PATH']=str(out.resolve())+';C:/Program Files/Unity/Hub/Editor/6000.0.43f1/Editor/Data/Managed/UnityEngine'
r=subprocess.run(['C:/Program Files/Unity/Hub/Editor/6000.0.43f1/Editor/Data/MonoBleedingEdge/bin/mono.exe',str(out/'ProgressionChecks.exe')],env=env,capture_output=True,text=True);print(r.stdout,r.stderr);raise SystemExit(r.returncode)
