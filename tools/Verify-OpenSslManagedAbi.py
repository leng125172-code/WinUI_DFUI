"""Independent official-SDK Windows ABI experiment. Never builds/loads vendor bindings or connects devices."""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'tools/openssl-managed-abi'
module=importlib.util.spec_from_file_location('native_sdk',ROOT/'tools/Verify-OpenSslNative.py')
native=importlib.util.module_from_spec(module);module.loader.exec_module(native)


def require(ok,message):
    if not ok:raise ValueError(message)


def sha(raw):return hashlib.sha256(raw).hexdigest()
def read(path):return json.loads(Path(path).read_text(encoding='utf-8-sig'))
def write(path,value):path.write_text(json.dumps(value,indent=2)+'\n',encoding='utf-8')


def inputs():
    paths=[SOURCE/'shim.c',SOURCE/'Program.cs',SOURCE/'OpenSslManagedAbi.csproj',SOURCE/'packages.lock.json',
           Path(__file__).resolve(),ROOT/'tools/Verify-OpenSslNative.py',ROOT/'tools/openssl-native-smoke/probe.c',
           ROOT/'tools/openssl-native-smoke/source-lock.json']
    rows=[{'file':p.relative_to(ROOT).as_posix(),'sha256':sha(p.read_bytes())} for p in paths]
    return rows,sha(json.dumps(rows,sort_keys=True,separators=(',',':')).encode('utf-8'))


def verify_runtime(report,expected,fingerprint,manifest):
    require(report['Status']=='PASS_OPENSSL_MANAGED_ABI_LOCAL_LIMITED' and report['SourceFingerprint']==fingerprint and
            report['Architecture']==expected and report['Version']=='3.5.10' and report['NativeOsAndProcessMatched'] is True,
            'ABI architecture/source/SDK identity mismatch')
    for key,value in {'CLongBytes':4,'SizeTBytes':8,'PointerBytes':8,'SignedBoundaryCases':5,'UnsignedBoundaryCases':5,
                      'WantPredicateCases':9,'LiveWantFalseChecks':32,'BioRetryChecks':96,'ContextCtrlChecks':32,'BioCtrlChecks':32,
                      'ErrorHighBitChecks':32,'ManagedCryptoFreeCalls':64,'NativeMacroFreeCalls':32,'SSLFreeCalls':32,
                      'BIOFreeCalls':32,'OwnedModuleHandlesFreed':3}.items():
        require(type(report[key]) is int and report[key]==value,'ABI case/release count differs: '+key)
    for key in ['VendorCodeExecuted','OriginalBindingsPatched','AllVendorAbiAccepted','NetworkOrDeviceIo',
                'TlsHandshakeExecuted','LeakAuditAccepted','ProductionSelectionAccepted']:
        require(report[key] is False,'Expanded ABI acceptance: '+key)
    modules=report['LoadedModules'];require(len(modules)==3 and {m['Kind'] for m in modules}=={'Crypto','Ssl','Shim'},'Incomplete loaded modules')
    for item in modules:
        expected_module=manifest[item['Kind']]
        require(item['Sha256']==expected_module['Sha256'] and
                Path(item['Path']).resolve()==Path(expected_module['Path']).resolve(),'Actually loaded module identity differs')


def verify_module_files(report,manifest,expected):
    for item in report['LoadedModules']:
        path=Path(item['Path'])
        require(not any(p.is_symlink() for p in [path,*path.parents]) and
                sha(path.read_bytes())==manifest[item['Kind']]['Sha256'] and native.machine(path)==native.MACHINES[expected],
                'Loaded module bytes/PE/links differ')


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--expected',choices=['x64','arm64'],required=True)
    parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args();out=args.output.resolve()
    require(sys.platform=='win32','Native Windows execution required')
    require(out.is_relative_to(ROOT/'artifacts') and not out.exists(),'Fresh private-to-job artifact output required')
    out.mkdir(parents=True);rows,fp=inputs();write(out/'source-inputs.json',{'Inputs':rows,'SourceFingerprint':fp})
    # Rebuild the fixed SDK in this native job; no binary artifact or system installation is reused.
    sdk_out=out/'sdk'
    native.run([sys.executable,str(ROOT/'tools/Verify-OpenSslNative.py'),'--expected',args.expected,'--output',str(sdk_out)],
               out/'sdk-driver.log',ROOT,os.environ.copy(),3300)
    sdk_report=read(sdk_out/'report.json')
    require(sdk_report['Status']=='PASS_OPENSSL_NATIVE_DIAGNOSTIC_LIMITED' and
            sdk_report['Runtime']['Architecture']==args.expected and sdk_report['ProductionOrVendorAbiAccepted'] is False,
            'Parent SDK diagnostic not qualified')
    native.verify_runtime(sdk_report['Runtime'],args.expected,sdk_report['SourceFingerprint'])
    sdk_root=sdk_out/('openssl-'+sdk_report['SdkSource']['version']);env,_=native.msvc(args.expected,out)
    (out/'abi_fingerprint.h').write_text('#define DFUI_ABI_FINGERPRINT "'+fp+'"\n',encoding='utf-8')
    shim=out/'dfui-openssl-abi-probe.dll'
    native.run(['cl.exe','/nologo','/std:c11','/W4','/WX','/MD','/LD','/I'+str(sdk_root/'include'),'/I'+str(out),
                str(SOURCE/'shim.c'),'/Fo'+str(out/'shim.obj'),'/link','/OUT:'+str(shim),'/LIBPATH:'+str(sdk_root),
                'libssl.lib','libcrypto.lib'],out/'shim-build.log',out,env,180)
    require(native.machine(shim)==native.MACHINES[args.expected],'Shim architecture mismatch')
    manifest={'ExpectedArchitecture':args.expected,'SourceFingerprint':fp}
    for kind,library in [('Crypto','libcrypto'),('Ssl','libssl')]:
        item=next(d for d in sdk_report['Dlls'] if d['Library']==library);path=sdk_root/item['File']
        require(sha(path.read_bytes())==item['Sha256'],'SDK changed after diagnostic')
        manifest[kind]={'Path':str(path),'Sha256':item['Sha256']}
    manifest['Shim']={'Path':str(shim),'Sha256':sha(shim.read_bytes())};write(out/'manifest.json',manifest)
    publish=out/'publish';cache=out/'cache'
    native.run(['dotnet','restore',str(SOURCE/'OpenSslManagedAbi.csproj'),'--locked-mode','--packages',str(cache),'-warnaserror'],
               out/'managed-restore.log',ROOT,env,180)
    native.run(['dotnet','publish',str(SOURCE/'OpenSslManagedAbi.csproj'),'-c','Release','--no-restore','--self-contained','false',
                '-p:DfuiOpenSslAbiFingerprint='+fp,'-o',str(publish),'-warnaserror'],out/'managed-build.log',ROOT,env,180)
    env['PATH']=str(sdk_root)+os.pathsep+env['PATH']
    entry=publish/'OpenSslManagedAbi.dll'
    native.run(['dotnet',str(entry),str(out/'manifest.json'),str(out/'runtime.json')],out/'managed-runtime.log',out,env,60)
    result=read(out/'runtime.json');verify_runtime(result,args.expected,fp,manifest);verify_module_files(result,manifest,args.expected)
    wrong=dict(manifest,ExpectedArchitecture='arm64' if args.expected=='x64' else 'x64');write(out/'wrong-architecture.json',wrong)
    native.run(['dotnet',str(entry),str(out/'wrong-architecture.json'),str(out/'unexpected-report.json')],
               out/'wrong-architecture.log',out,env,60,(1,))
    require(not (out/'unexpected-report.json').exists(),'Wrong architecture wrote a passing report')
    require(inputs()==(rows,fp),'Diagnostic source drift')
    write(out/'report.json',{'Status':'PASS_OPENSSL_MANAGED_ABI_LIMITED','SourceFingerprint':fp,'Inputs':rows,'Runtime':result,
                           'ParentNativeReportSha256':sha((sdk_out/'report.json').read_bytes()),'ManagedAssemblySha256':sha(entry.read_bytes()),
                           'WrongArchitectureRejected':True,'VendorBindingsOrProductionAccepted':False,
                           'Scope':'Selected standalone LLP64/macros/allocator cases only; no vendor patch, TLS, wire/field or leak acceptance'})
    print('PASS_OPENSSL_MANAGED_ABI_LIMITED: '+args.expected)


if __name__=='__main__':
    try:main()
    except (ValueError,OSError,KeyError,StopIteration,subprocess.SubprocessError) as error:
        print('FAIL_OPENSSL_MANAGED_ABI: '+str(error),file=sys.stderr);raise SystemExit(1)
