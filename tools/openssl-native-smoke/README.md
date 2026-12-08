# Standalone OpenSSL native diagnostic

This original tool builds the fixed official OpenSSL 3.5.10 source archive in
an isolated Windows CI directory. It contains no HSL implementation, binding
list, device address or private inventory. It never installs the SDK on the
machine, connects a device, publishes a package or changes DFUI dependencies.

```powershell
python tools/Verify-OpenSslNative.py --expected x64 --output artifacts/openssl-native-x64
# Use --expected arm64 on native Windows ARM64, with a fresh output directory.
```

The source lock records the official release URL, exact byte count, complete
SHA256, release commit and license digest. All archive paths/types/total size
are checked before extraction; links and case collisions are rejected. This
does not independently verify PGP/signed-Git trust or combined redistribution.
See the [official Windows notes](https://github.com/openssl/openssl/blob/938b2b47eb2a7c2d12fd0f23aa14b560249883ca/NOTES-WINDOWS.md)
and [installation instructions](https://github.com/openssl/openssl/blob/938b2b47eb2a7c2d12fd0f23aa14b560249883ca/INSTALL.md).

The runner must already provide MSVC and Windows Perl. VS's developer command
initializes a **child-only** environment. The compiler, nmake and dumpbin PE
machines must match the target native architecture. Perl's platform and file
machine are recorded separately; its presence does not establish SDK runtime
architecture. No tools are installed and no global environment is rewritten.

The configuration is `shared no-asm no-makedepend` with the corresponding
`VC-WIN64A` or `VC-WIN64-ARM` target. Upstream describes `no-asm` as a diagnostic
option, not a production recommendation. This explicitly limited candidate
does not select the production build or remove any protocol from the project.
Only `build_sw` is run; the upstream complete test suite remains unrun.

The C probe checks actual native OS/process matching, runtime version and
Windows C widths. It creates/releases local SSL contexts/sessions, memory BIOs
and library allocations, and reports loaded DLL paths. The verifier compares
these paths and bytes with the DLLs just built. Owned memory BIOs perform only
an in-process synthetic four-byte roundtrip. No socket, listener, handshake,
peer certificate, managed vendor binding or equipment access is exercised.
Free-call counters are not an allocator leak audit or callback/drain proof.

The workflow retains source fingerprints, SDK/DLL hashes, toolchain identity,
export listings, compiler/runtime logs and the upstream license. It does not
upload native binaries, sources or device data. A mismatching architecture
argument is rejected; this does not execute an opposite-architecture binary.
Actual native OS/process matching is checked in the successful execution.
Expanded acceptance claims are rejected. P0/P2/P3 platform, ABI, TLS, lifecycle and
distribution gates remain separate from this diagnostic result.
