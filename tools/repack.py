"""Repack the console tool sources; the embedded ARM firmware is unchanged."""
import base64,gzip,re
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
PATH=ROOT/'dist/2026.11.15.2/more-pixel-filters.ps1'
def encode(text):return base64.b64encode(gzip.compress(text.encode('utf-8'),mtime=0)).decode()
text=PATH.read_text(encoding='ascii')
head,body=(ROOT/'src/charmera_cmd_tests.cs').read_text(encoding='utf-8').split('namespace CharmeraCmd {',1)
sources=[(ROOT/'src/charmera_cmd.cs').read_text(encoding='utf-8'),'namespace CharmeraCmd {\n'+head+'\n'+body]
matches=list(re.finditer(r"Expand-Text '([A-Za-z0-9+/=]+)'",text))
assert len(matches)==3
for match,source in reversed(list(zip(matches[:2],sources))):
    text=text[:match.start(1)]+encode(source)+text[match.end(1):]
output=ROOT/'more-pixel-filters-custom.ps1'
output.write_bytes(text.replace('\n','\r\n').encode('ascii'))
print(output)
print('Update the online installer hash before publishing this changed script.')
