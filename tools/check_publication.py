"""Проверка истории и публикуемых файлов на секреты. Требуется Gitleaks 8.30.1.

В вывод попадают только имена файлов и номера строк. Подтверждённые SHA-256
реестров отличаем от ключей проверкой содержимого Git, а не исключением каталога.
"""
from pathlib import Path, PurePosixPath
import subprocess, tempfile, shutil, json, hashlib, re, os, sys
ROOT=Path(__file__).resolve().parents[1]
EXE=os.environ.get('GITLEAKS','gitleaks')
def git(*args):return subprocess.check_output(['git',*args],cwd=ROOT,stderr=subprocess.PIPE)
def checksum_finding(f, mode):
    path=f['File'].replace('\\','/')
    if mode=='dir':path=path.split('/tree/',1)[-1]
    if path not in ['RELEASE-MANIFEST.json','docs/RELEASE-MANIFEST.json']:return False
    commit=f.get('Commit')
    try:
        body=git('show',commit+':'+path) if commit else (ROOT/path).read_bytes()
        data=json.loads(body);mapping=data.get('sha256',data.get('files',{}))
        lines=body.decode().splitlines();line=lines[f['StartLine']-1]
        match=re.fullmatch(r'\s*"([^"\r\n]+)":\s*"([a-f0-9]{64})",?\s*',line)
        if not match or mapping.get(match[1])!=match[2]:return False
        name,digest=match.groups();source=git('show',commit+':'+name) if commit else (ROOT/name).read_bytes()
        lf=source.replace(b'\r\n',b'\n')
        return digest in {hashlib.sha256(v).hexdigest() for v in [source,lf,lf.replace(b'\n',b'\r\n')]}
    except (KeyError,ValueError,IndexError,OSError,subprocess.CalledProcessError):return False

names=sorted(set(filter(None,git('ls-files','-z','--cached','--others','--exclude-standard').decode().split('\0'))))
errors=[]
for name in names:
    p=PurePosixPath(name);parts=p.parts
    if p.name in ['.env','id_rsa','id_ed25519'] or p.suffix.lower() in ['.pfx','.p12','.sqlite','.sqlite3','.db','.key'] or name in ['config.php','mail-config.php']:
        errors.append({'file':name,'reason':'Приватный файл не должен входить в публикацию'})
    body=(ROOT/name).read_bytes()
    if re.search(rb'-----BEGIN (?:RSA |EC |OPENSSH |DSA |ENCRYPTED )?PRIVATE KEY-----[\r\n]+[A-Za-z0-9+/=\r\n]{40,}-----END (?:RSA |EC |OPENSSH |DSA |ENCRYPTED )?PRIVATE KEY-----',body):
        errors.append({'file':name,'reason':'Закрытый ключ'})
    if name.endswith(('.yml','.yaml')) and '/workflows/' in '/'+name:
        for n,line in enumerate(body.decode('utf8').splitlines(),1):
            if re.search(r'(?i)(?:MYSQL_ROOT_PASSWORD|TEST_PASSWORD|DB_PASSWORD)\s*:\s*[\w-]{8,}\s*$',line):
                errors.append({'file':name,'line':n,'reason':'Фиксированный пароль CI'})
checks=[]
with tempfile.TemporaryDirectory(prefix='publication-check-') as tmp:
    base=Path(tmp);tree=base/'tree';tree.mkdir()
    for name in names:
        p=tree/name;p.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(ROOT/name,p)
    for mode,target in [('git',ROOT),('dir',tree)]:
        report=base/(mode+'.json')
        args=[EXE,mode,str(target),'--redact=100','--no-banner','--no-color','--ignore-gitleaks-allow','--log-level=error','--report-format=json','--report-path='+str(report)]
        if mode=='git':args.append('--log-opts=--all')
        result=subprocess.run(args,capture_output=True,text=True,timeout=300)
        assert result.returncode in [0,1] and report.exists(),'Gitleaks не завершил проверку'
        findings=json.loads(report.read_text());confirmed=0
        for finding in findings:
            if checksum_finding(finding,mode):confirmed+=1;continue
            errors.append({'file':finding['File'].split('/tree/',1)[-1],'line':finding['StartLine'],'rule':finding['RuleID'],'commit':finding.get('Commit','')})
        checks.append({'scope':'вся доступная история Git' if mode=='git' else 'публикуемые файлы','findings':len(findings),'verified_checksums':confirmed})
print(json.dumps({'checks':checks,'errors':errors},ensure_ascii=False,indent=2))
raise SystemExit(1 if errors else 0)
