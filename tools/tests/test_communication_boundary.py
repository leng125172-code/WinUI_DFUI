"""Exercise the public source gate without loading any licensed implementation."""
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
    def setUp(self):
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
        path = self.root/name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)
        subprocess.run(['git', 'add', '--', name], cwd=self.root, check=True)
        return path

    def test_utf8_bom_inventory_and_non_ascii_paths(self):
        self.stage('说明/设计.md', '独立合同'.encode('utf-8'))
        result = boundary.verify(self.root, self.inventory)
        self.assertEqual('PASS_PUBLIC_COMMUNICATION_BOUNDARY', result['Status'])
        self.assertEqual(1, result['IndexedFiles'])

    def test_staged_vendor_namespace_cannot_hide_in_clean_worktree(self):
        path = self.stage('Example.cs', b'namespace HslCommunication.Example;')
        path.write_bytes(b'namespace Independent;')
        with self.assertRaisesRegex(ValueError, 'HSL namespace/reference'):
            boundary.verify(self.root, self.inventory)

    def test_index_only_nested_private_path_is_rejected_case_insensitively(self):
        for relative in ('foo/Vendor/placeholder.txt', 'foo/.PRIVATE/placeholder.txt'):
            with self.subTest(relative=relative):
                path = self.stage(relative, b'')
                path.unlink()
                with self.assertRaisesRegex(ValueError, 'Private source path'):
                    boundary.verify(self.root, self.inventory)
                subprocess.run(['git', 'reset', '--quiet', '--', relative], cwd=self.root, check=True)

    def test_known_vendor_bytes_rejected_after_rename(self):
        import hashlib
        content = b'fixture source, not vendor code'
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        data['netstandardCompileInputs'] = [{'sha256': hashlib.sha256(content).hexdigest()}]
        self.inventory.write_text(json.dumps(data), encoding='utf-8')
        self.stage('renamed.txt', content)
        with self.assertRaisesRegex(ValueError, 'Licensed upstream source bytes'):
            boundary.verify(self.root, self.inventory)

    def test_known_vendor_bytes_cannot_hide_renamed_in_generated_artifacts(self):
        import hashlib
        content = b'fixture source hidden under ignored artifacts'
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        data['netstandardCompileInputs'] = [{'sha256': hashlib.sha256(content).hexdigest()}]
        self.inventory.write_text(json.dumps(data), encoding='utf-8')
        path = self.root/'artifacts/renamed.txt'; path.parent.mkdir(); path.write_bytes(content)
        with self.assertRaisesRegex(ValueError, 'Licensed upstream source bytes'):
            boundary.verify(self.root, self.inventory)

    def test_private_path_rejected_even_with_empty_content(self):
        self.stage('vendor/placeholder.txt', b'')
        with self.assertRaisesRegex(ValueError, 'Private source path'):
            boundary.verify(self.root, self.inventory)

    def test_ignored_private_roots_and_global_excludes_cannot_hide_source(self):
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
        self.stage('Qualified.cs', b'public sealed class Qualified { global::HslCommunication.SomeType? Value; }')
        with self.assertRaisesRegex(ValueError, 'HSL namespace/reference'):
            boundary.verify(self.root, self.inventory)

    def test_only_workspace_association_is_allowed_under_private_directory(self):
        private = self.root/'.private'; private.mkdir()
        (private/'workspace.json').write_text('{}\n', encoding='utf-8')
        boundary.verify(self.root, self.inventory)
        (private/'hidden.cs').write_text('namespace Independent;\n', encoding='utf-8')
        with self.assertRaisesRegex(ValueError, 'Private source path'):
            boundary.verify(self.root, self.inventory)

    def test_additional_metadata_bytes_are_rejected_after_rename(self):
        import hashlib
        content = b'original fixture metadata, not licensed code'
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        data['additionalSourceDigests'] = [hashlib.sha256(content).hexdigest()]
        self.inventory.write_text(json.dumps(data), encoding='utf-8')
        self.stage('renamed-metadata.txt', content)
        with self.assertRaisesRegex(ValueError, 'Licensed upstream source bytes'):
            boundary.verify(self.root, self.inventory)

    def test_malformed_additional_digest_list_is_rejected(self):
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        for digests in [None, 3, [True], ['z'*64], ['a'*64, 'a'*64]]:
            data['additionalSourceDigests'] = digests
            self.inventory.write_text(json.dumps(data), encoding='utf-8')
            with self.assertRaisesRegex(ValueError, 'Malformed additional'):
                boundary.verify(self.root, self.inventory)


if __name__ == '__main__':
    unittest.main()
