# Windows SDK unopened-object smoke

This original, isolated verification program consumes exactly `System.IO.Ports`
10.0.15, `Newtonsoft.Json` 13.0.4 and `Microsoft.Extensions.Hosting` 10.0.15
from NuGet.org. It contains no HSL implementation, project reference, private
inventory, licence code or device address. It is not a production driver or a
redistributable package. Its local build files isolate the WinUI repository's
root build settings.

From the repository root, on matching native Windows hardware:

```powershell
python tools/Verify-CommunicationSdkSmoke.py --expected x64 --output artifacts/sdk-unopened-x64
# On native Windows ARM64, use --expected arm64 and a new output directory.
```

The wrapper requires a fresh output directory, restores the locked actual
packages into a dedicated cache and builds with warnings as errors. It binds
the program to the SHA256 of its source/configuration/lock file and verifier.
It compares the three loaded managed assemblies with the Windows runtime
payloads in the restored packages, verifies root package identity/source/MIT
declarations, pins the three reviewed signed ZIP SHA256 values, checks the
archive/cache/lock evidence, and tests wrong-architecture
rejection. This is not an independent certificate-trust verification or an
audit of every transitive package licence or native ABI. The pinned packages'
managed Windows payloads are architecture neutral; their hashes do not prove
the selection or execution of architecture-specific native payloads.

The program checks that registration and Host startup do not construct ports,
then creates/configures/disposes 32 unopened `SerialPort` objects. It also
roundtrips synthetic JSON under two cultures, rejects malformed JSON, and
resolves six selected Windows system exports without invoking those exports.
Both OS and process architecture must match the requested architecture. Linux
and emulated/wrong-architecture execution fail before port construction.

It never enumerates or opens device ports, reads/writes serial data, starts a
listener, executes vendor code or connects to a device. Unopened-object
disposal does **not** accept serial close/wakeup, callback drain, wire protocol,
hardware compatibility, SDK migration equivalence or complete native ABI.
These remain separate tests. `DevicePortsOpened`, `PortIoPerformed`,
`SerialCloseWakeupOrDrainAccepted` and `CompleteProtocolOrNativeAbiAccepted`
remain false in a successful report.

The project disables the SDK's implicit workload library-packs and legacy
fallback package folders. A runner's preinstalled workload cache must not add
a second source to this NuGet.org-only experiment. The verifier rejects other
sources and saves the actual restore graph even when validation fails.

The dedicated `communication-sdk.yml` workflow runs the same verifier on x64
and native `windows-11-arm`. It uploads JSON/log evidence, not vendor sources,
SDK binaries or a production NuGet package. Ordinary DFUI applications and
their desktop shortcuts are unaffected.

For a machine without Python, the same source-bound C# program can be restored,
published and invoked through existing PowerShell/.NET. Preserve the source
hashes, exact commands, process exit codes, package evidence and runtime JSON;
validate the returned runtime JSON with the Python verifier on another host.
Record this route explicitly instead of claiming the Python wrapper ran on
that machine. No Python installation or execution-policy change is necessary.
