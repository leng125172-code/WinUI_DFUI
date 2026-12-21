# ============================================================================
# 文件名称 / File Name   : test_communication_sdk_smoke.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 用合成报告检查字段约束，不实例化 SDK 对象。
#                          Original synthetic report fixtures; these tests never instantiate SDK objects.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-08
# 核心职责 / Core Duty   : 用独立用例检查期望结果和失败路径。
#                          Check expected results and failure paths in isolated cases.
# 关键约束 / Constraints : 失败样本必须触发对应拒绝条件，不能通过跳过断言获得成功。
#                          Negative cases must reach the intended rejection without skipping assertions.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""用合成报告检查字段约束，不实例化 SDK 对象。 / Original synthetic report fixtures; these tests never instantiate SDK objects.
"""
import copy
import base64
import hashlib
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
import zipfile

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('sdk_smoke',ROOT/'tools/Verify-CommunicationSdkSmoke.py')
smoke=importlib.util.module_from_spec(spec);spec.loader.exec_module(smoke)


class SdkSmokeReportTests(unittest.TestCase):
    """汇集 communication sdk smoke.py 的成功条件和回归用例。 / Groups regression cases for communication sdk smoke.py."""
    def setUp(self):
        """在执行断言前准备测试上下文，避免沿用上一个场景的结果。 / Prepare the test context before evaluating assertions against the fixture."""
        self.hashes={name:str(i)*64 for i,name in enumerate(smoke.DIRECT,1)}
        self.result={
            'Status':'PASS_WINDOWS_SDK_UNOPENED_SMOKE_NOT_SERIAL_IO_OR_DRIVER_ACCEPTANCE',
            'SourceFingerprint':'a'*64,'OSArchitecture':'Arm64','ProcessArchitecture':'Arm64',
            'Iterations':32,'Created':32,'DisposedEvents':32,'UnopenedChecks':96,'UnexpectedEvents':0,
            'RegistrationAndStartConstructedPorts':0,'JsonChecks':4,'DevicePortsOpened':False,
            'PortIoPerformed':False,'SerialCloseWakeupOrDrainAccepted':False,'ResolvedExportsInvoked':False,
            'VendorCodeReferencedOrExecuted':False,'CompleteProtocolOrNativeAbiAccepted':False,
            'MalformedJsonRejected':True,'Kernel32ExportsResolved':sorted(smoke.EXPORTS),
            'Assemblies':[{'Name':name,'File':name+'.dll','Sha256':value} for name,value in self.hashes.items()]}

    def verify(self):
        """核对 test communication sdk smoke.py 的输入约束，检查范围包括 verify。 / Check test communication sdk smoke.py invariants including verify."""
        smoke.verify_runtime(self.result,'arm64','a'*64,self.hashes)

    def test_matching_original_fixture_passes_without_changing_its_scope(self):
        """验证 communication sdk smoke.py 场景下的 matching original fixture passes without changing its scope，以实际断言为判据。 / Check the observable outcome for “matching original fixture passes without changing its scope” in communication sdk smoke.py."""
        original=copy.deepcopy(self.result);self.verify();self.assertEqual(original,self.result)

    def test_stale_source_or_emulated_architecture_is_rejected(self):
        """核对拒绝条件（stale source or emulated architecture is rejected），避免无效输入被计为成功。 / Exercise the negative case “stale source or emulated architecture is rejected” and check rejection."""
        for key,value in [('SourceFingerprint','b'*64),('ProcessArchitecture','X64'),('OSArchitecture','X64')]:
            with self.subTest(key=key):
                original=self.result[key];self.result[key]=value
                with self.assertRaises(ValueError):self.verify()
                self.result[key]=original

    def test_port_activity_or_expanded_acceptance_cannot_receive_a_pass(self):
        """核对拒绝条件（port activity or expanded acceptance cannot receive a pass），避免无效输入被计为成功。 / Exercise the negative case “port activity or expanded acceptance cannot receive a pass” and check rejection."""
        for key in ['DevicePortsOpened','PortIoPerformed','SerialCloseWakeupOrDrainAccepted',
                    'ResolvedExportsInvoked','VendorCodeReferencedOrExecuted','CompleteProtocolOrNativeAbiAccepted']:
            self.result[key]=True
            with self.assertRaises(ValueError):self.verify()
            self.result[key]=False

    def test_leaked_objects_events_and_noninteger_counters_are_rejected(self):
        """核对拒绝条件（leaked objects events and noninteger counters are rejected），避免无效输入被计为成功。 / Exercise the negative case “leaked objects events and noninteger counters are rejected” and check rejection."""
        for key,value in [('DisposedEvents',31),('UnexpectedEvents',1),('RegistrationAndStartConstructedPorts',1),
                          ('RegistrationAndStartConstructedPorts',False),('UnopenedChecks',95),('JsonChecks',3)]:
            original=self.result[key];self.result[key]=value
            with self.assertRaises(ValueError):self.verify()
            self.result[key]=original

    def test_loaded_assembly_hash_missing_assembly_and_duplicate_exports_are_rejected(self):
        """核对拒绝条件（loaded assembly hash missing assembly and duplicate exports are rejected），避免无效输入被计为成功。 / Exercise the negative case “loaded assembly hash missing assembly and duplicate exports are rejected” and check rejection."""
        original=copy.deepcopy(self.result)
        self.result['Assemblies'][0]['Sha256']='f'*64
        with self.assertRaises(ValueError):self.verify()
        self.result=copy.deepcopy(original);self.result['Assemblies'].pop()
        with self.assertRaises(ValueError):self.verify()
        self.result=copy.deepcopy(original);self.result['Kernel32ExportsResolved'].append(self.result['Kernel32ExportsResolved'][0])
        with self.assertRaises(ValueError):self.verify()


class PackageEvidenceTests(unittest.TestCase):
    """汇集 communication sdk smoke.py 的成功条件和回归用例。 / Groups regression cases for communication sdk smoke.py."""
    def setUp(self):
        """在执行断言前准备测试上下文，避免沿用上一个场景的结果。 / Prepare the test context before evaluating assertions against the fixture.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup)
        self.cache=Path(self.temp.name)
        self.assets={'targets':{'net10.0':{}},'libraries':{},'packageFolders':{str(self.cache):{}},
                     'project':{'restore':{'sources':{smoke.NUGET:{}}},'frameworks':{'net10.0':{
                         'frameworkReferences':{'Microsoft.NETCore.App':{}},'dependencies':{}}}}}
        self.lock={'dependencies':{'net10.0':{}}};self.approved={}
        for name,version in smoke.DIRECT.items():
            key=name+'/'+version;relative=name.lower()+'/'+version;directory=self.cache/relative
            directory.mkdir(parents=True);payload='lib/net10.0/'+name+'.dll'
            archive=directory/(name.lower()+'.'+version+'.nupkg')
            with zipfile.ZipFile(archive,'w') as zipped:
                zipped.writestr(payload,b'original synthetic SDK payload')
                zipped.writestr(name+'.nuspec','<package><metadata><id>'+name+'</id><version>'+version+
                                '</version><license type="expression">MIT</license></metadata></package>')
            (directory/payload).parent.mkdir(parents=True)
            (directory/payload).write_bytes(b'original synthetic SDK payload')
            self.refresh_sidecar(archive)
            self.approved[key]=smoke.sha(archive.read_bytes())
            (directory/'.nupkg.metadata').write_text(json.dumps({'source':smoke.NUGET,'contentHash':'synthetic-lock'}),encoding='utf-8')
            self.assets['libraries'][key]={'type':'package','path':relative}
            self.assets['targets']['net10.0'][key]={'runtime':{payload:{}}}
            self.assets['project']['frameworks']['net10.0']['dependencies'][name]={'version':'['+version+', '+version+']'}
            self.lock['dependencies']['net10.0'][name]={'resolved':version,'contentHash':'synthetic-lock'}

    @staticmethod
    def refresh_sidecar(archive):
        """为 test communication sdk smoke.py 处理 refresh sidecar，结果仅对应当前输入。 / Handle refresh sidecar for the current test communication sdk smoke.py inputs.

        Args:
            archive: refresh_sidecar 调用所用的 archive。 / Archive supplied by the caller.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        archive.with_name(archive.name+'.sha512').write_text(
            base64.b64encode(hashlib.sha512(archive.read_bytes()).digest()).decode(),encoding='utf-8')

    def verify(self):
        # Only the original synthetic archives are approved for these fixtures.
        """核对 test communication sdk smoke.py 的输入约束，检查范围包括 verify。 / Check test communication sdk smoke.py invariants including verify.

        Returns:
            verify 针对本次输入的结果。 / Result of verify for this input.
        """
        with patch.object(smoke,'ARCHIVES',self.approved):
            return smoke.loaded_package_hashes(self.assets,self.lock,self.cache)

    def test_reviewed_archive_payload_and_source_are_checked(self):
        """验证 communication sdk smoke.py 场景下的 reviewed archive payload and source are checked，以实际断言为判据。 / Check the observable outcome for “reviewed archive payload and source are checked” in communication sdk smoke.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        hashes,proof=self.verify();self.assertEqual(set(hashes),set(smoke.DIRECT));self.assertEqual(len(proof),3)
        first=next(iter(smoke.DIRECT));version=smoke.DIRECT[first]
        metadata=self.cache/first.lower()/version/'.nupkg.metadata'
        metadata.write_text(json.dumps({'source':'https://invalid.example','contentHash':'synthetic-lock'}),encoding='utf-8')
        with self.assertRaisesRegex(ValueError,'Source/content lock mismatch'):self.verify()

    def test_coordinated_zip_cache_and_sidecar_replacement_is_rejected(self):
        """核对拒绝条件（coordinated zip cache and sidecar replacement is rejected），避免无效输入被计为成功。 / Exercise the negative case “coordinated zip cache and sidecar replacement is rejected” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        self.verify()
        name=next(iter(smoke.DIRECT));version=smoke.DIRECT[name]
        directory=self.cache/name.lower()/version;archive=directory/(name.lower()+'.'+version+'.nupkg')
        with zipfile.ZipFile(archive) as zipped:
            entries={n:zipped.read(n) for n in zipped.namelist()}
        payload='lib/net10.0/'+name+'.dll';entries[payload]=b'replaced synthetic payload'
        with zipfile.ZipFile(archive,'w') as zipped:
            for key,value in entries.items():zipped.writestr(key,value)
        (directory/payload).write_bytes(entries[payload]);self.refresh_sidecar(archive)
        with self.assertRaisesRegex(ValueError,'reviewed NuGet.org bytes'):self.verify()


if __name__=='__main__':unittest.main()
