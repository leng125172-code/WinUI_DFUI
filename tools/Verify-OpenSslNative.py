# ============================================================================
# 文件名称 / File Name   : Verify-OpenSslNative.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-09
# 修改记录 / History     : 2026-12-09 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 构建固定版本的独立 OpenSSL 诊断程序，不访问设备。
#                          Build a fixed standalone OpenSSL diagnostic candidate; never vendor code or device IO.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-09
# 核心职责 / Core Duty   : 将接口声明与测试输入或运行结果对应。
#                          Match interface declarations with test inputs or runtime evidence.
# 关键约束 / Constraints : 按原生接口约定核对参数宽度、句柄归属和释放顺序。
#                          Match native widths and handle ownership and release resources in order.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""构建固定版本的独立 OpenSSL 诊断程序，不访问设备。 / Build a fixed standalone OpenSSL diagnostic candidate; never vendor code or device IO.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import struct
import subprocess
import sys
import tarfile
import urllib.request

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'tools/openssl-native-smoke'
MACHINES={'x64':0x8664,'arm64':0xaa64}


def require(ok,message):
    """将不满足的前置条件作为核验失败报告，阻止继续使用无效输入。 / Stop validation on a failed precondition instead of consuming invalid input.

    Args:
        ok: require 调用所用的 ok。 / Ok supplied by the caller.
        message: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.
    """
    if not ok:raise ValueError(message)


def sha(raw):
    """按原始字节计算内容摘要，比较前不能擅自转换编码或换行。 / Hash the original bytes without normalizing encoding or line endings.

    Args:
        raw: sha 调用所用的 raw。 / Raw supplied by the caller.

    Returns:
        供内容比对的摘要。 / Content digest for comparison.
    """
    return hashlib.sha256(raw).hexdigest()
def read(path):
    """从输入读取结构化记录，后续核验仍需检查字段和来源。 / Decode the input record. Callers must still validate its fields and provenance.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        反序列化后的记录。 / Decoded structured record.
    """
    return json.loads(Path(path).read_text(encoding='utf-8-sig'))
def write(path,value):
    """写入 Verify-OpenSslNative.py 的输出，调用方负责选择目标路径。 / Persist the Verify-OpenSslNative.py result at the caller-selected destination.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        value: write 调用所用的 value。 / Value supplied by the caller.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
    path.write_text(json.dumps(value,indent=2)+'\n',encoding='utf-8')


def inputs():
    """为 Verify-OpenSslNative.py 处理 inputs，结果仅对应当前输入。 / Handle inputs for the current Verify-OpenSslNative.py inputs.

    Returns:
        inputs 针对本次输入的结果。 / Result of inputs for this input.
    """
    paths=[SOURCE/'probe.c',SOURCE/'source-lock.json',Path(__file__).resolve()]
    rows=[{'file':p.relative_to(ROOT).as_posix(),'sha256':sha(p.read_bytes())} for p in paths]
    return rows,sha(json.dumps(rows,sort_keys=True,separators=(',',':')).encode('utf-8'))


def machine(path):
    """为 Verify-OpenSslNative.py 处理 machine，结果仅对应当前输入。 / Handle machine for the current Verify-OpenSslNative.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        machine 针对本次输入的结果。 / Result of machine for this input.
    """
    raw=path.read_bytes();require(len(raw)>=64 and raw[:2]==b'MZ','Not a PE: '+path.name)
    at=struct.unpack_from('<I',raw,0x3c)[0]
    require(at+24<=len(raw) and raw[at:at+4]==b'PE\0\0','Invalid PE: '+path.name)
    return struct.unpack_from('<H',raw,at+4)[0]


def unpack(archive,destination,lock):
    """为 Verify-OpenSslNative.py 处理 unpack，结果仅对应当前输入。 / Handle unpack for the current Verify-OpenSslNative.py inputs.

    Args:
        archive: unpack 调用所用的 archive。 / Archive supplied by the caller.
        destination: unpack 调用所用的 destination。 / Destination supplied by the caller.
        lock: unpack 调用所用的 lock。 / Lock supplied by the caller.

    Returns:
        unpack 针对本次输入的结果。 / Result of unpack for this input.
    """
    require(archive.is_file() and not archive.is_symlink(),'Invalid archive path')
    require(archive.stat().st_size==lock['bytes'] and sha(archive.read_bytes())==lock['sha256'],
            'Archive length/SHA256 differs from fixed official input')
    prefix='openssl-'+lock['version'];seen=set();total=0
    with tarfile.open(archive,'r:gz') as tar:
        members=tar.getmembers();require(0<len(members)<=10000,'Unexpected archive member count')
        for member in members:
            path=PurePosixPath(member.name);parts=member.name.split('/')
            require(not path.is_absolute() and parts[0]==prefix and
                    all(p not in ('','.','..') for p in parts) and
                    not any(c in member.name for c in '\\:\0') and
                    (member.isdir() or member.isfile()),'Unsafe archive member')
            require(member.name.casefold() not in seen,'Duplicate/colliding archive member')
            seen.add(member.name.casefold());total+=member.size
        require(total<=256*1024*1024,'Expanded archive too large')
        license_bytes=tar.extractfile(prefix+'/LICENSE.txt').read()
        require(sha(license_bytes)==lock['licenseSha256'],'License input drift')
        # All entries were checked before the first write. No links are allowed.
        tar.extractall(destination,members=members,filter='data')
    return destination/prefix,{'Members':len(members),'ExpandedBytes':total}


def run(command,log,cwd,env,timeout=1800,accept=(0,)):
    # Windows CreateProcess does not use the supplied child's PATH to locate
    # an unqualified executable. Resolve against the reviewed child toolchain
    # explicitly instead of silently falling back to a parent tool installation.
    """执行指定子进程，依据进程退出状态判定是否可使用输出。 / Run a child process and use its exit status to interpret the output.

    Args:
        command: run 调用所用的 command。 / Command supplied by the caller.
        log: run 调用所用的 log。 / Log supplied by the caller.
        cwd: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        env: run 调用所用的 env。 / Env supplied by the caller.
        timeout: run 调用所用的 timeout。 / Timeout supplied by the caller.
        accept: run 调用所用的 accept。 / Accept supplied by the caller.

    Returns:
        run 针对本次输入的结果。 / Result of run for this input.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
    if not Path(command[0]).is_absolute():
        executable=shutil.which(command[0],path=env['PATH'])
        require(executable is not None,'Missing child-environment tool: '+command[0])
        command=[executable,*command[1:]]
    with log.open('w',encoding='utf-8') as output:
        p=subprocess.run(command,cwd=cwd,env=env,stdout=output,stderr=subprocess.STDOUT,timeout=timeout)
    require(p.returncode in accept,'Command failed: '+log.name+'; exit '+str(p.returncode))
    return p.returncode


def msvc(expected,out):
    """为 Verify-OpenSslNative.py 处理 msvc，结果仅对应当前输入。 / Handle msvc for the current Verify-OpenSslNative.py inputs.

    Args:
        expected: 用于独立比对的预期值。 / Reference value used for comparison.
        out: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        msvc 针对本次输入的结果。 / Result of msvc for this input.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        运行外部进程。 / Starts an external process.
    """
    vswhere=Path(os.environ['ProgramFiles(x86)'])/'Microsoft Visual Studio/Installer/vswhere.exe'
    p=subprocess.run([str(vswhere),'-latest','-products','*','-property','installationPath'],
                     capture_output=True,text=True,encoding='utf-8',check=True,timeout=30)
    install=p.stdout.strip();require(install and '\n' not in install and '"' not in install,'Ambiguous VS installation')
    dev=Path(install)/'Common7/Tools/VsDevCmd.bat';require(dev.is_file(),'Missing VS developer environment')
    setup=out/'compiler-environment.cmd'
    setup.write_text('@echo off\ncall "'+str(dev)+'" -no_logo -arch='+expected+' -host_arch='+expected+
                     '\nif errorlevel 1 exit /b 1\nset\n',encoding='utf-8')
    p=subprocess.run(['cmd.exe','/d','/c',str(setup)],capture_output=True,text=True,encoding='utf-8',
                     errors='replace',check=True,timeout=60)
    env=os.environ.copy()
    allowed={'PATH','INCLUDE','LIB','LIBPATH','VCTOOLSINSTALLDIR','VSINSTALLDIR','WINDOWSSDKDIR',
             'VSCMD_ARG_HOST_ARCH','VSCMD_ARG_TGT_ARCH','WINDOWSSDKVERSION','UCRTVERSION','UNIVERSALCRTSDKDIR'}
    selected={}
    for line in p.stdout.splitlines():
        key,sep,value=line.partition('=')
        if sep and key.upper() in allowed:env[key.upper()]=value;selected[key.upper()]=value
    require(selected.get('VSCMD_ARG_HOST_ARCH')==expected and selected.get('VSCMD_ARG_TGT_ARCH')==expected,
            'Native compiler host/target mismatch')
    # Child processes only; never write the machine's PATH, registry or profile.
    for key in list(env):
        if key.upper() in allowed and key not in allowed:del env[key]
    for name in ('cl.exe','nmake.exe','dumpbin.exe'):
        path=shutil.which(name,path=env['PATH']);require(path is not None,'Missing tool: '+name)
        require(machine(Path(path))==MACHINES[expected],'Compiler tool is not native: '+name)
        selected[name]={'path':path,'sha256':sha(Path(path).read_bytes())}
    perl=shutil.which('perl.exe',path=env['PATH']);require(perl is not None,'Windows Perl required')
    p=subprocess.run([perl,'-MConfig','-e','print $Config{osname}'],env=env,capture_output=True,
                     text=True,encoding='utf-8',check=True,timeout=30)
    require(p.stdout.strip()=='MSWin32','A native Windows Perl environment is required, not MSYS/Cygwin')
    selected['perl.exe']={'path':perl,'sha256':sha(Path(perl).read_bytes()),'peMachine':machine(Path(perl))}
    write(out/'toolchain.json',selected)
    return env,perl


def verify_runtime(result,expected,fingerprint):
    """核对 Verify-OpenSslNative.py 的输入约束，检查范围包括 Status, Architecture, SourceFingerprint, Version。 / Check Verify-OpenSslNative.py invariants including Status, Architecture, SourceFingerprint, Version.

    Args:
        result: 待处理的原始输入，不能预先视作已通过。 / Original input whose validity must not be assumed.
        expected: 用于独立比对的预期值。 / Reference value used for comparison.
        fingerprint: verify_runtime 调用所用的 fingerprint。 / Fingerprint supplied by the caller.
    """
    require(result['Status']=='PASS_OPENSSL_NATIVE_LOCAL_NOT_VENDOR_ABI_OR_TLS_ACCEPTANCE','Unexpected runtime status')
    require(result['Architecture']==expected and result['SourceFingerprint']==fingerprint,'Wrong architecture/source')
    require(result['Version']=='3.5.10' and result['NativeOsAndProcessMatched'] is True,'Unexpected native SDK identity')
    for key,value in {'PointerBytes':8,'SizeTBytes':8,'CLongBytes':4,'Iterations':32,'SSLFreeCalls':32,
                      'ExplicitBIOFreeCalls':32,'BIOsTransferredToSSL':64,'CryptoFreeCalls':32}.items():
        require(type(result[key]) is int and result[key]==value,'Unexpected local counter/type width: '+key)
    for key in ('NetworkOrDeviceIo','VendorCodeExecuted','ManagedBindingAbiAccepted',
                'TlsHandshakeOrCertificateValidationAccepted','AllocatorLeakCheckAccepted'):
        require(result[key] is False,'Unexpected expanded acceptance: '+key)


def main():
    """执行 Verify-OpenSslNative.py 入口流程，汇总本次运行的输出和失败状态。 / Drive Verify-OpenSslNative.py and report the outcome of this invocation.

    Side effects:
        修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
    """
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--expected',choices=MACHINES,required=True)
    parser.add_argument('--output',type=Path,required=True)
    parser.add_argument('--archive',type=Path)
    args=parser.parse_args();require(sys.platform=='win32','Native Windows execution required')
    out=args.output.resolve();require(out.is_relative_to(ROOT/'artifacts') and not out.exists(),'Fresh repository artifacts directory required')
    out.mkdir(parents=True);rows,fp=inputs();lock=read(SOURCE/'source-lock.json')
    write(out/'source-inputs.json',{'SourceFingerprint':fp,'Inputs':rows,'Lock':lock})
    env,perl=msvc(args.expected,out)
    archive=args.archive.resolve() if args.archive else out/'source.tar.gz'
    if args.archive is None:
        with urllib.request.urlopen(lock['url'],timeout=120) as response:
            require(response.url.startswith('https://'),'Non-HTTPS source redirect')
            with archive.open('xb') as output:
                remaining=lock['bytes']+1
                while remaining:
                    block=response.read(min(1024*1024,remaining))
                    if not block:break
                    output.write(block);remaining-=len(block)
    source,archive_info=unpack(archive,out,lock)
    target='VC-WIN64A' if args.expected=='x64' else 'VC-WIN64-ARM'
    prefix=out/'sdk-install-not-used'
    run([perl,'Configure',target,*lock['configureOptions'],'--prefix='+str(prefix),
         '--openssldir='+str(out/'empty-config')],out/'configure.log',source,env,300)
    run(['nmake.exe','/nologo','build_sw'],out/'build.log',source,env,2400)
    dlls=[]
    for kind in ('crypto','ssl'):
        paths=list(source.glob('lib'+kind+'-3*.dll'));require(len(paths)==1,'Ambiguous SDK DLL: '+kind)
        dll=paths[0];require(machine(dll)==MACHINES[args.expected],'SDK DLL machine mismatch')
        run(['dumpbin.exe','/nologo','/exports',str(dll)],out/(kind+'-exports.log'),source,env,60)
        dlls.append({'Library':'lib'+kind,'File':dll.name,'Sha256':sha(dll.read_bytes()),'Machine':machine(dll),
                     'ExportsFile':kind+'-exports.log','ExportsSha256':sha((out/(kind+'-exports.log')).read_bytes())})
    require(all(re.fullmatch(r'lib(crypto|ssl)-3(-x64|-arm64)?\.dll',d['File']) for d in dlls),'Unexpected DLL name')
    (out/'source_fingerprint.h').write_text('#define DFUI_SOURCE_FINGERPRINT "'+fp+'"\n'+
        '#define DFUI_CRYPTO_DLL "'+dlls[0]['File']+'"\n#define DFUI_SSL_DLL "'+dlls[1]['File']+'"\n',encoding='utf-8')
    executable=out/'native-probe.exe'
    run(['cl.exe','/nologo','/std:c11','/W4','/WX','/MD','/I'+str(source/'include'),'/I'+str(out),
         str(SOURCE/'probe.c'),'/Fo'+str(out/'probe.obj'),'/Fe'+str(executable),'/link',
         '/LIBPATH:'+str(source),'libssl.lib','libcrypto.lib'],out/'probe-build.log',out,env,180)
    require(machine(executable)==MACHINES[args.expected],'Probe PE machine mismatch')
    # Search only the just-built SDK first; the report records its exact bytes.
    env['PATH']=str(source)+os.pathsep+env['PATH']
    run([str(executable),args.expected],out/'runtime.log',out,env,60)
    result=read(out/'runtime.log');verify_runtime(result,args.expected,fp)
    for key,dll in zip(('LoadedCryptoPath','LoadedSslPath'),dlls):
        loaded=Path(result[key]);require(loaded.samefile(source/dll['File']) and sha(loaded.read_bytes())==dll['Sha256'],
                                        'Loaded native DLL differs from this build: '+key)
    run([str(executable),'arm64' if args.expected=='x64' else 'x64'],out/'wrong-architecture.log',out,env,60,(1,))
    require(inputs()==(rows,fp),'Probe source inputs changed')
    shutil.copyfile(source/'LICENSE.txt',out/'LICENSE-OpenSSL.txt')
    write(out/'report.json',{'Status':'PASS_OPENSSL_NATIVE_DIAGNOSTIC_LIMITED','SourceFingerprint':fp,'Inputs':rows,
          'SdkSource':lock,'Archive':archive_info,'ConfigureTarget':target,'Runtime':result,'Dlls':dlls,
          'ProbeSha256':sha(executable.read_bytes()),'WrongArchitectureArgumentRejected':True,
          'UpstreamFullTestSuiteRun':False,'IndependentPgpTrustAccepted':False,'ProductionOrVendorAbiAccepted':False,
          'Scope':'Standalone no-asm diagnostic SDK; memory objects only; no vendor binding, TLS handshake, wire protocol or hardware acceptance'})
    print('PASS_OPENSSL_NATIVE_DIAGNOSTIC_LIMITED: '+args.expected)


if __name__=='__main__':
    try:main()
    except (ValueError,OSError,KeyError,subprocess.SubprocessError,tarfile.TarError) as error:
        print('FAIL_OPENSSL_NATIVE_DIAGNOSTIC: '+str(error),file=sys.stderr);raise SystemExit(1)
