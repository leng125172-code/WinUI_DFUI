"""Build a fixed standalone OpenSSL diagnostic candidate; never vendor code or device IO."""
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
    if not ok:raise ValueError(message)


def sha(raw):return hashlib.sha256(raw).hexdigest()
def read(path):return json.loads(Path(path).read_text(encoding='utf-8-sig'))
def write(path,value):path.write_text(json.dumps(value,indent=2)+'\n',encoding='utf-8')


def inputs():
    paths=[SOURCE/'probe.c',SOURCE/'source-lock.json',Path(__file__).resolve()]
    rows=[{'file':p.relative_to(ROOT).as_posix(),'sha256':sha(p.read_bytes())} for p in paths]
    return rows,sha(json.dumps(rows,sort_keys=True,separators=(',',':')).encode('utf-8'))


def machine(path):
    raw=path.read_bytes();require(len(raw)>=64 and raw[:2]==b'MZ','Not a PE: '+path.name)
    at=struct.unpack_from('<I',raw,0x3c)[0]
    require(at+24<=len(raw) and raw[at:at+4]==b'PE\0\0','Invalid PE: '+path.name)
    return struct.unpack_from('<H',raw,at+4)[0]


def unpack(archive,destination,lock):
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
    if not Path(command[0]).is_absolute():
        executable=shutil.which(command[0],path=env['PATH'])
        require(executable is not None,'Missing child-environment tool: '+command[0])
        command=[executable,*command[1:]]
    with log.open('w',encoding='utf-8') as output:
        p=subprocess.run(command,cwd=cwd,env=env,stdout=output,stderr=subprocess.STDOUT,timeout=timeout)
    require(p.returncode in accept,'Command failed: '+log.name+'; exit '+str(p.returncode))
    return p.returncode


def msvc(expected,out):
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
