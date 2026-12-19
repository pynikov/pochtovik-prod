"""Validate repository documentation without mail data, network or third-party Python packages."""
from pathlib import Path
from html.parser import HTMLParser
from xml.etree import ElementTree as ET
from urllib.parse import urlsplit,unquote
import hashlib,html,json,re,sqlite3,subprocess,sys

ROOT=Path(__file__).resolve().parents[1]
checks=0
def check(value,message):
    global checks
    checks+=1
    if not value:raise AssertionError(message)

def slug(text):
    text=re.sub(r'<[^>]*>','',text).lower().replace('`','')
    text=''.join(c for c in text if c.isalnum() or c in '_- ')
    return text.replace(' ','-')

class Page(HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True);self.refs=[];self.ids=[];self.details=[];self.stack=[];self.images=[];self.table_depth=0;self.tables=0
    def handle_starttag(self,tag,pairs):
        a=dict(pairs)
        if 'id' in a:self.ids.append(a['id'])
        for name in ['href','src']:
            if name in a:self.refs.append(a[name])
        if 'srcset' in a:self.refs.extend(x.strip().split()[0] for x in a['srcset'].split(','))
        if tag=='img':check(bool(a.get('alt')),'Image without alt');self.images.append(a)
        if tag=='table':
            check(self.table_depth==0,'Nested HTML table');self.table_depth+=1;self.tables+=1;check(a.get('width')=='100%','Table not full width')
        if tag=='details':self.stack.append(0)
        if tag=='summary':check(bool(self.stack),'Summary outside details');self.stack[-1]+=1
    def handle_endtag(self,tag):
        if tag=='table':self.table_depth-=1;check(self.table_depth==0,'Unbalanced table')
        if tag=='details':check(bool(self.stack),'Unbalanced details');check(self.stack.pop()==1,'Details needs exactly one summary')

raw=subprocess.check_output(['git','-C',str(ROOT),'ls-files','-z','--cached','--others','--exclude-standard'])
paths=sorted({p.decode() for p in raw.split(b'\0') if p and (ROOT/p.decode()).is_file()})
inventory=json.loads((ROOT/'docs/REPOSITORY_INVENTORY.json').read_text(encoding='utf-8'))
check([f['path'] for f in inventory['files']]==paths,'Inventory paths differ from Git')
check(inventory['file_count']==len(paths),'File count differs')
check(inventory['paths_sha256']==hashlib.sha256('\n'.join(paths).encode()).hexdigest(),'Path hash differs')
check(all(f['purpose'] for f in inventory['files']),'Missing file purpose')
for path in paths:
    check(not path.startswith('Данные/'),'Runtime data tracked')
    check(not path.endswith(('.exe','.sqlite','.eml','.msg','.pdb','.pyc')),'Binary mail or build data tracked: '+path)
    check(not any(x in path.split('/') for x in ['bin','obj','__pycache__']),'Build cache tracked')
    check(not re.search(r'(^|/)(\.env|id_rsa|id_ed25519|.*\.pfx|.*\.key)$',path),'Sensitive file tracked')

pages={}
for path in paths:
    if not path.endswith('.md'):continue
    text=(ROOT/path).read_text(encoding='utf-8-sig');page=Page();page.feed(text);page.close()
    check(not page.stack and page.table_depth==0,'Unclosed markup in '+path)
    check(len(page.ids)==len(set(page.ids)),'Duplicate anchors in '+path)
    check(not re.search(r'^\|.*\|\s*\n\|[ :|\-]+\|',text,re.M),'Markdown table not normalized: '+path)
    pages[path]=(text,page)

for path,(text,page) in pages.items():
    refs=page.refs+re.findall(r'!?\[[^\]]*\]\(([^)\s]+)(?:\s+"[^"]*")?\)',text)
    for ref in refs:
        ref=html.unescape(ref);url=urlsplit(ref)
        if url.scheme or url.netloc:
            check(url.scheme in ['https','http','mailto'],'Unsupported URI '+ref);continue
        target=(ROOT/path).parent/unquote(url.path) if url.path else ROOT/path
        target=target.resolve();check(target.is_relative_to(ROOT),'Link escapes repo '+ref)
        check(target.exists(),'Missing link '+path+' -> '+ref)
        if url.fragment and target.suffix=='.md':
            target_text,target_page=pages[target.relative_to(ROOT).as_posix()]
            ids=set(target_page.ids)|{slug(h) for h in re.findall(r'^#{1,6} (.+)$',target_text,re.M)}
            check(unquote(url.fragment) in ids,'Missing anchor '+path+' -> '+ref)

readme=pages['README.md'][0]
sections = ['overview','install','screens','architecture','structure','components','stack','data','history','docs']
check([anchor for anchor in pages['README.md'][1].ids if anchor in sections] == sections,'Нарушен порядок разделов README')
for anchor in ['overview','screens','architecture','structure','features','database','technologies','installation','security','development','history']:
    check('id="'+anchor+'"' in readme,'Missing section '+anchor)
check(readme.count('href="#sections"')==len(sections),'Return links differ from sections')
check('2.3.2' in readme and '<Version>2.3.2</Version>' in (ROOT/'src/MailArchive.csproj').read_text(encoding='utf-8-sig'),'Product version mismatch')
for phrase in ['Я проверил','мы решили','по исходникам можно предположить','ради зелёного статуса','аудит на 100']:
    check(phrase.lower() not in readme.lower(),'Editorial residue in README')
for marker in ['<!-- wdsr-attribution:start -->','5043091883','504301001','1255000092995','Пыников Дмитрий Дмитриевич','href="NOTICE"']:
    check(marker in readme,'Missing attribution '+marker)

for path in paths:
    if not path.endswith('.svg'):continue
    tree=ET.fromstring((ROOT/path).read_bytes());check('viewBox' in tree.attrib,'SVG missing viewBox '+path)
    ids=[node.attrib['id'] for node in tree.iter() if 'id' in node.attrib];check(len(ids)==len(set(ids)),'SVG duplicate IDs '+path)
    for node in tree.iter():
        tag=node.tag.split('}')[-1];check(tag not in ['script','foreignObject'],'Executable SVG '+path)
        for name,value in node.attrib.items():
            check(not name.lower().startswith('on'),'SVG event handler '+path)
            if name.split('}')[-1] in ['href','src']:check(value.startswith('#') or value.startswith('data:'),'External SVG resource '+path)
    if '/mobile/' in path:
        for node in tree.iter():
            if node.tag.endswith('text'):check(float(node.attrib.get('font-size','20'))>=20,'Small mobile text '+path)
for name in ['workflow','product','components','structure','er']:
    check(f'docs/assets/{name}.svg' in paths and f'docs/assets/mobile/{name}.svg' in paths,'Missing responsive diagram '+name)
    check('srcset="docs/assets/mobile/'+name+'.svg"' in readme,'Missing portrait source '+name)
structure=(ROOT/'docs/assets/structure.svg').read_text();check(f"Всего файлов — {inventory['file_count']} · {inventory['directory_count']} каталогов" in structure,'Diagram inventory count stale')

shots=json.loads((ROOT/'docs/SCREENSHOTS.json').read_text())
check(len(shots)==19,'Screen catalog count')
for shot in shots:
    data=(ROOT/shot['file']).read_bytes();check(data[:8]==b'\x89PNG\r\n\x1a\n','Not original PNG')
    check(hashlib.sha256(data).hexdigest()==shot['sha256'],'Screenshot hash changed')
    check(int.from_bytes(data[16:20],'big')==shot['width'] and int.from_bytes(data[20:24],'big')==shot['height'],'Screenshot dimensions changed')
    check(all(shot.get(k) for k in ['date','role','state','capture','version']),'Missing screen state')

models=json.loads((ROOT/'docs/DATABASE_SCHEMA.json').read_text())
for model in models:
    con=sqlite3.connect(':memory:');con.executescript((ROOT/f'docs/schema/{model["name"]}.sql').read_text())
    actual=[r[0] for r in con.execute("SELECT name FROM sqlite_master WHERE type='table' ORDER BY name")]
    check(actual==[t['name'] for t in model['tables']],'Schema table catalog differs')
    for table in model['tables']:
        columns=con.execute(f'pragma table_info("{table["name"]}")').fetchall()
        check([r[1] for r in columns]==[c['name'] for c in table['columns']],'Column catalog differs')
        actual_fks={(r[2],r[3],r[4],r[6]) for r in con.execute(f'pragma foreign_key_list("{table["name"]}")')}
        expected={(r['table'],r['column'],r['target'],r['on_delete']) for r in table['foreign_keys']}
        check(actual_fks==expected,'Foreign keys differ')
    con.close()

dependencies=json.loads((ROOT/'docs/DEPENDENCIES.json').read_text())
project=ET.parse(ROOT/'src/MailArchive.csproj').getroot()
for package in project.findall('.//PackageReference'):
    name,version=package.attrib['Include'],package.attrib['Version']
    check(any(p['name']==name and p['version']==version and p['direct'] for p in dependencies['packages']),'Direct package mismatch '+name)
for package in dependencies['packages']:
    spec=ROOT/'Лицензии'/f'{package["name"]}.nuspec'
    tree=ET.parse(spec).getroot();version=next(n.text for n in tree.iter() if n.tag.split('}')[-1]=='version')
    check(version==package['version'],'NuGet metadata mismatch '+package['name'])

for path,expected in json.loads((ROOT/'docs/DOCUMENTS.json').read_text()).items():
    check(hashlib.sha256((ROOT/path).read_bytes()).hexdigest()==expected,'Document hash differs '+path)
print(f'{checks} documentation checks passed. Product, mail-server and production behavior are outside this check.')
