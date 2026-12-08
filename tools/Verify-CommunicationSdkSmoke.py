"""Run an original Windows-only unopened SDK smoke; no vendor implementation or port I/O."""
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
    if not ok:raise ValueError(message)


def sha(data):return hashlib.sha256(data).hexdigest()
def read(path):return json.loads(Path(path).read_text(encoding='utf-8-sig'))


def source_inputs(source=SOURCE,script=Path(__file__)):
    rows=[{'file':name,'sha256':sha((source/name).read_bytes())} for name in FILES]
    rows.append({'file':'Verify-CommunicationSdkSmoke.py','sha256':sha(script.read_bytes())})
    fingerprint=sha(json.dumps(rows,sort_keys=True,separators=(',',':')).encode('utf-8'))
    return rows,fingerprint


def verify_runtime(result,expected,fingerprint,hashes):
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
    with log.open('w',encoding='utf-8') as output:
        result=subprocess.run(command,stdout=output,stderr=subprocess.STDOUT,text=True,encoding='utf-8',timeout=timeout)
    require(result.returncode==0,'Command failed; see '+log.name)


def main():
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
