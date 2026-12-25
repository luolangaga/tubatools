"""One-time 2.0.1 release replacement, using only the validated hotfix build.
Never move tags, upload MSIX, or replace the separate tool bundles.
GitCode deletion is restricted to the exact prior attachment ID and SHA256.
"""
import hashlib, json, os, re, tempfile, time, zipfile
from pathlib import Path
from urllib.request import Request
from urllib.error import HTTPError
from sync_gitcode_release import (GITHUB, API, OPENER, SyncError, require, run, fingerprint,
    gh_assets, get_release, verify_target, verify_file, upload_one, api)

TAG = 'v2.0.1'
SOURCE = '6859c8761406aa36ae2146f2dc92020e1930ebc1'
FIX = 'b9a8f352cdd4e94816b97a50c538d96814e6be70'
BUILD_SHA = FIX
RUN_ID = '51748067834'
ARTIFACTS = {
    'installer-x64': 'TubaWinUi3_Setup_2.0.1_x64.exe',
    'installer-arm64': 'TubaWinUi3_Setup_2.0.1_arm64.exe',
    'portable-x64': 'TubaWinUi3_Portable_2.0.1_x64.zip',
    'portable-arm64': 'TubaWinUi3_Portable_2.0.1_arm64.zip',
    'lite-x64': 'TubaWinUi3_Lite_2.0.1_x64.zip',
}
OLD = {
    'Tools.zip': (308150464,'f06570b7c60d494d85ac3044d7b6265a596a1a37bafb11dfd6b8b1ec0a7cec14'),
    'Tools_Lite.zip': (117231465,'edaeb50292dfa75d7461a4f88a0697c38436c121811b49573a0f2e82f145558e'),
    'TubaWinUi3_Lite_2.0.1_x64.zip': (228297105,'6162ff759c0dcd9144287cbf4d63ef007bcac5117cd80dc90217d4f91c2dd14f'),
    'TubaWinUi3_Portable_2.0.1_arm64.zip': (401256507,'e6a7e912d141276d4dd0ee48aaa4ae37fb81404ade35ead481276381ac54619b'),
    'TubaWinUi3_Portable_2.0.1_x64.zip': (417048487,'ff6d9b617ec7f6a31d73db484a593fb8990e05fd8bf482f7b7d11f9ac4efe927'),
    'TubaWinUi3_Setup_2.0.1_arm64.exe': (303614083,'4aa2a44749d47ae9e848485c7463def86ce90ac4b598d7c70822512a6fc09b9e'),
    'TubaWinUi3_Setup_2.0.1_x64.exe': (317438189,'7faf60d656dcd6a7b23076cfac5207debf97e4e85f9af3b68edc991e590797cc'),
}

def gh_release():
    return json.loads(run('gh','api',f'repos/{GITHUB}/releases/tags/{TAG}'))

def inventory(release, final, gitcode=False):
    require(release.get('tag_name') == TAG, 'Wrong release tag')
    if gitcode: verify_target(release,TAG,SOURCE)
    else:
        require(release.get('draft') is False and release.get('prerelease') is False, 'Release must be formal')
    items = {}
    for a in release.get('assets',[]):
        if gitcode and a.get('type') == 'source': continue
        name = a.get('name','')
        require(name in OLD and name not in items, 'Unapproved or duplicate attachment')
        if gitcode: require(a.get('type')=='attach','Unapproved GitCode attachment type')
        else: require(a.get('state')=='uploaded','Unfinished GitHub attachment')
        require(fingerprint(a) in (OLD[name],final[name]),f'Unexpected attachment fingerprint: {name}')
        items[name]=a
    for name in OLD.keys()-ARTIFACTS.values():
        require(name in items and fingerprint(items[name])==OLD[name],f'Tool bundle changed: {name}')
    return items

def file_fingerprint(path):
    with path.open('rb') as f: return path.stat().st_size,hashlib.file_digest(f,'sha256').hexdigest()

def build_notes(body, final):
    require(body and 'WidgetGuidePreview/Desktop.jpg' in body,'Original release screenshot/changelog missing')
    for name,(_,checksum) in final.items():
        lines=body.splitlines(keepends=True)
        old=OLD[name][1]
        found=0
        for i,line in enumerate(lines):
            if name in line and (old in line.lower() or checksum in line.lower()):
                lines[i]=re.sub(re.escape(old),checksum,line,flags=re.I)
                found+=1
        require(found==1,f'Could not locate exactly one checksum row: {name}')
        body=''.join(lines)
    note=f'\n\n### 2026-12-25 更新校验热修\n- 优先通过官网 API 获取 SHA-256；官网数据过期时回退至官方发行 API，并修正 GitHub 仓库路径。\n- 全部校验来源不可用时，提示一次并默认取消；只有用户明确确认才继续当前更新。可用清单缺失或摘要不匹配仍按独立安全逻辑处理。MSIX 工具内核下载及解压逻辑不变。\n- 仍为 2.0.1，已有同版本用户需重新下载。本次修复源码：[`{FIX[:8]}`](https://github.com/{GITHUB}/commit/{FIX})。\n'
    if '### 2026-12-25 更新校验热修' not in body:
        anchor='### SHA256 哈希值'
        require(anchor in body,'Release notes checksum heading missing')
        body=body.replace(anchor,note+'\n'+anchor,1)
    return body

def get_gc(token):
    release=get_release(token,TAG)
    require(release is not None,'Existing GitCode release not found; refusing to create other release')
    return release

def delete_gc(token, asset):
    asset_id=asset.get('id')
    require(str(asset_id).isdigit(),'Invalid GitCode attachment ID')
    req=Request(API+f'/releases/{TAG}/attach_files/{asset_id}',headers={'Authorization':f'Bearer {token}','Accept':'application/json'},method='DELETE')
    try:
        with OPENER.open(req,timeout=90) as response:
            require(response.status==204,'GitCode attachment deletion not confirmed')
    except HTTPError as e: raise SyncError(f'GitCode exact attachment deletion rejected (HTTP {e.code})') from None

def wait_current_gc(token,final,name,want):
    for i in range(24):
        try:
            release=get_gc(token)
            # A newly uploaded object may report no checksum until its callback finishes.
            rows=[a for a in release.get('assets',[]) if a.get('type')!='source' and a.get('name')==name]
            if want is None and not rows: return
            if want is not None and len(rows)==1 and rows[0].get('digest') and rows[0].get('size'):
                require(fingerprint(rows[0])==want,f'Unexpected new GitCode attachment: {name}')
                inventory(release,final,True)
                return
        except SyncError:
            raise
        time.sleep(5)
    raise SyncError(f'GitCode did not confirm desired attachment state: {name}')

def main():
    require(os.environ.get('GITHUB_REPOSITORY')==GITHUB,'Wrong repository')
    require(os.environ.get('HOTFIX_RUN_ID')==RUN_ID and os.environ.get('HOTFIX_TAG')==TAG,'Wrong run or tag')
    token=os.environ.get('GITCODE_ACCESS_TOKEN','');require(bool(token),'Missing GitCode authorization')
    status=json.loads(run('gh','run','view',RUN_ID,'--repo',GITHUB,'--json','status,conclusion,headSha,headBranch,jobs'))
    require(status['status']=='completed' and status['conclusion']=='success' and status['headSha']==BUILD_SHA and status['headBranch']=='hotfix/2.0.1-safe-mode-exit','Hotfix build not verified successful')
    require(all(j.get('conclusion')=='success' for j in status['jobs']),'A required job did not succeed')
    with tempfile.TemporaryDirectory(prefix='tuba-201-hotfix-') as d:
        base=Path(d); paths={}; final=dict(OLD)
        for artifact,name in ARTIFACTS.items():
            dest=base/artifact
            run('gh','run','download',RUN_ID,'--repo',GITHUB,'--name',artifact,'--dir',str(dest))
            files=[p for p in dest.rglob('*') if p.is_file()]
            require(len(files)==1 and files[0].name==name,'Unexpected final artifact inventory')
            path=files[0];paths[name]=path;final[name]=file_fingerprint(path)
            require(final[name][0]>50_000_000 and final[name]!=OLD[name],f'Bad or unchanged build: {name}')
            if name.endswith('.zip'):
                with zipfile.ZipFile(path) as z:
                    matches=[n for n in z.namelist() if n.replace('\\','/').lower()=='src/tubawinui3.dll']
                    require(len(matches)==1,'Program DLL missing from portable artifact')
                    payload=z.read(matches[0]);require(b'ConfirmedCrash' in payload and b'CheckPreviousNativeCrashAsync' in payload and b'ConfirmUnavailableAsync' in payload and b'AuthorizeUnverifiedAsync' in payload,'Portable DLL lacks hotfix markers')
                    entries={n.replace(chr(92),'/').lower() for n in z.namelist()}; require('src/microsoft.ui.xaml.dll' in entries and 'src/tubawinui3.pri' in entries,'WinUI runtime or PRI missing')
            else:
                with path.open('rb') as f: require(f.read(2)==b'MZ','Installer executable invalid')
            print(f'Prepared {name} {final[name][0]} SHA256 {final[name][1]}',flush=True)
        release=gh_release(); inventory(release,final)
        gc=get_gc(token); inventory(gc,final,True) # validate both destinations before first mutation
        notes=build_notes(release.get('body',''),final)
        for name,path in paths.items():
            release=gh_release(); current=inventory(release,final)
            if name not in current or fingerprint(current[name])!=final[name]:
                run('gh','release','upload',TAG,str(path),'--repo',GITHUB,'--clobber')
            current=inventory(gh_release(),final)
            require(name in current and fingerprint(current[name])==final[name],f'GitHub upload mismatch: {name}')
            print(f'GitHub verified: {name}',flush=True)
        rel=gh_release(); require(gh_assets(rel,TAG)==final,'GitHub full asset inventory mismatch')
        note_file=base/'release-notes.md';note_file.write_text(notes,encoding='utf-8')
        if rel.get('body')!=notes: run('gh','release','edit',TAG,'--repo',GITHUB,'--notes-file',str(note_file))
        rel=gh_release(); require(rel.get('body')==notes and gh_assets(rel,TAG)==final,'GitHub final verification failed')
        for name,path in paths.items():
            cur=inventory(get_gc(token),final,True)
            if name in cur and fingerprint(cur[name])==final[name]: continue
            if name in cur:
                require(fingerprint(cur[name])==OLD[name],'Refusing to remove different attachment')
                delete_gc(token,cur[name]);wait_current_gc(token,final,name,None)
            require(name not in inventory(get_gc(token),final,True),'GitCode old attachment still present')
            verify_file(path,final[name]);upload_one(token,TAG,path);wait_current_gc(token,final,name,final[name])
            print(f'GitCode verified: {name}',flush=True)
        end=get_gc(token); current=inventory(end,final,True)
        require({n:fingerprint(a) for n,a in current.items()}==final,'GitCode final inventory mismatch')
        if end.get('body')!=notes: api(token,f'/releases/{TAG}','PATCH',{'name':rel['name'],'body':notes,'release_status':'latest'})
        end=get_gc(token);require(end.get('body')==notes and {n:fingerprint(a) for n,a in inventory(end,final,True).items()}==final,'GitCode final metadata mismatch')
        print('VERIFIED: five replaced program packages, two unchanged tool bundles, same seven assets and release notes on both sites.',flush=True)

if __name__=='__main__':
    try: main()
    except SyncError as e: raise SystemExit(f'::error::{e}') from None
    except Exception as e: raise SystemExit(f'::error::Hotfix replacement failed ({type(e).__name__}); inspect current receipts before retry') from None
