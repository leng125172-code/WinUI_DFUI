"""Reject licensed HSL implementation in the public Git index/worktree."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys


def git(root, *args):
    return subprocess.check_output(['git', *args], cwd=root)


def check_content(path, content, vendor_hashes):
    normalized = path.replace('\\', '/').lower()
    forbidden = ('.private/', 'vendor/', 'src/winui.dfui.communication.hslkernel/',
                 'src/winui.dfui.communication.drivers.hsl/')
    if normalized.startswith(forbidden):
        raise ValueError('Private source path in public Git: '+path)
    if hashlib.sha256(content).hexdigest() in vendor_hashes:
        raise ValueError('Licensed upstream source bytes in public Git: '+path)
    if normalized.endswith('.cs') and re.search(rb'\b(?:namespace|using)\s+(?:global::)?HslCommunication\b', content):
        raise ValueError('HSL namespace/reference in public C# implementation: '+path)
    if normalized.endswith('.csproj') and re.search(rb'(?:Include|Update)\s*=\s*[\x22\x27]HslCommunication(?:[.\x22\x27])', content, re.I):
        raise ValueError('Vendor package reference in public project: '+path)
    if Path(normalized).suffix in ('.dll', '.nupkg', '.zip', '.pfx', '.snk', '.p12') and 'hsl' in normalized:
        raise ValueError('Vendor binary/archive/key in public Git: '+path)


def verify(root, inventory):
    data = json.loads(inventory.read_text(encoding='utf-8-sig'))
    vendor_hashes = {row['sha256'] for key in ('netstandardCompileInputs', 'net45CompileInputs') for row in data[key]}
    additional = data.get('additionalSourceDigests', [])
    if not isinstance(additional, list) or any(not isinstance(digest, str) or
            re.fullmatch(r'[0-9a-f]{64}', digest) is None for digest in additional) or len(additional) != len(set(additional)):
        raise ValueError('Malformed additional licensed source digests')
    vendor_hashes.update(additional)
    dispositions = inventory.with_name('HSL_13_0_4_SOURCE_DISPOSITION.csv')
    if dispositions.exists():
        with dispositions.open(newline='', encoding='utf-8-sig') as source:
            vendor_hashes.update(row['SHA256'] for row in csv.DictReader(source))
    checked = 0
    # Check staged bytes as well: a clean working copy cannot hide a staged leak.
    for record in git(root, 'ls-files', '--stage', '-z').split(b'\0'):
        if not record:
            continue
        metadata, name = record.split(b'\t', 1)
        mode, oid, stage = metadata.split()
        path = name.decode('utf-8')
        if mode == b'160000':
            if any(term in path.lower() for term in ('hsl', 'vendor', '.private')):
                raise ValueError('Private vendor submodule in public Git: '+path)
            continue
        content = git(root, 'cat-file', 'blob', oid.decode())
        check_content(path, content, vendor_hashes)
        checked += 1
    worktree_count = 0
    for entry in git(root, 'ls-files', '--cached', '--others', '--exclude-standard', '-z').split(b'\0'):
        if not entry:
            continue
        path = entry.decode('utf-8')
        file = root/path
        if file.is_file():
            if file.is_symlink() and not file.resolve().is_relative_to(root.resolve()):
                raise ValueError('External file symlink in public Git: '+path)
            check_content(path, file.read_bytes(), vendor_hashes)
            worktree_count += 1
    return {'Status': 'PASS_PUBLIC_COMMUNICATION_BOUNDARY', 'IndexedFiles': checked,
            'WorktreeCandidates': worktree_count, 'VendorSourcesAllowed': False,
            'Scope': 'Known source digests, HSL C# references, private paths, and named vendor artifacts; not a complete secret scanner'}


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--repo', type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument('--inventory', type=Path, default=Path(__file__).resolve().parents[1]/'docs/communication/HSL_13_0_4_SOURCE_INVENTORY.json')
    args = parser.parse_args()
    try:
        print(json.dumps(verify(args.repo, args.inventory)))
    except (ValueError, OSError, subprocess.CalledProcessError) as error:
        print('FAIL_PUBLIC_COMMUNICATION_BOUNDARY: '+str(error), file=sys.stderr)
        sys.exit(1)
