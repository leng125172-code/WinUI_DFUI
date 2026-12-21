# ============================================================================
# 文件名称 / File Name   : test_communication_boundary.py
# 项目/模块 / Module      : tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 用独立样例检查公开仓库边界，全程不加载商业实现。
#                          Exercise the public source gate without loading any licensed implementation.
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
"""用独立样例检查公开仓库边界，全程不加载商业实现。 / Exercise the public source gate without loading any licensed implementation.
"""
import importlib.util
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


spec = importlib.util.spec_from_file_location(
    'boundary', Path(__file__).resolve().parents[1]/'Verify-CommunicationBoundary.py')
boundary = importlib.util.module_from_spec(spec)
spec.loader.exec_module(boundary)


class BoundaryTests(unittest.TestCase):
    """汇集 communication boundary.py 的成功条件和回归用例。 / Groups regression cases for communication boundary.py."""
    def setUp(self):
        """在执行断言前准备测试上下文，避免沿用上一个场景的结果。 / Prepare the test context before evaluating assertions against the fixture.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
            运行外部进程。 / Starts an external process.
        """
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.root = Path(self.directory.name)
        subprocess.run(['git', 'init', '--quiet', str(self.root)], check=True)
        self.inventory = self.root/'inventory.json'
        self.inventory.write_text(json.dumps({
            'description': '协议清单', 'netstandardCompileInputs': [],
            'net45CompileInputs': []}, ensure_ascii=False), encoding='utf-8-sig')
        self.inventory.with_name('HSL_13_0_4_SOURCE_DISPOSITION.csv').write_text(
            'SHA256,说明\n'+'0'*64+',协议保全\n', encoding='utf-8-sig')

    def stage(self, name, content):
        """为 test communication boundary.py 处理 stage，结果仅对应当前输入。 / Handle stage for the current test communication boundary.py inputs.

        Args:
            name: stage 调用所用的 name。 / Name supplied by the caller.
            content: stage 调用所用的 content。 / Content supplied by the caller.

        Returns:
            stage 针对本次输入的结果。 / Result of stage for this input.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
            运行外部进程。 / Starts an external process.
        """
        path = self.root/name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)
        subprocess.run(['git', 'add', '--', name], cwd=self.root, check=True)
        return path

    def test_utf8_bom_inventory_and_non_ascii_paths(self):
        """验证 communication boundary.py 场景下的 utf8 bom inventory and non ascii paths，以实际断言为判据。 / Check the observable outcome for “utf8 bom inventory and non ascii paths” in communication boundary.py."""
        self.stage('说明/设计.md', '独立合同'.encode('utf-8'))
        result = boundary.verify(self.root, self.inventory)
        self.assertEqual('PASS_PUBLIC_COMMUNICATION_BOUNDARY', result['Status'])
        self.assertEqual(1, result['IndexedFiles'])

    def test_staged_vendor_namespace_cannot_hide_in_clean_worktree(self):
        """核对拒绝条件（staged vendor namespace cannot hide in clean worktree），避免无效输入被计为成功。 / Exercise the negative case “staged vendor namespace cannot hide in clean worktree” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        path = self.stage('Example.cs', b'namespace HslCommunication.Example;')
        path.write_bytes(b'namespace Independent;')
        with self.assertRaisesRegex(ValueError, 'HSL namespace/reference'):
            boundary.verify(self.root, self.inventory)

    def test_index_only_nested_private_path_is_rejected_case_insensitively(self):
        """核对拒绝条件（index only nested private path is rejected case insensitively），避免无效输入被计为成功。 / Exercise the negative case “index only nested private path is rejected case insensitively” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
            运行外部进程。 / Starts an external process.
        """
        for relative in ('foo/Vendor/placeholder.txt', 'foo/.PRIVATE/placeholder.txt'):
            with self.subTest(relative=relative):
                path = self.stage(relative, b'')
                path.unlink()
                with self.assertRaisesRegex(ValueError, 'Private source path'):
                    boundary.verify(self.root, self.inventory)
                subprocess.run(['git', 'reset', '--quiet', '--', relative], cwd=self.root, check=True)

    def test_known_vendor_bytes_rejected_after_rename(self):
        """核对拒绝条件（known vendor bytes rejected after rename），避免无效输入被计为成功。 / Exercise the negative case “known vendor bytes rejected after rename” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        import hashlib
        content = b'fixture source, not vendor code'
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        data['netstandardCompileInputs'] = [{'sha256': hashlib.sha256(content).hexdigest()}]
        self.inventory.write_text(json.dumps(data), encoding='utf-8')
        self.stage('renamed.txt', content)
        with self.assertRaisesRegex(ValueError, 'Licensed upstream source bytes'):
            boundary.verify(self.root, self.inventory)

    def test_known_vendor_bytes_cannot_hide_renamed_in_generated_artifacts(self):
        """核对拒绝条件（known vendor bytes cannot hide renamed in generated artifacts），避免无效输入被计为成功。 / Exercise the negative case “known vendor bytes cannot hide renamed in generated artifacts” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        import hashlib
        content = b'fixture source hidden under ignored artifacts'
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        data['netstandardCompileInputs'] = [{'sha256': hashlib.sha256(content).hexdigest()}]
        self.inventory.write_text(json.dumps(data), encoding='utf-8')
        path = self.root/'artifacts/renamed.txt'; path.parent.mkdir(); path.write_bytes(content)
        with self.assertRaisesRegex(ValueError, 'Licensed upstream source bytes'):
            boundary.verify(self.root, self.inventory)

    def test_private_path_rejected_even_with_empty_content(self):
        """核对拒绝条件（private path rejected even with empty content），避免无效输入被计为成功。 / Exercise the negative case “private path rejected even with empty content” and check rejection."""
        self.stage('vendor/placeholder.txt', b'')
        with self.assertRaisesRegex(ValueError, 'Private source path'):
            boundary.verify(self.root, self.inventory)

    def test_ignored_private_roots_and_global_excludes_cannot_hide_source(self):
        """核对拒绝条件（ignored private roots and global excludes cannot hide source），避免无效输入被计为成功。 / Exercise the negative case “ignored private roots and global excludes cannot hide source” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        ignored = self.root/'src/WinUI.DFUI.Communication.HslKernel'
        ignored.mkdir(parents=True)
        with self.assertRaisesRegex(ValueError, 'Private source path'):
            boundary.verify(self.root, self.inventory)
        ignored.rmdir()
        hidden = self.root/'hidden/HslLeak.cs'; hidden.parent.mkdir(); hidden.write_bytes(b'namespace HslCommunication.Hidden;')
        (self.root/'.git/info/exclude').write_text('hidden/\n', encoding='utf-8')
        with self.assertRaisesRegex(ValueError, 'HSL namespace/reference'):
            boundary.verify(self.root, self.inventory)

    def test_generated_and_nested_private_directories_cannot_hide_ignored_source(self):
        """核对拒绝条件（generated and nested private directories cannot hide ignored source），避免无效输入被计为成功。 / Exercise the negative case “generated and nested private directories cannot hide ignored source” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        for relative in ('artifacts/HslLeak.cs', 'bin/HslLeak.cs', 'obj/HslLeak.cs', 'foo/.private/HslLeak.cs',
                         'foo/.PRIVATE/empty.txt', 'foo/Vendor/empty.txt'):
            with self.subTest(relative=relative):
                path = self.root/relative; path.parent.mkdir(parents=True, exist_ok=True)
                path.write_bytes(b'namespace HslCommunication.Hidden;')
                with self.assertRaisesRegex(ValueError, 'HSL namespace/reference|Private source path'):
                    boundary.verify(self.root, self.inventory)
                top = self.root/relative.split('/')[0]
                if top.exists(): shutil.rmtree(top)

    def test_fully_qualified_vendor_reference_is_rejected_without_matching_source_hash(self):
        """核对拒绝条件（fully qualified vendor reference is rejected without matching source hash），避免无效输入被计为成功。 / Exercise the negative case “fully qualified vendor reference is rejected without matching source hash” and check rejection."""
        self.stage('Qualified.cs', b'public sealed class Qualified { global::HslCommunication.SomeType? Value; }')
        with self.assertRaisesRegex(ValueError, 'HSL namespace/reference'):
            boundary.verify(self.root, self.inventory)

    def test_only_workspace_association_is_allowed_under_private_directory(self):
        """验证 communication boundary.py 场景下的 only workspace association is allowed under private directory，以实际断言为判据。 / Check the observable outcome for “only workspace association is allowed under private directory” in communication boundary.py.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        private = self.root/'.private'; private.mkdir()
        (private/'workspace.json').write_text('{}\n', encoding='utf-8')
        boundary.verify(self.root, self.inventory)
        (private/'hidden.cs').write_text('namespace Independent;\n', encoding='utf-8')
        with self.assertRaisesRegex(ValueError, 'Private source path'):
            boundary.verify(self.root, self.inventory)

    def test_additional_metadata_bytes_are_rejected_after_rename(self):
        """核对拒绝条件（additional metadata bytes are rejected after rename），避免无效输入被计为成功。 / Exercise the negative case “additional metadata bytes are rejected after rename” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        import hashlib
        content = b'original fixture metadata, not licensed code'
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        data['additionalSourceDigests'] = [hashlib.sha256(content).hexdigest()]
        self.inventory.write_text(json.dumps(data), encoding='utf-8')
        self.stage('renamed-metadata.txt', content)
        with self.assertRaisesRegex(ValueError, 'Licensed upstream source bytes'):
            boundary.verify(self.root, self.inventory)

    def test_malformed_additional_digest_list_is_rejected(self):
        """核对拒绝条件（malformed additional digest list is rejected），避免无效输入被计为成功。 / Exercise the negative case “malformed additional digest list is rejected” and check rejection.

        Side effects:
            修改本次处理涉及的文件或目录。 / Changes files or directories for this operation.
        """
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        for digests in [None, 3, [True], ['z'*64], ['a'*64, 'a'*64]]:
            data['additionalSourceDigests'] = digests
            self.inventory.write_text(json.dumps(data), encoding='utf-8')
            with self.assertRaisesRegex(ValueError, 'Malformed additional'):
                boundary.verify(self.root, self.inventory)


if __name__ == '__main__':
    unittest.main()
