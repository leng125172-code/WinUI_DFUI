"""Reject licensed HSL implementation in the public Git index/worktree."""
import argparse
import csv
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys


def git(root, *args):
    return subprocess.check_output(['git', *args], cwd=root)


def file_sha256(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def check_content(path, content, vendor_hashes):
    normalized = path.replace('\\', '/').lower()
    parts = tuple(part for part in normalized.split('/') if part)
    forbidden_components = {'.private', 'vendor', 'winui.dfui.communication.hslkernel',
                            'winui.dfui.communication.drivers.hsl'}
    if forbidden_components.intersection(parts):
        raise ValueError('Private source path in public Git: '+path)
    if hashlib.sha256(content).hexdigest() in vendor_hashes:
        raise ValueError('Licensed upstream source bytes in public Git: '+path)
    if normalized.endswith('.cs') and re.search(rb'\b(?:global::)?HslCommunication\b', content):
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
    # Explicitly reject private implementation roots even when Git ignore rules hide them.
    for relative in ('vendor', 'src/WinUI.DFUI.Communication.HslKernel', 'src/WinUI.DFUI.Communication.Drivers.Hsl'):
        if (root / relative).exists() or (root / relative).is_symlink():
            raise ValueError('Private source path in public worktree: ' + relative)
    private = root / '.private'
    if private.exists() or private.is_symlink():
        if private.is_symlink():
            raise ValueError('Private source path in public worktree: .private')
        entries = [path for path in private.rglob('*') if path.relative_to(private).as_posix() != 'workspace.json']
        if entries or not (private / 'workspace.json').is_file():
            raise ValueError('Private source path in public worktree: .private')

    # Walk physical files as well as Git candidates so global excludes and .git/info/exclude cannot hide source.
    # Generated trees are traversed and source-like/vendor-named files are inspected, without hashing multi-GB package caches.
    generated_directories = {'.vs', 'bin', 'obj', 'artifacts', '.project-atlas', '__pycache__', 'TestResults'}
    source_extensions = {'.cs', '.csproj', '.props', '.targets', '.sln', '.slnx'}
    vendor_extensions = source_extensions | {'.dll', '.nupkg', '.zip', '.pfx', '.snk', '.p12'}
    worktree_count = 0
    for directory, names, files in os.walk(root, followlinks=False):
        current = Path(directory)
        kept = []
        for name in names:
            child = current / name
            relative = child.relative_to(root)
            if relative.parts == ('.git',):
                continue
            if child.is_symlink():
                raise ValueError('External directory symlink in public worktree: ' + relative.as_posix())
            if relative.parts == ('.private',):
                kept.append(name)
                continue
            lowered_parts = tuple(part.lower() for part in relative.parts)
            if '.private' in lowered_parts or 'vendor' in lowered_parts:
                raise ValueError('Private source path in public worktree: ' + relative.as_posix())
            kept.append(name)
        names[:] = kept
        for name in files:
            file = current / name
            relative = file.relative_to(root)
            path = relative.as_posix()
            worktree_count += 1
            if path == '.private/workspace.json':
                continue
            lowered_parts = tuple(part.lower() for part in relative.parts)
            if '.private' in lowered_parts or 'vendor' in lowered_parts:
                raise ValueError('Private source path in public worktree: ' + path)
            if file.is_symlink() and not file.resolve().is_relative_to(root.resolve()):
                raise ValueError('External file symlink in public Git: ' + path)
            generated = any(part in generated_directories for part in relative.parts[:-1])
            suffix = file.suffix.lower()
            if generated:
                if file_sha256(file) in vendor_hashes:
                    raise ValueError('Licensed upstream source bytes in public Git: ' + path)
                if suffix in source_extensions or ('hsl' in path.lower() and suffix in vendor_extensions):
                    check_content(path, file.read_bytes(), vendor_hashes)
            else:
                check_content(path, file.read_bytes(), vendor_hashes)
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
