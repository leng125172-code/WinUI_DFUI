# ============================================================================
# 文件名称 / File Name   : test_openssl_native.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-09
# 修改记录 / History     : 2026-12-09 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 用合成归档和元数据复现错误输入，不加载 SDK。
#                          Original synthetic metadata/archive fixtures, never SDK or vendor execution.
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
"""用合成归档和元数据复现错误输入，不加载 SDK。 / Original synthetic metadata/archive fixtures, never SDK or vendor execution.
"""
import copy
import hashlib
import importlib.util
import io
import json
from pathlib import Path
import struct
import tarfile
import tempfile
import unittest
from unittest.mock import patch

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('native_sdk',ROOT/'tools/Verify-OpenSslNative.py')
sdk=importlib.util.module_from_spec(spec);spec.loader.exec_module(sdk)


class NativeEvidenceTests(unittest.TestCase):
    """汇集 openssl native.py 的成功条件和回归用例。 / Groups regression cases for openssl native.py."""
    def setUp(self):
        """在执行断言前准备测试上下文，避免沿用上一个场景的结果。 / Prepare the test context before evaluating assertions against the fixture."""
        self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup);self.root=Path(self.temp.name)
        self.result={'Status':'PASS_OPENSSL_NATIVE_LOCAL_NOT_VENDOR_ABI_OR_TLS_ACCEPTANCE',
            'SourceFingerprint':'a'*64,'Architecture':'arm64','Version':'3.5.10',
            'NativeOsAndProcessMatched':True,'PointerBytes':8,'SizeTBytes':8,'CLongBytes':4,
            'Iterations':32,'SSLFreeCalls':32,'ExplicitBIOFreeCalls':32,'BIOsTransferredToSSL':64,
            'CryptoFreeCalls':32,'NetworkOrDeviceIo':False,'VendorCodeExecuted':False,
            'ManagedBindingAbiAccepted':False,'TlsHandshakeOrCertificateValidationAccepted':False,
            'AllocatorLeakCheckAccepted':False}

    def test_matching_limited_runtime_fixture_is_not_mutated(self):
        """核对拒绝条件（matching limited runtime fixture is not mutated），避免无效输入被计为成功。 / Exercise the negative case “matching limited runtime fixture is not mutated” and check rejection."""
        original=copy.deepcopy(self.result);sdk.verify_runtime(self.result,'arm64','a'*64)
        self.assertEqual(self.result,original)

    def test_stale_source_emulation_wrong_width_and_missing_free_calls_are_rejected(self):
        """核对拒绝条件（stale source emulation wrong width and missing free calls are rejected），避免无效输入被计为成功。 / Exercise the negative case “stale source emulation wrong width and missing free calls are rejected” and check rejection."""
        for key,value in [('SourceFingerprint','b'*64),('Architecture','x64'),('NativeOsAndProcessMatched',False),
                          ('CLongBytes',8),('PointerBytes',4),('SSLFreeCalls',31),('Iterations',True)]:
            with self.subTest(key=key):
                data=copy.deepcopy(self.result);data[key]=value
                with self.assertRaises(ValueError):sdk.verify_runtime(data,'arm64','a'*64)

    def test_scope_cannot_be_promoted_to_tls_vendor_or_leak_acceptance(self):
        """核对拒绝条件（scope cannot be promoted to tls vendor or leak acceptance），避免无效输入被计为成功。 / Exercise the negative case “scope cannot be promoted to tls vendor or leak acceptance” and check rejection."""
        for key in ('NetworkOrDeviceIo','VendorCodeExecuted','ManagedBindingAbiAccepted',
                    'TlsHandshakeOrCertificateValidationAccepted','AllocatorLeakCheckAccepted'):
            data=copy.deepcopy(self.result);data[key]=True
            with self.assertRaises(ValueError):sdk.verify_runtime(data,'arm64','a'*64)

    def archive(self,extras=()):
        """为 test openssl native.py 处理 archive，结果仅对应当前输入。 / Handle archive for the current test openssl native.py inputs.

        Args:
            extras: archive 调用所用的 extras。 / Extras supplied by the caller.

        Returns:
            archive 针对本次输入的结果。 / Result of archive for this input.
        """
        p=self.root/'source.tar.gz';license_bytes=b'original synthetic license fixture'
        with tarfile.open(p,'w:gz') as tar:
            for name,raw in [('openssl-3.5.10/LICENSE.txt',license_bytes),('openssl-3.5.10/example.txt',b'fixture')]:
                member=tarfile.TarInfo(name);member.size=len(raw);tar.addfile(member,io.BytesIO(raw))
            for item in extras:tar.addfile(item,io.BytesIO(b'x') if item.isfile() else None)
        return p,{'version':'3.5.10','bytes':p.stat().st_size,'sha256':sdk.sha(p.read_bytes()),
                  'licenseSha256':sdk.sha(license_bytes)}

    def test_fixed_archive_identity_and_license_are_required_before_extraction(self):
        """验证 openssl native.py 场景下的 fixed archive identity and license are required before extraction，以实际断言为判据。 / Check the observable outcome for “fixed archive identity and license are required before extraction” in openssl native.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        p,lock=self.archive();out=self.root/'accepted'
        source,report=sdk.unpack(p,out,lock)
        self.assertEqual((source/'example.txt').read_bytes(),b'fixture');self.assertEqual(report['Members'],2)
        raw=p.read_bytes();p.write_bytes(raw[:-1]+bytes([raw[-1]^1]))
        rejected=self.root/'rejected'
        with self.assertRaisesRegex(ValueError,'SHA256'):sdk.unpack(p,rejected,lock)
        self.assertFalse(rejected.exists())
        p.write_bytes(raw);lock['licenseSha256']='b'*64
        with self.assertRaisesRegex(ValueError,'License'):sdk.unpack(p,rejected,lock)
        self.assertFalse(rejected.exists())

    def test_paths_links_and_case_collisions_are_rejected_before_any_file_write(self):
        """核对拒绝条件（paths links and case collisions are rejected before any file write），避免无效输入被计为成功。 / Exercise the negative case “paths links and case collisions are rejected before any file write” and check rejection."""
        escape=tarfile.TarInfo('openssl-3.5.10/../escape');escape.size=1
        link=tarfile.TarInfo('openssl-3.5.10/link');link.type=tarfile.SYMTYPE;link.linkname='../outside'
        collision=tarfile.TarInfo('openssl-3.5.10/EXAMPLE.TXT');collision.size=1
        for item in (escape,link,collision):
            with self.subTest(name=item.name):
                p,lock=self.archive([item]);out=self.root/'unwritten'
                with self.assertRaises(ValueError):sdk.unpack(p,out,lock)
                self.assertFalse(out.exists())

    def test_pe_machine_reading_rejects_non_pe_and_out_of_range_headers(self):
        """核对拒绝条件（pe machine reading rejects non pe and out of range headers），避免无效输入被计为成功。 / Exercise the negative case “pe machine reading rejects non pe and out of range headers” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        p=self.root/'synthetic-not-executed.dll';raw=bytearray(128)
        raw[:2]=b'MZ';struct.pack_into('<I',raw,0x3c,64);raw[64:68]=b'PE\0\0'
        for expected in (0x8664,0xaa64,0x14c):
            struct.pack_into('<H',raw,68,expected);p.write_bytes(raw);self.assertEqual(sdk.machine(p),expected)
        struct.pack_into('<I',raw,0x3c,99999);p.write_bytes(raw)
        with self.assertRaises(ValueError):sdk.machine(p)
        p.write_bytes(b'not a PE')
        with self.assertRaises(ValueError):sdk.machine(p)

    def test_native_tool_resolution_uses_child_path_and_records_failure(self):
        """核对拒绝条件（native tool resolution uses child path and records failure），避免无效输入被计为成功。 / Exercise the negative case “native tool resolution uses child path and records failure” and check rejection."""
        executable=str(self.root/'reviewed-tool.exe');env={'PATH':'reviewed-child-path'}
        with patch.object(sdk.shutil,'which',return_value=executable) as lookup:
            with patch.object(sdk.subprocess,'run',return_value=type('Result',(),{'returncode':0})()) as invoke:
                sdk.run(['nmake.exe','/nologo','build_sw'],self.root/'run.log',self.root,env)
                lookup.assert_called_once_with('nmake.exe',path='reviewed-child-path')
                self.assertEqual(invoke.call_args.args[0],[executable,'/nologo','build_sw'])
        with patch.object(sdk.shutil,'which',return_value=None):
            with patch.object(sdk.subprocess,'run') as invoke:
                with self.assertRaisesRegex(ValueError,'Missing child-environment tool'):
                    sdk.run(['nmake.exe'],self.root/'missing.log',self.root,env)
                invoke.assert_not_called()


if __name__=='__main__':unittest.main()
