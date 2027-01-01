#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : test_gallery_communication_windows.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 检验 Gallery 实窗记录的失配处理。
#                          Exercise mismatch handling for Gallery window observations.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 区分运行版本、采集缺项、旧崩溃与真实的恢复计数。
#                          Separate revisions, missing controls, crashes and observed recovery counts.
# 关键约束 / Constraints : 使用脱敏摘要和内存测试数据，不启动 Gallery 或连接设备。
#                          Use the public summary and in-memory fixtures without launching Gallery or accessing devices.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""归档数值和拒绝条件回归。 / Regression checks for recorded values and rejection paths."""

from pathlib import Path
from struct import pack
import runpy
import unittest
from zlib import compress, crc32


VERIFY = runpy.run_path(str(Path(__file__).resolve().parents[1] / "Verify-GalleryCommunicationWindows.py"))


def tiny_png():
    """生成一像素的测试输入，隔离截图解析。 / Build one test pixel for the PNG parser only."""
    def chunk(kind, data):
        """按 PNG 规范包含类型与数据的校验和。 / Include the PNG checksum over type and payload."""
        return pack(">I", len(data)) + kind + data + pack(">I", crc32(kind + data))

    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", pack(">II5B", 1, 1, 8, 0, 0, 0, 0))
            + chunk(b"IDAT", compress(b"\x00\xff")) + chunk(b"IEND", b""))


class GalleryObservations(unittest.TestCase):
    """只在内存中改变一项，验证检测位置。 / Check the rejection point for each in-memory change."""

    def setUp(self):
        """每例从同一份摘要出发。 / Reset the public summary before each case."""
        self.data = VERIFY["read"](VERIFY["RECEIPT"].read_bytes())
        self.runs = self.data["runs"]
        self.frames = self.runs[-1]["frames"]

    def reject(self, reason):
        """验证异常原因，防止只依赖总摘要。 / Require a specific failure before the aggregate digest check."""
        with self.assertRaisesRegex(ValueError, reason):
            VERIFY["validate"](self.data)

    def test_original(self):
        """历史崩溃与最后一次复测应同时存在。 / Keep historical crashes alongside the final run."""
        VERIFY["validate"](self.data)
        self.assertEqual(227, sum(run["pairs"] for run in self.runs))
        self.assertEqual(3, sum(bool(run["fault"]) for run in self.runs))

    def test_scope(self):
        """模拟记录不能登记为设备试验。 / A simulator record cannot claim hardware testing."""
        self.data["hardware"] = True
        self.reject("scope")

    def test_missing_crash(self):
        """同一编译版本后续未复现仍应保留旧故障。 / A successful repeat cannot erase an earlier crash."""
        self.runs[3]["fault"] = None
        self.reject("fault")

    def test_wrong_process(self):
        """不同进程不得共用采集文件。 / Separate processes require separate captures."""
        self.runs[4]["archiveSha256"] = self.runs[3]["archiveSha256"]
        self.reject("archive or library")

    def test_swapped_library(self):
        """固定通讯库不随应用修订变化。 / The communication assemblies are fixed across app revisions."""
        self.runs[-1]["build"]["librariesSha256"] = "0" * 64
        self.reject("archive or library")

    def test_wrong_release(self):
        """拒绝错用旧 DLL。 / Reject a DLL from a different revision."""
        self.runs[-1]["build"]["dllSha256"] = self.runs[0]["build"]["dllSha256"]
        self.reject("retest binary")

    def test_missing_read_is_not_zero(self):
        """核对基线 UIA 缺项，不能补成零读数。 / Missing controls must not become zero readings."""
        row = next(r for r in self.runs[0]["frames"] if r[3] == "missing")
        self.assertIsNone(row[4])
        row[3] = "en"
        self.reject("baseline omissions")

    def test_insufficient_transitions(self):
        """每次断线恢复应留下两次状态变化。 / Each simulated outage must add two state changes."""
        index = next(i for i, row in enumerate(self.frames) if row[8] == "request")
        self.frames[index + 1][7] = 1
        self.reject("recovery counters")

    def test_counter_reset(self):
        """计数归零可能是页面重建，不能当连续采集。 / A reset can indicate page replacement."""
        self.frames[1][4] = self.frames[0][4]
        self.reject("counter order")

    def test_empty_search(self):
        """清空搜索后若仍出现列表须被识别。 / Catch suggestions left open after clearing search."""
        self.frames[-1][10] = True
        self.reject("suggestions")

    def test_wrong_width(self):
        """临界宽度的导航项状态随实际窗口核对。 / Check the navigation item at the observed boundary."""
        next(row for row in self.frames if row[1] == 1102)[1] = 1101
        self.reject("navigation item")

    def test_unexpected_data(self):
        """拒绝摘要外附加字段。 / Reject unexpected fields in the public payload."""
        self.data["extra"] = True
        self.reject("summary identity")

    def test_duplicate_keys(self):
        """拒绝重复标识。 / Reject duplicate identifiers."""
        with self.assertRaisesRegex(ValueError, "duplicate name"):
            VERIFY["read"](b'{"pid":1,"pid":2}')

    def test_png(self):
        """错配尺寸、损坏和不完整截图均不能计入。 / Reject mismatched, corrupt and incomplete images."""
        image = tiny_png()
        verify = VERIFY["check_png"]
        verify(image, 1, 1)
        for bad, width in [(image, 2), (image[:-12], 1), (image[:-1] + b"\x00", 1), (image + b"\n", 1)]:
            with self.subTest(width=width, length=len(bad)), self.assertRaises(ValueError):
                verify(bad, width, 1)


if __name__ == "__main__":
    unittest.main()
