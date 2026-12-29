"""Cross-publish the Windows x64 app. Run from the repository root."""
from pathlib import Path
import subprocess, shutil, zipfile
from tempfile import TemporaryDirectory

out = Path('dist')
out.mkdir(exist_ok=True)
with TemporaryDirectory(dir=out) as tmp:
    root = Path(tmp).resolve()
    app = root/'app'
    subprocess.run(['dotnet','publish','src/Pippin','-c','Release','-o',str(app)],check=True)
    for path in [*Path('art').glob('logo*.png'),Path('packaging/AppxManifest.xml')]:
        shutil.copy(path,app)
    for path in [*Path('packaging').glob('*.cmd'), Path('README.md')]:
        (root/path.name).write_bytes(path.read_text().replace('\n','\r\n').encode())
    with zipfile.ZipFile(out/'Pippin-Windows-x64.zip','w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for path in sorted(root.rglob('*')):
            if path.is_file() and path.suffix!='.pdb':
                z.write(path, path.relative_to(root))
