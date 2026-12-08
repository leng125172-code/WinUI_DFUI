"""Verify local public/private repository association, without vendor loading."""
import json
from pathlib import Path
import subprocess


def git(root, *args):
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
