#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : test_communication_package_example.py
# 项目/模块 / Module      : Communication.ReadConsole
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-02
# 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
#                          2027-01-02 Codex 覆盖零序号和晚订阅 / Cover sequence zero and late subscriptions
#                          2027-01-02 Codex 区分架构、读数和释放错误 / Distinguish architecture, sample and release failures
# 功能说明 / Description : 检查示例拒绝不完整或不匹配的证据
#                          Reject incomplete and mismatched reader evidence
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-02
# 核心职责 / Core Duty   : 覆盖预览包标识、计数器读数与释放结果
#                          Exercise preview identity, counter readings and shutdown
# 关键约束 / Constraints : 输入仅为验证器的测试样本，不计入运行验收
#                          Test inputs cover validator behavior only and never count as runtime evidence
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================

"""测量示例验证器的拒绝分支。 / Exercise the reader verifier's rejection paths."""

from pathlib import Path
import runpy
import tempfile
import unittest

READER = runpy.run_path(str(Path(__file__).resolve().parents[1] / "Run-CommunicationReadExample.py"))


class ReaderReceiptTests(unittest.TestCase):
    """逐项更改一份小样，避免将真实包改坏。 / Mutate one fixture field at a time without touching real packages."""

    def setUp(self) -> None:
        """准备三个本地文件和两个平台通用的输出。 / Prepare three local files and architecture-neutral sample data."""
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        (self.root / "feed").mkdir()
        self.report = {"sourceCommit": "a" * 40, "result": "PASS", "committedInputBytesVerified": True,
                       "explicitSdkPreviewPack": True, "packages": []}
        for identity in sorted(READER["EXPECTED"]):
            raw = identity.encode("utf-8")
            filename = identity + ".1.0.0.nupkg"
            (self.root / "feed" / filename).write_bytes(raw)
            self.report["packages"].append({"id": identity, "version": "1.0.0", "file": filename,
                                            "repositoryCommit": self.report["sourceCommit"],
                                            "sha256": READER["digest"](raw), "sha512": READER["CHECKS"]["sha512"](raw)})
        self.lines = ["Simulator X64", *(f"2027-01-02T02:00:0{i}+08:00 count Good {i} seq={i}" for i in range(5)), "Released"]

    def stage(self) -> None:
        """将临时源复制到新目录。 / Copy the fixture packages to a new source."""
        READER["stage_feed"](self.root, self.report, self.root / "copy")

    def test_expected_packages_and_readings(self) -> None:
        """两个架构均可使用同一份托管预览包。 / Check both process markers with the managed preview."""
        self.stage()
        self.assertEqual(len(list((self.root / "copy").iterdir())), 3)
        READER["verify_lines"](self.lines, "x64")
        READER["verify_lines"](["Simulator ARM64", *self.lines[1:]], "arm64")

    def test_job_must_match_receipt(self) -> None:
        """不得拿 x64 的包回执交给 ARM64 作业。 / Reject an x64 package receipt in the ARM64 job."""
        (self.root / "report.json").write_text('{"platform":"x64"}', encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "different CI target"):
            READER["execute"](self.root, self.root / "work", "ARM64")

    def test_process_name_and_output_diagnostics(self) -> None:
        """实际进程、样本数和释放状态分别检查。 / Distinguish process identity, sample count and release."""
        valid = ["Simulator ARM64", *self.lines[1:]]
        READER["verify_lines"](valid, "ARM64")
        for lines, reason in ((self.lines, "architecture mismatch"),
                              (["Simulator Arm64", *valid[1:]], "architecture mismatch"),
                              ([], "Missing process architecture"),
                              (valid[:-1], "release marker"),
                              (valid[:3] + valid[4:], "five samples")):
            with self.subTest(reason=reason), self.assertRaisesRegex(ValueError, reason):
                READER["verify_lines"](lines, "ARM64")

    def test_late_subscriber(self) -> None:
        """首个序号较大仍为有效读数。 / A higher starting sequence is also valid."""
        lines = [self.lines[0], *(line[:-1] + str(i + 17) for i, line in enumerate(self.lines[1:6])), self.lines[-1]]
        READER["verify_lines"](lines, "x64")

    def test_repeated_or_invalid_sequence(self) -> None:
        """初次收到零应通过，重复零、倒退及越界应拒绝。 / Accept zero once and reject repeats, reversal and out-of-range values."""
        for position, value in ((1, "-1"), (2, "0"), (4, "1"), (4, "02"), (5, str(2**63))):
            lines = self.lines.copy()
            lines[position] = lines[position][:-1] + value
            with self.subTest(value=value), self.assertRaisesRegex(ValueError, "sample (order|sequence)"):
                READER["verify_lines"](lines, "x64")

    def test_missing_archive(self) -> None:
        """还原前拒绝丢失的包。 / Fail before restore when a package is absent."""
        (self.root / "feed" / self.report["packages"][0]["file"]).unlink()
        with self.assertRaises(FileNotFoundError):
            self.stage()

    def test_changed_bytes(self) -> None:
        """同名文件替换不能保留验证结果。 / A replacement with the same name must fail."""
        (self.root / "feed" / self.report["packages"][0]["file"]).write_bytes(b"other")
        with self.assertRaisesRegex(ValueError, "Changed SDK"):
            self.stage()

    def test_mixed_version(self) -> None:
        """拒绝不同版本的组合。 / Reject a mixed-version SDK."""
        self.report["packages"][0]["version"] = "2.0.0"
        with self.assertRaisesRegex(ValueError, "mixed"):
            self.stage()

    def test_duplicate_name(self) -> None:
        """拒绝用重复项替代缺失的包。 / A duplicate must not replace a required package."""
        self.report["packages"][0] = self.report["packages"][1]
        with self.assertRaisesRegex(ValueError, "duplicate"):
            self.stage()

    def test_wrong_commit(self) -> None:
        """同一版本也要比对来源提交。 / Check the source commit even when versions agree."""
        self.report["packages"][0]["repositoryCommit"] = "b" * 40
        with self.assertRaisesRegex(ValueError, "identity"):
            self.stage()

    def test_output_mutations(self) -> None:
        """逐一拒绝错误架构、缺样、坏质量、时间回退、停滞和未释放。 / Reject wrong platform, gaps, bad quality, reversal, stalls and missing release."""
        lines = self.lines
        for damaged in (["Simulator ARM64", *lines[1:]], lines[1:], lines[:-1],
                        [*lines[:2], lines[2].replace("Good", "Bad"), *lines[3:]],
                        [lines[0], lines[2], lines[1], *lines[3:]],
                        [lines[0], *(line.replace(f"Good {i}", "Good 0") for i, line in enumerate(lines[1:6])), lines[-1]],
                        [*lines[:-1], "Stopping"]):
            with self.subTest(damaged=damaged), self.assertRaises(ValueError):
                READER["verify_lines"](damaged, "x64")


if __name__ == "__main__":
    unittest.main()
