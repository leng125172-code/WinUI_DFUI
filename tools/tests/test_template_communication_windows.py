#!/usr/bin/env python3
# ============================================================================
# 文件名称 / File Name   : test_template_communication_windows.py
# 项目/模块 / Module      : tools
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2027-01-01
# 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
# 功能说明 / Description : 检验模板包选项与实窗记录的对应关系。
#                          Test the mapping between package options and live template windows.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2027-01-01
# 核心职责 / Core Duty   : 拒绝跨构建拼接、依赖丢失和超出实际加载范围的结论。
#                          Reject mixed builds, missing dependencies and claims beyond observed module loads.
# 关键约束 / Constraints : 只修改内存副本，不读取受控归档或操作用户桌面。
#                          Use in-memory copies only. Do not read private archives or interact with the desktop.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""公开模板实窗摘要的正反例。 / Positive and negative checks for the public template summary."""

from pathlib import Path
import runpy
import unittest


VERIFY = runpy.run_path(str(Path(__file__).resolve().parents[1] / "Verify-TemplateCommunicationWindows.py"))


class TemplateWindowReport(unittest.TestCase):
    """检查七个独立模板和实窗之间的对应关系。 / Match each of seven independent projects with its window."""

    def setUp(self):
        """每次重读公有数据，避免测试间相互污染。 / Isolate every test with a fresh public record."""
        self.report = VERIFY["read"](VERIFY["RECEIPT"].read_bytes())
        self.rows = self.report["variants"]

    def reject(self, reason):
        """先检查具体业务约束，再检查固定摘要。 / Require the specific rule before the final digest."""
        with self.assertRaisesRegex(ValueError, reason):
            VERIFY["validate"](self.report)

    def test_receipt(self):
        """固定来源下的七次发布应各有一次独立启动。 / Require a launch for each publication."""
        VERIFY["validate"](self.report)
        self.assertEqual(2652, sum(row["files"] for row in self.rows))
        self.assertEqual(373, sum(row["libraries"] for row in self.rows))
        self.assertEqual(5, sum(row["window"]["view"] == "Login" for row in self.rows))

    def test_field_and_sign_in(self):
        """首屏不证明登录、桥接调用或设备试验。 / The first view cannot certify sign-in, bridge use or devices."""
        for key in ("signInTested", "bridgeObserved", "hardware", "fieldWrites"):
            with self.subTest(key=key):
                self.report[key] = True
                self.reject("scope")
                self.report[key] = False

    def test_private_batch_substitution(self):
        """不同批次的窗口原件不能替换。 / Reject a window archive from another batch."""
        self.report["windowsSha256"] = "0" * 64
        self.reject("batch identity")

    def test_duplicate(self):
        """同一项不能重复计数。 / A duplicate cannot replace an unobserved variant."""
        self.rows[-1] = self.rows[-2]
        self.reject("variant set")

    def test_reused_process(self):
        """日志必须能按进程唯一归属。 / Keep a distinct process identity per log set."""
        self.rows[1]["window"]["pid"] = self.rows[0]["window"]["pid"]
        self.reject("distinct observations")

    def test_different_runtime(self):
        """拒绝未声明的宿主版本变化。 / Reject a hidden change to the runtime."""
        self.rows[2]["window"]["runtimeSha256"] = "0" * 64
        self.reject("runtime identity")

    def test_reused_binary(self):
        """不同生成工程不得借用另一份应用。 / Reject a shared binary across generated projects."""
        self.rows[1]["appDllSha256"] = self.rows[0]["appDllSha256"]
        self.reject("distinct builds")

    def test_graph_substitution(self):
        """防止误用关闭通讯的依赖图。 / Reject the default graph for an opt-in application."""
        self.rows[2]["graph"] = self.rows[0]["graph"]
        self.reject("graphs")

    def test_reference_mapping(self):
        """无登录通讯工作台应核对有通讯的 CI 参考图。 / Map the direct workbench to its communication baseline."""
        self.rows[-1]["baseline"] = "workbench-noauth"
        self.reject("options")

    def test_missing_bridge(self):
        """带通讯选项的发布目录应包含桥接程序集。 / The opt-in publish directory must include the bridge."""
        self.rows[2]["published"].remove(VERIFY["BRIDGE"])
        self.reject("published modules")

    def test_wrong_load_claim(self):
        """已发布的桥接 DLL 不自动算作已加载。 / Publication alone cannot imply a loaded bridge."""
        self.rows[-1]["window"]["loaded"].append(VERIFY["BRIDGE"])
        self.reject("window modules")

    def test_default_is_free_of_communication(self):
        """默认模板不能暗中载入通讯模块。 / Keep the default template free of communication modules."""
        self.rows[0]["window"]["loaded"].extend(sorted(VERIFY["HOST"]))
        self.reject("window modules")

    def test_unexpected_login(self):
        """无登录模板应直接打开工作台。 / The no-auth template must open its workbench directly."""
        self.rows[-1]["window"]["view"] = "Login"
        self.reject("window controls")

    def test_process_sample(self):
        """检查退出码和采样时套接字数量，不能推断全程。 / Check exit codes and socket counts at the instant sampled."""
        for key in ("tcp", "udp", "exitCode"):
            with self.subTest(key=key):
                self.rows[-1]["window"][key] = 1
                self.reject("exit and socket")
                self.rows[-1]["window"][key] = 0

    def test_extra_data(self):
        """公开回执仅保留固定字段。 / Keep the public receipt restricted to known fields."""
        self.rows[-1]["extra"] = "unexpected"
        self.reject("summary identity")


if __name__ == "__main__":
    unittest.main()
