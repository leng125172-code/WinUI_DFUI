# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationInventory.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 只读核对原始输入的文件清单与摘要，不编译或加载程序集。
#                          Read-only verification of the fixed HSL input. Never builds or loads it.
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
"""只读核对原始输入的文件清单与摘要，不编译或加载程序集。 / Read-only verification of the fixed HSL input. Never builds or loads it.
"""
import argparse
import hashlib
import json
from pathlib import Path
import sys
import zipfile


def require(value, message):
    """将不满足的前置条件作为核验失败报告，阻止继续使用无效输入。 / Stop validation on a failed precondition instead of consuming invalid input.

    Args:
        value: require 调用所用的 value。 / Value supplied by the caller.
        message: 失败或诊断时使用的说明。 / Context for diagnostics or failure reporting.

    Raises:
        ValueError: 输入或执行状态违反本步骤的约束。 / An input or runtime condition prevents this step from completing.
    """
    if not value:
        raise ValueError(message)


def verify(inventory, source_root, archive):
    """核对 Verify-CommunicationInventory.py 的输入约束，检查范围包括 archiveSha256, path, sha256, netstandardCompileInputs。 / Check Verify-CommunicationInventory.py invariants including archiveSha256, path, sha256, netstandardCompileInputs.

    Args:
        inventory: verify 调用所用的 inventory。 / Inventory supplied by the caller.
        source_root: verify 调用所用的 source_root。 / Source root supplied by the caller.
        archive: verify 调用所用的 archive。 / Archive supplied by the caller.

    Returns:
        verify 针对本次输入的结果。 / Result of verify for this input.
    """
    data = json.loads(inventory.read_text(encoding='utf-8-sig'))
    expected_archive = '757dd69432b13dcd82873e99d45ad3f854f0ef06aab728947ddf873d960fa489'
    require(data['archiveSha256'] == expected_archive, 'Unexpected archive baseline')
    require(hashlib.sha256(archive.read_bytes()).hexdigest() == expected_archive, 'Archive hash mismatch')
    with zipfile.ZipFile(archive) as zipped:
        archive_hashes = {name[len('hslcommunication/'):].lower(): hashlib.sha256(zipped.read(name)).hexdigest()
                          for name in zipped.namelist()
                          if name.startswith('hslcommunication/') and not name.endswith('/')
                          and name.lower().endswith(('.cs', '.csproj'))}

    def check_path(name):
        """核对 Verify-CommunicationInventory.py 的输入约束，检查范围包括 check path。 / Check Verify-CommunicationInventory.py invariants including check path.

        Args:
            name: check_path 调用所用的 name。 / Name supplied by the caller.

        Returns:
            check_path 针对本次输入的结果。 / Result of check path for this input.
        """
        rel = Path(name)
        require(not rel.is_absolute() and '..' not in rel.parts, 'Unsafe input path')
        path = (source_root/rel).resolve()
        require(path.is_relative_to(source_root.resolve()), 'Input escaped source root')
        require(path.is_file(), 'Missing input: '+name)
        actual = hashlib.sha256(path.read_bytes()).hexdigest()
        require(actual == archive_hashes.get(name.lower()), 'Input differs from fixed archive: '+name)
        return actual

    unique = {}
    for key, expected_count in [('netstandardCompileInputs', 588), ('net45CompileInputs', 605)]:
        rows = data[key]
        require(len(rows) == expected_count, key + ': input count mismatch')
        seen = set()
        for row in rows:
            normalized = row['path'].lower()
            require(normalized not in seen, 'Duplicate input: ' + row['path'])
            seen.add(normalized)
            require(check_path(row['path']) == row['sha256'], 'Source hash mismatch: ' + row['path'])
            if normalized in unique:
                require(unique[normalized] == row['sha256'], 'Conflicting input metadata')
            unique[normalized] = row['sha256']
    standard = {r['path'].lower() for r in data['netstandardCompileInputs']}
    legacy = {r['path'].lower() for r in data['net45CompileInputs']}
    require(standard <= legacy, 'NetStandard input not preserved by union')
    require(len(unique) == 605, 'Unexpected source union')
    require({r['path'].lower() for r in data['net45OnlyCompileInputs']} == legacy - standard,
            'Incomplete legacy-only inventory')
    require(len(data['plugins']) == 3, 'Plugin inventory incomplete')
    plugin_sources = set()
    for plugin in data['plugins']:
        require(check_path(plugin['project']) == plugin['sha256'], 'Plugin project mismatch')
        for name in plugin['files']:
            check_path(name)
            plugin_sources.add(name)
    return dict(Status='PASS_P0_SOURCE_IDENTITY', NetStandardInputs=588, Net45Inputs=605,
                UniqueCoreInputs=len(unique), LegacyOnlyInputs=len(legacy-standard),
                PluginProjects=3, PluginSourceFiles=len(plugin_sources),
                SourceModified=False, LibraryExecuted=False,
                ModificationPermission='Not established by this check',
                RedistributionPermission='Not established by this check')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--inventory', type=Path, default=Path(__file__).resolve().parents[1]/'docs/communication/HSL_13_0_4_SOURCE_INVENTORY.json')
    parser.add_argument('--source-root', type=Path, required=True)
    parser.add_argument('--archive', type=Path, required=True)
    parser.add_argument('--output', type=Path)
    args = parser.parse_args()
    try:
        result = verify(args.inventory, args.source_root, args.archive)
        if args.output:
            args.output.parent.mkdir(parents=True, exist_ok=True)
            args.output.write_text(json.dumps(result, indent=2)+'\n')
        print(json.dumps(result))
    except (ValueError, OSError, KeyError, TypeError, json.JSONDecodeError) as error:
        print('FAIL_P0_SOURCE_IDENTITY: '+str(error), file=sys.stderr)
        sys.exit(1)
