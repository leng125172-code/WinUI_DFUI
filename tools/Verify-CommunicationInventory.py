"""Read-only verification of the fixed HSL input. Never builds or loads it."""
import argparse
import hashlib
import json
from pathlib import Path
import sys
import zipfile


def require(value, message):
    if not value:
        raise ValueError(message)


def verify(inventory, source_root, archive):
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
