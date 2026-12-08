"""Exercise the public source gate without loading any licensed implementation."""
import importlib.util
import json
from pathlib import Path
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

    def test_known_vendor_bytes_rejected_after_rename(self):
        import hashlib
        content = b'fixture source, not vendor code'
        data = json.loads(self.inventory.read_text(encoding='utf-8-sig'))
        data['netstandardCompileInputs'] = [{'sha256': hashlib.sha256(content).hexdigest()}]
        self.inventory.write_text(json.dumps(data), encoding='utf-8')
        self.stage('renamed.txt', content)
        with self.assertRaisesRegex(ValueError, 'Licensed upstream source bytes'):
            boundary.verify(self.root, self.inventory)

    def test_private_path_rejected_even_with_empty_content(self):
        self.stage('vendor/placeholder.txt', b'')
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
