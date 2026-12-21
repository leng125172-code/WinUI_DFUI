# ============================================================================
# 文件名称 / File Name   : test_openssl_managed_abi.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-09
# 修改记录 / History     : 2026-12-09 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 用构造的报告检查 ABI 证据格式，实际运行结果需另行采集。
#                          Original ABI evidence fixtures, not replacement SDK/native runtime evidence.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-09
# 核心职责 / Core Duty   : 用独立用例检查期望结果和失败路径。
#                          Check expected results and failure paths in isolated cases.
# 关键约束 / Constraints : 失败样本必须触发对应拒绝条件，不能通过跳过断言获得成功。
#                          Negative cases must reach the intended rejection without skipping assertions.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""用构造的报告检查 ABI 证据格式，实际运行结果需另行采集。 / Original ABI evidence fixtures, not replacement SDK/native runtime evidence.
"""
import copy
import importlib.util
import json
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest import mock

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('managed_abi',ROOT/'tools/Verify-OpenSslManagedAbi.py')
abi=importlib.util.module_from_spec(spec);spec.loader.exec_module(abi)


class ManagedAbiEvidenceTests(unittest.TestCase):
    """汇集 openssl managed abi.py 的成功条件和回归用例。 / Groups regression cases for openssl managed abi.py."""
    def fixture(self):
        """为 test openssl managed abi.py 处理 fixture，结果仅对应当前输入。 / Handle fixture for the current test openssl managed abi.py inputs.

        Returns:
            fixture 针对本次输入的结果。 / Result of fixture for this input.
        """
        fp='a'*64
        manifest={kind:{'Path':str(ROOT/(kind+'.dll')),'Sha256':str(n)*64} for n,kind in enumerate(['Crypto','Ssl','Shim'],1)}
        report=dict(Status='PASS_OPENSSL_MANAGED_ABI_LOCAL_LIMITED',SourceFingerprint=fp,Architecture='x64',Version='3.5.10',
            NativeOsAndProcessMatched=True,CLongBytes=4,SizeTBytes=8,PointerBytes=8,SignedBoundaryCases=5,UnsignedBoundaryCases=5,
            WantPredicateCases=9,LiveWantFalseChecks=32,BioRetryChecks=96,ContextCtrlChecks=32,BioCtrlChecks=32,ErrorHighBitChecks=32,
            ManagedCryptoFreeCalls=64,NativeMacroFreeCalls=32,SSLFreeCalls=32,BIOFreeCalls=32,OwnedModuleHandlesFreed=3,
            LoadedModules=[{'Kind':k,**v} for k,v in manifest.items()],VendorCodeExecuted=False,OriginalBindingsPatched=False,
            AllVendorAbiAccepted=False,NetworkOrDeviceIo=False,TlsHandshakeExecuted=False,LeakAuditAccepted=False,ProductionSelectionAccepted=False)
        return report,manifest,fp

    def test_complete_evidence_is_checked_without_scope_expansion(self):
        """验证 openssl managed abi.py 场景下的 complete evidence is checked without scope expansion，以实际断言为判据。 / Check the observable outcome for “complete evidence is checked without scope expansion” in openssl managed abi.py."""
        r,m,fp=self.fixture();before=copy.deepcopy(r);abi.verify_runtime(r,'x64',fp,m);self.assertEqual(before,r)

    def test_wrong_native_architecture_source_or_sdk_is_rejected(self):
        """核对拒绝条件（wrong native architecture source or sdk is rejected），避免无效输入被计为成功。 / Exercise the negative case “wrong native architecture source or sdk is rejected” and check rejection."""
        r,m,fp=self.fixture()
        for changes in [{'Architecture':'arm64'},{'SourceFingerprint':'b'*64},{'NativeOsAndProcessMatched':False},{'Version':'3.0.0'}]:
            with self.assertRaises(ValueError):abi.verify_runtime(dict(r,**changes),'x64',fp,m)

    def test_width_boundary_macro_or_release_counter_drift_is_rejected(self):
        """核对拒绝条件（width boundary macro or release counter drift is rejected），避免无效输入被计为成功。 / Exercise the negative case “width boundary macro or release counter drift is rejected” and check rejection."""
        r,m,fp=self.fixture()
        for key,value in [('CLongBytes',8),('SizeTBytes',4),('SignedBoundaryCases',4),('UnsignedBoundaryCases',True),
                          ('BioRetryChecks',32),('WantPredicateCases',0),('ErrorHighBitChecks',0),('ManagedCryptoFreeCalls',63),
                          ('NativeMacroFreeCalls',0),('OwnedModuleHandlesFreed',2)]:
            with self.assertRaises(ValueError):abi.verify_runtime(dict(r,**{key:value}),'x64',fp,m)

    def test_vendor_tls_network_leak_or_production_claim_cannot_pass(self):
        """核对拒绝条件（vendor tls network leak or production claim cannot pass），避免无效输入被计为成功。 / Exercise the negative case “vendor tls network leak or production claim cannot pass” and check rejection."""
        r,m,fp=self.fixture()
        for key in ['VendorCodeExecuted','OriginalBindingsPatched','AllVendorAbiAccepted','NetworkOrDeviceIo',
                    'TlsHandshakeExecuted','LeakAuditAccepted','ProductionSelectionAccepted']:
            with self.assertRaises(ValueError):abi.verify_runtime(dict(r,**{key:True}),'x64',fp,m)

    def test_loaded_paths_hashes_and_complete_module_set_are_required(self):
        """验证 openssl managed abi.py 场景下的 loaded paths hashes and complete module set are required，以实际断言为判据。 / Check the observable outcome for “loaded paths hashes and complete module set are required” in openssl managed abi.py."""
        original,m,fp=self.fixture()
        for kind in ['path','hash','missing','duplicate']:
            r=copy.deepcopy(original)
            if kind=='path':r['LoadedModules'][0]['Path']=str(ROOT/'outside.dll')
            if kind=='hash':r['LoadedModules'][0]['Sha256']='0'*64
            if kind=='missing':r['LoadedModules'].pop()
            if kind=='duplicate':r['LoadedModules'][1]=r['LoadedModules'][0]
            with self.assertRaises(ValueError):abi.verify_runtime(r,'x64',fp,m)

    def test_actual_module_bytes_and_pe_machine_are_not_trusted_from_json(self):
        """核对拒绝条件（actual module bytes and pe machine are not trusted from json），避免无效输入被计为成功。 / Exercise the negative case “actual module bytes and pe machine are not trusted from json” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        with tempfile.TemporaryDirectory() as directory:
            path=Path(directory)/'fixture.dll';path.write_bytes(b'own fixture, not PE/SDK')
            m={'Crypto':{'Path':str(path),'Sha256':abi.sha(path.read_bytes())}}
            r={'LoadedModules':[{'Kind':'Crypto','Path':str(path),'Sha256':m['Crypto']['Sha256']}]}
            with self.assertRaises(ValueError):abi.verify_module_files(r,m,'x64')
            with mock.patch.object(abi.native,'machine',return_value=0xaa64):
                with self.assertRaises(ValueError):abi.verify_module_files(r,m,'x64')

    def test_fingerprint_includes_native_and_managed_exact_inputs(self):
        """验证 openssl managed abi.py 场景下的 fingerprint includes native and managed exact inputs，以实际断言为判据。 / Check the observable outcome for “fingerprint includes native and managed exact inputs” in openssl managed abi.py."""
        rows,fp=abi.inputs();self.assertEqual(8,len(rows));self.assertEqual(64,len(fp))
        self.assertTrue(any(r['file'].endswith('/shim.c') for r in rows))
        self.assertTrue(any(r['file'].endswith('/Program.cs') for r in rows))
        altered=copy.deepcopy(rows);altered[0]['sha256']='0'*64
        self.assertNotEqual(fp,abi.sha(json.dumps(altered,sort_keys=True,separators=(',',':')).encode('utf-8')))

    def test_actual_managed_entry_rejects_unsupported_architecture_before_loading_sdk(self):
        """核对拒绝条件（actual managed entry rejects unsupported architecture before loading sdk），避免无效输入被计为成功。 / Exercise the negative case “actual managed entry rejects unsupported architecture before loading sdk” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
            运行外部进程。 / Starts an external process.
        """
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);build=root/'build';manifest=root/'manifest.json';report=root/'report.json'
            manifest.write_text(json.dumps({'ExpectedArchitecture':'unsupported','SourceFingerprint':'a'*64}),encoding='utf-8')
            run=subprocess.run(['dotnet','build',str(ROOT/'tools/openssl-managed-abi/OpenSslManagedAbi.csproj'),'-c','Release',
                '--artifacts-path',str(build),'-p:DfuiOpenSslAbiFingerprint='+'a'*64,'-warnaserror'],capture_output=True,text=True,encoding='utf-8',timeout=180)
            self.assertEqual(0,run.returncode,run.stdout+run.stderr)
            entry=build/'bin/OpenSslManagedAbi/release/OpenSslManagedAbi.dll'
            run=subprocess.run(['dotnet',str(entry),str(manifest),str(report)],capture_output=True,text=True,encoding='utf-8',timeout=30)
            self.assertEqual(1,run.returncode);self.assertIn('Native Windows OS/process architecture required',run.stderr);self.assertFalse(report.exists())


if __name__=='__main__':unittest.main()
