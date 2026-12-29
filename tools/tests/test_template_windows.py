# ============================================================================
# 文件名称 / File Name   : test_template_windows.py
# 项目/模块 / Module      : tools/tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-29
# 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
#                          2026-12-30 Codex 固定测试入口的编码 / Write the sample entry point as UTF-8
# 功能说明 / Description : 检查实窗回执校验和验收编译项的失效条件。
#                          Exercise the rejection paths for window receipts and acceptance compile items.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-29
# 核心职责 / Core Duty   : 替换一项记录或输入，验证跨进程和跨版本的错误会被拦截。
#                          Alter one field or input to expose mixed process or package evidence.
# 关键约束 / Constraints : 合成回执与静态输入不能作为实际窗口启动证据。
#                          Synthetic receipts and static inputs cannot attest to a real window launch.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""实窗入口的离线反例。 / Offline counterexamples for the window checks."""

import importlib.util
import os
from pathlib import Path
import tempfile
import unittest
import xml.etree.ElementTree as ET

SPEC = importlib.util.spec_from_file_location("template_windows", Path(__file__).parents[1] / "Verify-TemplateWindows.py")
CHECK = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(CHECK)


class TemplateWindowTests(unittest.TestCase):
    """每项测试独立保留一份匹配的进程和关窗记录。 / Start each case with matching child and close records."""

    def setUp(self):
        """基准仅用于校验逻辑。 / Build a baseline only for the validators."""
        self.app = "Template_app_communication"
        self.run = "d" * 32
        self.hashes = {name + ".dll": str(i) * 64 for i, name in enumerate((self.app, *CHECK.LIBRARIES))}
        self.ready = dict(run=self.run, pid=41, hwnd=42, width=853.5, height=642, build=26100,
                          os="Arm64", process="Arm64", rootLoaded=True, hostStarted=True, state="Disabled",
                          window=self.app + ".MainWindow", devices=0, loaded=self.hashes.copy(),
                          **dict.fromkeys(CHECK.SWITCHES, False))
        self.closed = dict(run=self.run, pid=41, hwnd=42, hostStopped=True, disposed=True, completed=True, released=True)

    def check_ready(self, **changes):
        """将变动与固定进程、版本及窗口比对。 / Compare each change against the same child, version and window."""
        CHECK.verify_ready({**self.ready, **changes}, self.run, 41, self.app, "ARM64", self.hashes)

    def test_matched_receipts_for_each_architecture(self):
        """接受同构回执。 / Accept internally consistent native receipts."""
        self.check_ready()
        CHECK.verify_ready(dict(self.ready, os="X64", process="X64"), self.run, 41, self.app, "x64", self.hashes)
        CHECK.verify_closed(self.closed, self.ready, 0)

    def test_rejects_emulation_and_session_substitution(self):
        """不接收仿真、其他窗口或旧进程。 / Reject emulation and stale process or window identities."""
        for key, value in (("process", "X64"), ("os", "X64"), ("build", 19045), ("hwnd", False),
                           ("window", "Other.MainWindow"), ("pid", 42), ("run", "e" * 32)):
            with self.subTest(key=key), self.assertRaises(ValueError):
                self.check_ready(**{key: value})

    def test_rejects_missing_layout_and_disabled_state(self):
        """窗口尺寸应有效，所有通讯功能均停用。 / Require valid dimensions and disabled communication paths."""
        for key, value in [("width", 0), ("height", float("nan")), ("height", True), ("rootLoaded", 1),
                           ("hostStarted", False), ("devices", False), ("devices", 1), ("state", "Running"),
                           *[(switch, True) for switch in CHECK.SWITCHES]]:
            with self.subTest(key=key, value=value), self.assertRaises(ValueError):
                self.check_ready(**{key: value})

    def test_rejects_dll_substitutions(self):
        """逐一替换应用和五个包的运行文件。 / Substitute the app image and each of five library images."""
        for name in self.hashes:
            with self.subTest(name=name), self.assertRaises(ValueError):
                self.check_ready(loaded={**self.hashes, name: "e" * 64})

    def test_rejects_exit_without_disposal(self):
        """进程退出不能抵消停机或回收失败。 / A process exit cannot mask missing cleanup."""
        for key, value in (("hostStopped", False), ("disposed", False), ("completed", False), ("released", 1),
                           ("pid", 42), ("hwnd", 11), ("run", "e" * 32)):
            with self.subTest(key=key), self.assertRaises(ValueError):
                CHECK.verify_closed({**self.closed, key: value}, self.ready, 0)
        with self.assertRaises(ValueError):
            CHECK.verify_closed(self.closed, self.ready, 1)

    def test_rejects_repeated_or_extra_fields(self):
        """禁止用第二个同名字段掩盖失败。 / Reject an overriding duplicate field."""
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "closed.json"
            path.write_text('{"released":false,"released":true}', encoding="utf-8")
            with self.assertRaises(ValueError):
                CHECK.read_observation(path)
        with self.assertRaises(ValueError):
            self.check_ready(unexpected=True)

    def test_templates_are_unmodified(self):
        """两种模板都只写入单独的观察目录。 / Write observation calls only to a separate directory for each template."""
        for template in CHECK.CONSOLE.VARIANTS.values():
            directory = CHECK.BRIDGE.ROOT / "src/WinUI.DFUI.Templates/templates" / template
            before = {name: (directory / name).read_bytes() for name in ("App.xaml.cs", "MainWindow.xaml.cs")}
            with self.subTest(template=template), tempfile.TemporaryDirectory() as folder:
                hooks = Path(folder) / "hooks"
                result = CHECK.prepare_hooks(directory, hooks)
                self.assertEqual(result["original"], {name: CHECK.digest(data) for name, data in before.items()})
                self.assertEqual(set(result["compiled"]), {*before, "TemplateWindow.targets", "TemplateWindowProbe.cs"})
                for name, data in before.items():
                    self.assertEqual((directory / name).read_bytes(), data)
                    self.assertNotIn(b"TemplateWindowProbe", data)
                    self.assertIn(b"TemplateWindowProbe", (hooks / name).read_bytes())
                app = (hooks / "App.xaml.cs").read_text(encoding="utf-8-sig")
                self.assertIn("builder.Services.AddTemplateCommunication();", app)
                self.assertIn("window.StartAsync)", app)

    def test_rejects_ambiguous_entry_point(self):
        """入口变化后要求人工复核。 / Require review when the generated entry point changes."""
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "App.xaml.cs").write_text("_lifecycle = new DfuiHostLifecycle(builder.Build(), this);" * 2, encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "ambiguous"):
                CHECK.prepare_hooks(root, root / "hooks")

    def test_links_require_opt_in_and_original_project(self):
        """确认编译项不向其他项目传播。 / Prevent links from propagating to other projects."""
        group = ET.parse(CHECK.HOOKS / "TemplateWindow.targets").getroot().find("ItemGroup")
        self.assertEqual(group.get("Condition"),
                         "'$(DfuiVerifyTemplateWindow)' == 'true' and '$(MSBuildProjectName)' == '$(DfuiTemplateName)'")
        self.assertEqual([item.get("Remove") for item in group.findall("Compile[@Remove]")],
                         ["App.xaml.cs;MainWindow.xaml.cs"])
        self.assertEqual([item.get("Link") for item in group.findall("Compile[@Include]")],
                         ["App.xaml.cs", "MainWindow.xaml.cs", "TemplateWindowProbe.cs"])

    @unittest.skipIf(os.name == "nt", "Requires a non-Windows host.")
    def test_linux_has_no_desktop_evidence(self):
        """非 Windows 平台无法签发实窗回执。 / Reject desktop evidence on non-Windows hosts."""
        with self.assertRaisesRegex(ValueError, "Windows"):
            CHECK.check_desktop()
