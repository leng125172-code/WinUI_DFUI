#!/usr/bin/env python3
"""Verify the exact vendor-independent P1 software baseline without promoting release or protocol claims."""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import platform
import re
import subprocess
import sys
import uuid
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_PROFILE = ROOT / "tools" / "communication-p1-acceptance.json"
PROJECT_IDS = (
    "WinUI.DFUI.Communication.Abstractions",
    "WinUI.DFUI.Communication",
    "WinUI.DFUI.Communication.Simulator",
    "WinUI.DFUI.Communication.TestKit",
)
FORBIDDEN_REFERENCES = (
    "hslcommunication", "microsoft.ui.xaml", "windowsdesktop", "winforms",
    "winui.dfui.core", "winui.dfui.controls", "communitytoolkit.winui",
)
REQUIRED_FALSE_CLAIMS = (
    "p0Complete", "p1PhaseComplete", "p2Entered", "productionReleaseAccepted",
    "stableApiPromoted", "protocolAccepted", "vendorCodeExecuted", "fieldAccepted",
    "longRunAccepted", "winUiAccepted",
)
EXPECTED_REQUIRED_TESTS = (
    "CoreRegistrationIsIdempotentAndModuleConfigurationAccumulatesExactlyOnceOnStartup",
    "IndependentHostsCanUseTheSameDeviceIdentityWithoutSharingTheirCatalogOrOptions",
    "InvalidConfigurationPreventsOtherHostedServicesFromStarting",
    "HostStartReturnsWhileHandshakeIsBlockedAndScopeRemainsUntilActualShutdown",
    "CancellingHostStopWaitDoesNotDisposeTheDeviceScopeOrReturnFalseReleaseSuccess",
    "RootHostAsyncDisposalDrainsScopedDeviceDependenciesAfterACancelledStopWait",
    "OldConnectionIdentityIsRejectedWithoutCallingExecutor",
    "CancellationAfterSendingDoesNotCompleteTicketOrReturnBudgetWhileUnderlyingCallIsBlocked",
    "ExplicitPollingPublishesRealTypedEvidenceIntoOwnedSubscription",
    "SlowSubscriberRemainsBoundedWhileOwnerKeepsPolling",
    "SessionReplacementClearsQueuedOldDataRejectsOldCallbacksAndResetsSequences",
    "StartupReadyWaitsForRecoveryAndUsesNewScopeAndConnectionIdentity",
    "SentAndQueuedCommandsNeverTransferAndRetargetedOperationIdsRemainRejected",
    "OptionalOnlinePermanentFailureIsolatedAndRequiredSubscriptionsRemainAvailable",
    "HostRecoveryRetainsAppliedStateAndNeverReplaysUnknownCommand",
    "RealHostUsesSimulatorPollingAndWriteQueueAndReleasesAllReservations",
    "TwentyDevicesHundredPointsKeepFastAndSlowConsumersBoundedWithExactCounts",
    "ContractAssemblyDoesNotLoadVendorOrDesktopFrameworkDependencies",
    "IncomingMessageCopiesPayloadInBothDirectionsAndKeepsItsSession",
    "CompetingSendAndRejectionYieldExactlyOneStage",
    "ProtocolAcknowledgementCannotBeRecordedByAnotherGeneration",
    "FullBufferRejectsNewestWithoutOverwritingOrAdvancingItsRouteSequence",
    "OldOrOtherGenerationMessagesCannotPolluteTheCurrentSession",
    "ConcurrentOfferAndDisposeAccountForEveryAcceptedMessage",
    "StopWaitsForOriginalReceiveEnumeratorDespiteCancellationAndAbort",
    "FullInboxFailsSessionAndReportsUndeliveredMessageWithoutPretendingDelivery",
    "HostStopRetainsScopeAndLeaseUntilOriginalMessageEnumeratorReturns",
    "PublisherReturnWithoutProtocolEvidenceIsIndeterminate",
    "StopWaitsForOriginalPublisherAndKeepsIoLeaseAfterSentIsIndeterminate",
    "ThrowingCancellationCallbackIsCountedAfterTheOriginalSendDrains",
    "SupervisorPublishesOnlyCurrentReadySessionAndRemembersAcceptedOperation",
    "HostStopKeepsScopeLeaseAndIoPermitUntilOriginalPublishReturns",
    "OneOpenedSessionCanReceiveAndPublishWithIndependentBoundedRoles",
)


def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)


def digest(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def load_json(path: Path) -> dict:
    value = json.loads(path.read_text(encoding="utf-8-sig"))
    require(isinstance(value, dict), "P1 profile must be a JSON object.")
    return value


def input_paths() -> list[Path]:
    paths = [ROOT / name for name in (
        ".gitattributes", ".gitignore", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json",
        "tools/CommunicationApi.targets", "tools/CommunicationPreview.props", "tools/LibraryAnalyzers.globalconfig",
        "tools/Verify-CommunicationApi.py", "tools/Verify-CommunicationBoundary.py", "tools/Verify-CommunicationPackages.py",
        "tools/Verify-CommunicationP1.py", "tools/tests/test_communication_p1.py",
        "tools/tests/test_communication_packages.py", "tools/tests/test_communication_boundary.py",
        ".github/workflows/communication-p1.yml",
        "docs/communication/HSL_13_0_4_SOURCE_INVENTORY.json",
        "docs/communication/HSL_13_0_4_SOURCE_DISPOSITION.csv", "docs/communication/SDK_PREVIEW_PACKAGE.md",
        "LICENSE", "assets/PackageIcon.png",
    )]
    for identity in PROJECT_IDS:
        base = ROOT / "src" / identity
        paths.extend(p for p in base.rglob("*") if p.is_file() and
                     not {"bin", "obj"}.intersection(p.relative_to(base).parts) and
                     (p.suffix in (".cs", ".csproj") or p.name in ("PublicAPI.Shipped.txt", "PublicAPI.Unshipped.txt", "README.md")))
    test_base = ROOT / "tests" / "WinUI.DFUI.CommunicationTests"
    paths.extend(p for p in test_base.rglob("*") if p.is_file() and
                 not {"bin", "obj"}.intersection(p.relative_to(test_base).parts) and p.suffix in (".cs", ".csproj"))
    consumer = ROOT / "tools" / "communication-package-consumer"
    paths.extend(p for p in consumer.rglob("*") if p.is_file() and
                 not {"bin", "obj"}.intersection(p.relative_to(consumer).parts) and p.suffix in (".cs", ".csproj"))
    by_relative = {str(path.relative_to(ROOT)).replace("\\", "/"): path for path in paths}
    unique = [by_relative[name] for name in sorted(by_relative)]
    require(all(path.is_file() for path in unique), "A required P1 input file is missing.")
    return unique


def fingerprint_records(values: list[tuple[str, bytes]]) -> str:
    aggregate = bytearray()
    for relative, raw in values:
        aggregate.extend(relative.encode("utf-8")); aggregate.extend(b"\0"); aggregate.extend(raw)
    return digest(bytes(aggregate))


def source_fingerprint() -> tuple[str, list[dict]]:
    values = [(str(path.relative_to(ROOT)).replace("\\", "/"), path.read_bytes()) for path in input_paths()]
    records = [{"path": relative, "sha256": digest(raw)} for relative, raw in values]
    return fingerprint_records(values), records


def validate_profile(profile: dict, actual_fingerprint: str) -> None:
    require(set(profile) == {"schemaVersion", "scope", "sourceFingerprintSha256", "minimumDiscoveredTests",
                             "requiredTestCases", "packageMode", "apiMode", "claims"},
            "P1 profile contains a missing or additional top-level field.")
    require(profile.get("schemaVersion") == 1, "Unsupported P1 acceptance profile schema.")
    require(profile.get("scope") == "vendor_independent_p1_software_baseline_only", "P1 scope was widened or substituted.")
    require(profile.get("sourceFingerprintSha256") == actual_fingerprint, "P1 source fingerprint differs from the reviewed baseline.")
    require(profile.get("minimumDiscoveredTests") == 452, "P1 minimum test count must remain exactly 452.")
    tests = profile.get("requiredTestCases")
    require(tests == list(EXPECTED_REQUIRED_TESTS), "P1 required tests must match the exact reviewed closed set.")
    claims = profile.get("claims")
    require(isinstance(claims, dict) and set(claims) == {"p1SoftwareBaselineAccepted", *REQUIRED_FALSE_CLAIMS},
            "P1 claims must use the exact fail-closed claim set.")
    require(claims.get("p1SoftwareBaselineAccepted") is True and
            all(claims.get(name) is False for name in REQUIRED_FALSE_CLAIMS),
            "P1 profile contains an unsupported phase, release, protocol, field, UI, or long-run claim.")
    require(profile.get("packageMode") == "sdk_preview_not_release" and
            profile.get("apiMode") == "tracked_unshipped_not_stable",
            "P1 package/API modes must remain preview and unshipped.")


def validate_projects() -> dict:
    result = {}
    for identity in PROJECT_IDS:
        path = ROOT / "src" / identity / (identity + ".csproj")
        project = ET.parse(path)
        values = {name: project.findtext(".//" + name) for name in
                  ("TargetFramework", "UseWinUI", "UseWPF", "UseWindowsForms", "IsPackable")}
        require(values == {"TargetFramework": "net10.0", "UseWinUI": "false", "UseWPF": "false",
                           "UseWindowsForms": "false", "IsPackable": "false"},
                "P1 project dependency/packaging boundary changed: " + identity)
        references = [node.get("Include", "") for node in project.findall(".//ProjectReference")] + [
            node.get("Include", "") for node in project.findall(".//PackageReference")]
        require(not any(term in reference.lower() for reference in references for term in FORBIDDEN_REFERENCES),
                "P1 project directly references a UI or vendor dependency: " + identity)
        imports = [node.get("Project", "").replace("\\", "/") for node in project.findall("Import")]
        require("../../tools/CommunicationApi.targets" in imports, "P1 project lost its API tracking import: " + identity)
        shipped = (path.parent / "PublicAPI.Shipped.txt").read_text(encoding="utf-8-sig").splitlines()
        unshipped = (path.parent / "PublicAPI.Unshipped.txt").read_text(encoding="utf-8-sig").splitlines()
        shipped_count = sum(bool(line.strip()) and not line.startswith("#") for line in shipped)
        unshipped_count = sum(bool(line.strip()) and not line.startswith("#") for line in unshipped)
        require(shipped_count == 0 and unshipped_count > 0, "P1 API mode is no longer tracked-unshipped: " + identity)
        result[identity] = {"values": values, "directReferences": references,
                            "shippedDeclarations": shipped_count, "unshippedDeclarations": unshipped_count}
    return result


def run(command: list[str], log: Path, timeout: int = 900, env: dict[str, str] | None = None) -> str:
    log.parent.mkdir(parents=True, exist_ok=True)
    with log.open("w", encoding="utf-8") as stream:
        result = subprocess.run(command, cwd=ROOT, stdout=stream, stderr=subprocess.STDOUT, timeout=timeout, env=env)
    text = log.read_text(encoding="utf-8-sig")
    require(result.returncode == 0, "Command failed; inspect " + str(log))
    return text


def native_architecture() -> str:
    value = platform.machine().lower()
    if value in ("x86_64", "amd64"):
        return "x64"
    if value in ("aarch64", "arm64"):
        return "ARM64"
    raise ValueError("Unsupported native architecture for P1 acceptance: " + value)


def parse_test_summary(text: str) -> dict[str, int]:
    values = {}
    for name in ("total", "failed", "succeeded", "skipped"):
        match = re.search(r"^\s*" + name + r":\s*(\d+)\s*$", text, re.MULTILINE | re.IGNORECASE)
        require(match is not None, "P1 test runner summary is missing: " + name)
        values[name] = int(match.group(1))
    require(values["total"] == values["succeeded"] + values["failed"] + values["skipped"],
            "P1 test runner summary does not balance.")
    return values


def parse_discovered_tests(text: str) -> list[str]:
    tests = []
    for line in text.splitlines():
        if line.startswith("  "):
            name = line.strip()
            if name and not name.startswith("持续时间:") and not name.startswith("Duration:"):
                tests.append(name)
    # Keep only ordinary MSTest display names; headers and summaries contain punctuation not used here.
    tests = [name for name in tests if re.match(r"^[A-Za-z_][A-Za-z0-9_]*(?: \(.*\))?$", name)]
    return tests


def validate_discovered_tests(discovered: list[str], profile: dict) -> None:
    require(len(discovered) == profile["minimumDiscoveredTests"],
            "P1 discovered test count differs from the exact accepted baseline.")
    missing = [required for required in profile["requiredTestCases"] if not any(
        actual == required or actual.startswith(required + " (") for actual in discovered)]
    require(not missing, "P1 required acceptance tests are missing: " + ", ".join(missing))


def execute(profile_path: Path, output: Path, architecture: str, validate_only: bool) -> dict:
    actual_architecture = native_architecture()
    require(actual_architecture.lower() == architecture.lower(),
            "P1 acceptance must execute natively on the requested architecture.")
    fingerprint, inputs = source_fingerprint()
    profile = load_json(profile_path)
    validate_profile(profile, fingerprint)
    projects = validate_projects()
    report = {
        "result": "PASS",
        "scope": profile["scope"],
        "architecture": architecture,
        "nativeArchitecture": actual_architecture,
        "sourceCommit": subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True, encoding="utf-8").strip(),
        "sourceFingerprintSha256": fingerprint,
        "profileSha256": digest(profile_path.read_bytes()),
        "verifierSha256": digest(Path(__file__).read_bytes()),
        "inputCount": len(inputs),
        "projects": projects,
        "claims": profile["claims"],
        "validationMode": "static_profile_only" if validate_only else "full_software_baseline",
    }
    if validate_only:
        return report
    require(not subprocess.check_output(["git", "status", "--porcelain"], cwd=ROOT),
            "Full P1 acceptance requires a clean committed worktree for package provenance.")
    output.mkdir(parents=True, exist_ok=False)
    logs = output / "logs"
    run([sys.executable, "tools/Verify-CommunicationBoundary.py"], logs / "public-boundary.log")
    build_root = output / "contract-build"
    run(["dotnet", "build", "tests/WinUI.DFUI.CommunicationTests/WinUI.DFUI.CommunicationTests.csproj",
         "-c", "Release", "-p:Platform=" + architecture, "--artifacts-path", str(build_root), "-warnaserror"],
        logs / "contract-build.log", timeout=600)
    runners = list((build_root / "bin" / "WinUI.DFUI.CommunicationTests").rglob("WinUI.DFUI.CommunicationTests.dll"))
    require(len(runners) == 1, "Expected exactly one fresh P1 contract test runner.")
    test_env = dict(os.environ, DOTNET_CLI_UI_LANGUAGE="en-US")
    listing = run(["dotnet", str(runners[0]), "--no-ansi", "--progress", "off", "--list-tests"],
                  logs / "test-list.log", timeout=300, env=test_env)
    discovered = parse_discovered_tests(listing)
    validate_discovered_tests(discovered, profile)
    test_output = run(["dotnet", str(runners[0]), "--no-ansi", "--progress", "off",
                       "--minimum-expected-tests", str(profile["minimumDiscoveredTests"]), "--timeout", "120s"],
                      logs / "contract-tests.log", timeout=300, env=test_env)
    test_summary = parse_test_summary(test_output)
    require(test_summary["total"] == len(discovered) and test_summary["failed"] == 0 and
            test_summary["skipped"] == 0 and test_summary["succeeded"] == test_summary["total"],
            "P1 contract tests did not all execute and pass without skips.")
    api_output = output / "api"
    run([sys.executable, "tools/Verify-CommunicationApi.py", "--platform", architecture, "--output", str(api_output)],
        logs / "api-gate.log", timeout=600)
    package_output = output / "packages"
    run([sys.executable, "tools/Verify-CommunicationPackages.py", "--platform", architecture, "--sdk-preview",
         "--load-seconds", "5", "--lifecycle-cycles", "20", "--output", str(package_output)],
        logs / "package-gate.log", timeout=1500)
    api = load_json(api_output / "report.json")
    packages = load_json(package_output / "report.json")
    require(api.get("Result") == "PASS" and len(api.get("Declarations", {})) == 4,
            "P1 API drift gate did not pass for all projects.")
    require(packages.get("result") == "PASS" and packages.get("freshSdkContractRunnerExecuted") is True and
            packages.get("sdkContractTests") == {"total": 452, "failed": 0, "succeeded": 452, "skipped": 0} and
            packages.get("stableApiPromoted") is False and packages.get("defaultProductionPackagingUnchanged") is True and
            packages.get("shortLoad", {}).get("Result") == "PASS" and packages.get("lifecycle", {}).get("Result") == "PASS",
            "P1 real preview-package consumer evidence is incomplete or widened.")
    report.update({
        "discoveredTests": len(discovered),
        "testSummary": test_summary,
        "requiredTests": profile["requiredTestCases"],
        "apiReport": str((api_output / "report.json").relative_to(output)),
        "packageReport": str((package_output / "report.json").relative_to(output)),
        "packageCount": len(packages.get("packages", [])),
        "shortLoadSeconds": packages["shortLoad"]["RequestedSeconds"],
        "lifecycleCycles": packages["lifecycle"]["RequestedCycles"],
        "inputFiles": inputs,
    })
    (output / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return report


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--profile", type=Path, default=DEFAULT_PROFILE)
    parser.add_argument("--platform", choices=("x64", "ARM64"), default="x64")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--validate-only", action="store_true")
    parser.add_argument("--print-fingerprint", action="store_true")
    args = parser.parse_args()
    if args.print_fingerprint:
        print(source_fingerprint()[0])
        return
    suffix = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ") + "-" + uuid.uuid4().hex[:8]
    output = (args.output or ROOT / "artifacts" / ("communication-p1-" + args.platform.lower() + "-" + suffix)).resolve()
    try:
        result = execute(args.profile.resolve(), output, args.platform, args.validate_only)
    except (ValueError, OSError, subprocess.SubprocessError, KeyError, ET.ParseError) as error:
        parser.exit(1, "FAIL_COMMUNICATION_P1 " + str(error) + "\n")
    print(json.dumps({"result": result["result"], "scope": result["scope"],
                      "architecture": result["architecture"], "mode": result["validationMode"],
                      "report": None if args.validate_only else str(output / "report.json")}))


if __name__ == "__main__":
    main()
