# ============================================================================
# 文件名称 / File Name   : Verify-CommunicationWorkspace.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-08
# 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
#                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
# 功能说明 / Description : 核对公开仓库和私有仓库的配对关系，不加载厂商实现。
#                          Verify local public/private repository association, without vendor loading.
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
"""核对公开仓库和私有仓库的配对关系，不加载厂商实现。 / Verify local public/private repository association, without vendor loading.
"""
import json
from pathlib import Path
import subprocess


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
    return subprocess.check_output(['git', *args], cwd=root, text=True).strip()


root = Path(__file__).resolve().parents[1]
config = root/'.private/workspace.json'
settings = json.loads(config.read_text(encoding='utf-8-sig'))
private = Path(settings['privateRepositoryPath']).resolve()
if private == root.resolve() or private.is_relative_to(root.resolve()):
    raise ValueError('Private repository must be an independent checkout outside the public repository')
if git(root, 'config', '--local', 'dfui.communicationPrivatePath') != str(private):
    raise ValueError('Public local Git association mismatch')
if git(private, 'config', '--local', 'dfui.publicFrameworkPath') != str(root):
    raise ValueError('Private local Git association mismatch')
if git(private, 'remote', 'get-url', 'origin') != settings['privateRepositoryUrl']+'.git':
    raise ValueError('Private remote identity mismatch')
if git(root, 'remote', 'get-url', 'origin').removesuffix('.git') == settings['privateRepositoryUrl']:
    raise ValueError('Private repository is using the public origin')
if git(private, 'rev-parse', 'HEAD') != settings['privateCommit']:
    raise ValueError('Private checkout changed: explicitly update the local workspace pin')
git(private, 'check-ignore', 'framework.local.json')
git(root, 'check-ignore', '.private/workspace.json')
if git(root, 'ls-files', '.private'):
    raise ValueError('Private workspace configuration is tracked publicly')
reference = json.loads((private/'FRAMEWORK_REF.json').read_text(encoding='utf-8-sig'))
if reference['baselineCommit'] != settings['publicBaseline']:
    raise ValueError('Framework baseline differs between repositories')
print(json.dumps({'Status': 'PASS_COMMUNICATION_WORKSPACE_ASSOCIATION',
                  'Association': settings['associationMode'], 'PrivateCommit': settings['privateCommit'],
                  'FrameworkBaseline': settings['publicBaseline'], 'PublicConfigurationIgnored': True,
                  'PrivateConfigurationIgnored': True, 'RemoteVisibility': 'Verify separately with GitHub receipt'}))
