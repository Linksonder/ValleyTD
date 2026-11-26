from pathlib import Path
import runpy, sys
sys.argv=["package",str(Path(__file__).with_name("tower.json"))]
runpy.run_path(str(Path(__file__).resolve().parents[2]/"Shared/Source~/package.py"),run_name="__main__")
