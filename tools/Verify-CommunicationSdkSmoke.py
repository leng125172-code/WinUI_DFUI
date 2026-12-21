# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationSdkSmoke.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 在 Windows 下验证 SDK 初始化，不打开通信端口。
#                          Run an original Windows-only unopened SDK smoke; no vendor implementation or port I/O.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-08
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""在 Windows 下验证 SDK 初始化，不打开通信端口。 / Run an original Windows-only unopened SDK smoke; no vendor implementation or port I/O.
"""
import argparse
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
import zipfile

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'tools/communication-sdk-smoke'
FILES=['CommunicationSdkSmoke.csproj','Program.cs','Directory.Build.props','Directory.Build.targets',
       'Directory.Packages.props','NuGet.config','packages.lock.json']
NUGET='https://api.nuget.org/v3/index.json'
DIRECT={'System.IO.Ports':'10.0.15','Newtonsoft.Json':'13.0.4','Microsoft.Extensions.Hosting':'10.0.15'}
# Reviewed NuGet.org archives, including their repository signatures. Signed
# NuGet contentHash is not the SHA512 of the complete signed ZIP. Pin its
# actual bytes too; matching editable cache/lock metadata alone is insufficient.
ARCHIVES={
    'System.IO.Ports/10.0.15':'5961a4c1946e4115cb32c4bb3d37e7b3362ca9905c934edc9c92b5283bd07fb5',
    'Newtonsoft.Json/13.0.4':'f09081d457405baf35a973fa0c50d6bf272ed683f2568c5a620a49da952f6529',
    'Microsoft.Extensions.Hosting/10.0.15':'66ac14c505e612f376a2fe5fcfec992588b6a4c1ce82c64a427fe24aa447502c',
}
EXPORTS={'CreateFileW','GetCommState','SetCommState','SetCommTimeouts','CancelIoEx','CloseHandle'}


def require(ok,message):
    """将不满足的前置条件作为核验失败报告，阻止继续使用无效输入。 / Stop validation on a failed precondition instead of consuming invalid input.

    Args:
        ok: require 调用所用的 ok。 / Ok supplied by the caller.
        message: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.
    """
    if not ok:raise ValueError(message)


def sha(data):
    """按原始字节计算内容摘要，比较前不能擅自转换编码或换行。 / Hash the original bytes without normalizing encoding or line endings.

    Args:
        data: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.

    Returns:
        供内容比对的摘要。 / Content digest for comparison.
    """
    return hashlib.sha256(data).hexdigest()
def read(path):
    """从输入读取结构化记录，后续核验仍需检查字段和来源。 / Decode the input record. Callers must still validate its fields and provenance.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        反序列化后的记录。 / Decoded structured record.
    """
    return json.loads(Path(path).read_text(encoding='utf-8-sig'))


def source_inputs(source=SOURCE,script=Path(__file__)):
    """为 Verify-CommunicationSdkSmoke.py 处理 source inputs，结果仅对应当前输入。 / Handle source inputs for the current Verify-CommunicationSdkSmoke.py inputs.

    Args:
        source: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        script: source_inputs 调用所用的 script。 / Script supplied by the caller.

    Returns:
        source_inputs 针对本次输入的结果。 / Result of source inputs for this input.
    """
    rows=[{'file':name,'sha256':sha((source/name).read_bytes())} for name in FILES]
    rows.append({'file':'Verify-CommunicationSdkSmoke.py','sha256':sha(script.read_bytes())})
    fingerprint=sha(json.dumps(rows,sort_keys=True,separators=(',',':')).encode('utf-8'))
    return rows,fingerprint


def verify_runtime(result,expected,fingerprint,hashes):
    """核对 Verify-CommunicationSdkSmoke.py 的输入约束，检查范围包括 Status, SourceFingerprint, OSArchitecture, ProcessArchitecture。 / Check Verify-CommunicationSdkSmoke.py invariants including Status, SourceFingerprint, OSArchitecture, ProcessArchitecture.

    Args:
        result: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.
        expected: 用于独立比对的预期值。 / Reference value used for comparison.
        fingerprint: verify_runtime 调用所用的 fingerprint。 / Fingerprint supplied by the caller.
        hashes: 用于独立比对的预期值。 / Reference value used for comparison.
    """
    require(result['Status']=='PASS_WINDOWS_SDK_UNOPENED_SMOKE_NOT_SERIAL_IO_OR_DRIVER_ACCEPTANCE','Unexpected runtime status')
    require(result['SourceFingerprint']==fingerprint,'Stale runtime/source fingerprint')
    require(result['OSArchitecture'].lower()==expected==result['ProcessArchitecture'].lower(),'Wrong native architecture')
    for key,value in {'Iterations':32,'Created':32,'DisposedEvents':32,'UnopenedChecks':96,
                      'UnexpectedEvents':0,'RegistrationAndStartConstructedPorts':0,'JsonChecks':4}.items():
        require(type(result[key]) is int and result[key]==value,'Unexpected ownership/JSON counter: '+key)
    for key in ['DevicePortsOpened','PortIoPerformed','SerialCloseWakeupOrDrainAccepted','ResolvedExportsInvoked',
                'VendorCodeReferencedOrExecuted','CompleteProtocolOrNativeAbiAccepted']:
        require(result[key] is False,'Unexpected expanded runtime claim: '+key)
    require(result['MalformedJsonRejected'] is True,'Malformed JSON not rejected')
    exports=result['Kernel32ExportsResolved']
    require(len(exports)==len(EXPORTS) and set(exports)==EXPORTS,'Incomplete/duplicate native export observation')
    assemblies=result['Assemblies']
    require(len(assemblies)==len(hashes) and {a['Name'] for a in assemblies}==set(hashes),'Unexpected loaded SDK assemblies')
    for assembly in assemblies:
        require(assembly['File']==assembly['Name']+'.dll' and
                re.fullmatch('[0-9a-f]{64}',assembly['Sha256']) and assembly['Sha256']==hashes[assembly['Name']],
                'Loaded SDK bytes differ from official package: '+assembly['Name'])


def loaded_package_hashes(assets,lock,cache):
    """为 Verify-CommunicationSdkSmoke.py 处理 loaded package hashes，结果仅对应当前输入。 / Handle loaded package hashes for the current Verify-CommunicationSdkSmoke.py inputs.

    Args:
        assets: loaded_package_hashes 调用所用的 assets。 / Assets supplied by the caller.
        lock: loaded_package_hashes 调用所用的 lock。 / Lock supplied by the caller.
        cache: loaded_package_hashes 调用所用的 cache。 / Cache supplied by the caller.

    Returns:
        loaded_package_hashes 针对本次输入的结果。 / Result of loaded package hashes for this input.
    """
    require(set(assets['targets'])=={'net10.0'},'Unexpected target graph')
    framework=assets['project']['frameworks']['net10.0']
    require(set(framework.get('frameworkReferences',{}))=={'Microsoft.NETCore.App'},'UI/extra framework reference')
    require(set(framework['dependencies'])==set(DIRECT),'Unexpected direct dependencies')
    require(set(assets['project']['restore']['sources'])=={NUGET},'Unexpected restore source: '+repr(sorted(assets['project']['restore']['sources'])))
    require(len(assets['packageFolders'])==1 and Path(next(iter(assets['packageFolders']))).resolve()==cache.resolve(),'Unexpected package cache')
    require(all(lib['type']=='package' for lib in assets['libraries'].values()),'ProjectReference in isolated consumer')
    require(not any(term in key.lower() for key in assets['libraries'] for term in
                    ['hslcommunication','winui','windowsdesktop','winforms','presentationframework']),'Vendor/UI package in smoke graph')
    target=assets['targets']['net10.0'];expected={};proof=[]
    for identity,version in DIRECT.items():
        key=identity+'/'+version;library=assets['libraries'][key]
        require(framework['dependencies'][identity]['version']=='['+version+', '+version+']','Unpinned root')
        require(lock['dependencies']['net10.0'][identity]['resolved']==version,'Lock version mismatch')
        relative=library['path'];require(relative==identity.lower()+'/'+version,'Unexpected package path')
        directory=cache/relative
        require(not any(p.is_symlink() for p in [directory,*directory.parents]),'Symlink in cache path')
        archive=directory/(identity.lower()+'.'+version+'.nupkg')
        require(not archive.is_symlink() and archive.stat().st_size<=64*1024*1024,'Invalid archive')
        raw=archive.read_bytes()
        require(sha(raw)==ARCHIVES[key],'Archive differs from reviewed NuGet.org bytes')
        require((directory/(archive.name+'.sha512')).read_text(encoding='utf-8-sig').strip()==
                base64.b64encode(hashlib.sha512(raw).digest()).decode(),'Archive SHA512 mismatch')
        metadata=read(directory/'.nupkg.metadata')
        require(metadata['source']==NUGET and metadata['contentHash']==lock['dependencies']['net10.0'][identity]['contentHash'],
                'Source/content lock mismatch')
        selected=target[key]
        candidates=[name for name,info in selected.get('runtimeTargets',{}).items()
                    if info.get('rid')=='win' and info.get('assetType')=='runtime' and name.endswith('/'+identity+'.dll')]
        if not candidates:candidates=[name for name in selected['runtime'] if name.endswith('/'+identity+'.dll')]
        require(len(candidates)==1,'Ambiguous loaded implementation')
        payload=candidates[0]
        require(not Path(payload).is_absolute() and all(p not in ('','.','..') for p in payload.split('/')),'Invalid payload path')
        path=directory/payload
        require(not any(p.is_symlink() for p in [path,*path.parents]) and path.stat().st_size<=64*1024*1024,'Invalid payload')
        with zipfile.ZipFile(archive) as zipped:
            require(zipped.read(payload)==path.read_bytes(),'Cached runtime payload differs from archive')
            spec=next(n for n in zipped.namelist() if n.lower().endswith('.nuspec') and '/' not in n)
            info=ET.fromstring(zipped.read(spec)).find('{*}metadata')
            require(info is not None and info.findtext('{*}id','').casefold()==identity.casefold() and
                    info.findtext('{*}version','')==version and info.findtext('{*}license','')=='MIT','Unexpected identity/license')
        expected[identity]=sha(path.read_bytes())
        proof.append({'package':key,'source':NUGET,'archiveSha256':sha(raw),'runtimePayload':payload,
                      'runtimeSha256':expected[identity],'licenseDeclaration':'MIT'})
    return expected,proof


def run(command,log,timeout=600):
    """执行指定子进程，依据进程退出状态判定是否可使用输出。 / Run a child process and use its exit status to interpret the output.

    Args:
        command: run 调用所用的 command。 / Command supplied by the caller.
        log: run 调用所用的 log。 / Log supplied by the caller.
        timeout: run 调用所用的 timeout。 / Timeout supplied by the caller.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
    with log.open('w',encoding='utf-8') as output:
        result=subprocess.run(command,stdout=output,stderr=subprocess.STDOUT,text=True,encoding='utf-8',timeout=timeout)
    require(result.returncode==0,'Command failed; see '+log.name)


def main():
    """执行 Verify-CommunicationSdkSmoke.py 入口流程，汇总本次运行的输出和失败状态。 / Drive Verify-CommunicationSdkSmoke.py and report the outcome of this invocation.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        运行外部进程。 / Starts an external process.
    """
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--expected',choices=['x64','arm64'],required=True)
    parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args();out=args.output.resolve()
    require(not out.exists(),'Output must be a fresh evidence directory')
    out.mkdir(parents=True)
    inputs,fingerprint=source_inputs();cache=out/'cache'
    project=SOURCE/'CommunicationSdkSmoke.csproj'
    run(['dotnet','restore',str(project),'--configfile',str(SOURCE/'NuGet.config'),
         '--packages',str(cache),'--locked-mode','-warnaserror'],out/'restore.log')
    assets=read(SOURCE/'obj/project.assets.json')
    # Preserve the actual restore graph before validation so a rejected source
    # or framework graph is diagnosable from the job's evidence artifact.
    (out/'project.assets.json').write_text(json.dumps(assets,indent=2)+'\n',encoding='utf-8')
    hashes,packages=loaded_package_hashes(assets,read(SOURCE/'packages.lock.json'),cache)
    publish=out/'publish'
    run(['dotnet','publish',str(project),'-c','Release','--no-restore','--self-contained','false',
         '-p:DfuiSmokeSourceFingerprint='+fingerprint,'-o',str(publish),'-warnaserror'],out/'publish.log')
    runtime=out/'runtime.json'
    run(['dotnet',str(publish/'CommunicationSdkSmoke.dll'),args.expected,str(runtime)],out/'runtime.log',120)
    result=read(runtime);verify_runtime(result,args.expected,fingerprint,hashes)
    negative=out/'wrong-architecture.json'
    with (out/'wrong-architecture.log').open('w',encoding='utf-8') as log:
        rejected=subprocess.run(['dotnet',str(publish/'CommunicationSdkSmoke.dll'),
            'arm64' if args.expected=='x64' else 'x64',str(negative)],stdout=log,stderr=subprocess.STDOUT,timeout=120)
    require(rejected.returncode!=0 and not negative.exists(),'Wrong-architecture invocation did not fail closed')
    require(source_inputs()==(inputs,fingerprint),'Probe inputs changed during verification')
    report={'Status':'PASS_WINDOWS_SDK_RUNTIME_AND_LOADED_PACKAGE_BYTES_LIMITED',
            'SourceFingerprint':fingerprint,'SourceInputs':inputs,'Runtime':result,'Packages':packages,
            'PackageGraphCount':len(assets['libraries']),'WrongArchitectureRejected':True,
            'ProbeAssemblySha256':sha((publish/'CommunicationSdkSmoke.dll').read_bytes()),
            'IndependentSignatureTrustVerified':False,'SerialIoOrDriverAcceptance':False,
            'Scope':'Unopened SDK objects, synthetic JSON/Host and selected OS exports only; no ports, vendor code, complete ABI or protocol acceptance'}
    (out/'report.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
    print('PASS_WINDOWS_SDK_RUNTIME_AND_LOADED_PACKAGE_BYTES_LIMITED: '+args.expected)


if __name__=='__main__':
    try:main()
    except (ValueError,OSError,KeyError,StopIteration,subprocess.SubprocessError,ET.ParseError,zipfile.BadZipFile) as error:
        print('FAIL_WINDOWS_SDK_SMOKE: '+str(error),file=sys.stderr);raise SystemExit(1)
