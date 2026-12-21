# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationBoundary.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 拦截进入公开索引或工作区的商业实现文件。
#                          Reject licensed HSL implementation in the public Git index/worktree.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
# 生成时间 / Generated   : 2026-12-08
# 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
#                          Evaluate results against the supplied inputs and report discrepancies.
# 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
#                          Scope results to the supplied inputs and environment. Propagate failures.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""拦截进入公开索引或工作区的商业实现文件。 / Reject licensed HSL implementation in the public Git index/worktree.
"""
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
    """按指定版本读取仓库信息，将历史输入与当前工作区分开。 / Read revision-specific data separately from working tree content.

    Args:
        root: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        args: git 调用所用的 args。 / Args supplied by the caller.

    Returns:
        git 针对本次输入的结果。 / Result of git for this input.

    Side effects:
        运行外部进程。 / Starts an external process.
    """
    return subprocess.check_output(['git', *args], cwd=root)


def file_sha256(path):
    """为 Verify-CommunicationBoundary.py 处理 file sha256，结果仅对应当前输入。 / Handle file sha256 for the current Verify-CommunicationBoundary.py inputs.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.

    Returns:
        file_sha256 针对本次输入的结果。 / Result of file sha256 for this input.
    """
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def check_content(path, content, vendor_hashes):
    """核对 Verify-CommunicationBoundary.py 的输入约束，检查范围包括 check content。 / Check Verify-CommunicationBoundary.py invariants including check content.

    Args:
        path: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        content: check_content 调用所用的 content。 / Content supplied by the caller.
        vendor_hashes: check_content 调用所用的 vendor_hashes。 / Vendor hashes supplied by the caller.

    Raises:
        ValueError: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.
    """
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
    """核对 Verify-CommunicationBoundary.py 的输入约束，检查范围包括 sha256, SHA256。 / Check Verify-CommunicationBoundary.py invariants including sha256, SHA256.

    Args:
        root: 本次处理的路径或来源标识。 / Path or source identity for this operation.
        inventory: verify 调用所用的 inventory。 / Inventory supplied by the caller.

    Returns:
        verify 针对本次输入的结果。 / Result of verify for this input.

    Raises:
        ValueError: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.
    """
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
