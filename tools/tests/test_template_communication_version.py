# ============================================================================
# 文件名称 / File Name   : test_template_communication_version.py
# 项目/模块 / Module      : WinUI.DFUI.Templates
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-30
# 修改记录 / History     : 2026-12-30 Codex 初始创建 / Initial creation
#                          2026-12-30 Codex 分别验证旧框架覆盖和桥接版本提示 / Separate legacy overrides from bridge diagnostics
# 功能说明 / Description : 核对两个模板启用通讯时的版本要求与默认依赖。
#                          Verify the opt-in version requirement and default dependencies of both templates.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-30
# 核心职责 / Core Duty   : 从本次模板包生成项目，区分版本错误和包源缺件。
#                          Generate projects from a fresh package and distinguish invalid pins from missing packages.
# 关键约束 / Constraints : 仅用空的本机包源。版本格式通过不代表 Windows 还原或运行成功。
#                          Use an empty local feed. Valid syntax alone cannot establish Windows restore or execution.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""离线测试模板还原入口。 / Exercise generated project restore checks offline."""

import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from xml.etree import ElementTree


TEMPLATES = ("dfui-app", "dfui-workbench")
HOST = "WinUI.DFUI.Communication"
PREVIEW = "0.0.0-sdkpreview.g0123456789ab.ncdef0123"


class CommunicationVersionTests(unittest.TestCase):
    """使用实际模板引擎，防止生成时删掉 MSBuild 条件。 / Detect conditions dropped by the template engine."""

    @classmethod
    def dotnet(cls, *args, fail=False):
        """隔离还原缓存和模板注册。 / Keep restored packages and installed templates private to the test."""
        result = subprocess.run(
            ["dotnet", *args], cwd=cls.root, timeout=120, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
            encoding="utf-8", errors="replace",
            env=dict(os.environ, DOTNET_CLI_HOME=str(cls.root), NUGET_PACKAGES=str(cls.root / "packages"),
                     DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_CLI_UI_LANGUAGE="en-US",
                     DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE="1", DOTNET_GENERATE_ASPNET_CERTIFICATE="false"))
        if (result.returncode != 0) != fail:
            raise AssertionError(result.stdout)
        return result.stdout

    @classmethod
    def setUpClass(cls):
        """从本地模板源码打包，安装到临时目录。 / Pack local template sources and install in a disposable hive."""
        temp = tempfile.TemporaryDirectory()
        cls.addClassCleanup(temp.cleanup)
        cls.root = Path(temp.name)
        cls.empty = cls.root / "empty"
        cls.empty.mkdir()
        project = Path(__file__).resolve().parents[2] / "src" / "WinUI.DFUI.Templates"
        cls.dotnet("pack", project, "-c", "Release", "--source", cls.empty, "-p:NuGetAudit=false",
                   "--artifacts-path", cls.root / "build", "-o", cls.root / "feed", "--disable-build-servers")
        package, = (cls.root / "feed").glob("*.nupkg")
        cls.hive = ("--debug:custom-hive", cls.root / "hive")
        cls.dotnet("new", "install", package, *cls.hive)

    def generate(self, template, *options):
        """每个选项组合单独生成，避免复用旧产物。 / Generate each case in an empty project directory."""
        output = Path(tempfile.mkdtemp(dir=self.root))
        self.dotnet("new", template, "-n", "LineApp", "-o", output, "--no-update-check", *self.hive, *options)
        return output / "LineApp.csproj"

    def restore_error(self, project):
        """空源一定不能还原，用错误代码区分执行阶段。 / Use an empty feed to identify where restore stops."""
        return self.dotnet("restore", project, "--source", self.empty, "-p:EnableWindowsTargeting=true",
                           "-p:NuGetAudit=false", fail=True)

    def test_disabled_has_no_communication_dependency(self):
        """默认和显式关闭均不得添加通讯引用或校验。 / Neither default nor explicit opt-out adds the SDK or guard."""
        for template in TEMPLATES:
            for options in ((), ("--with-communication", "false"), ("--dfui-version", "2.1.0")):
                with self.subTest(template=template, options=options):
                    project = self.generate(template, *options)
                    text = project.read_text(encoding="utf-8-sig")
                    self.assertNotIn(HOST, text)
                    self.assertNotIn("DFUI1001", text)
                    self.assertNotIn("ExplainDfuiBridgeDependency", text)
                    if "--dfui-version" in options:
                        refs = ElementTree.parse(project).findall("ItemGroup/PackageReference")
                        self.assertEqual(["[2.1.0]"], [item.get("Version") for item in refs
                                                        if item.get("Include") == "WinUI.DFUI.Core"])
                    self.assertFalse((project.parent / "Communication").exists())

    def test_cold_restore_reports_the_selected_framework_for_both_templates(self):
        """未缓存桥接清单时提示实际 Core 版本。 / Explain the actual Core pin before a cold lookup."""
        for template in TEMPLATES:
            with self.subTest(template=template):
                project = self.generate(template, "--dfui-version", "2.1.0", "--with-communication",
                                        "--communication-version", PREVIEW)
                log = self.restore_error(project)
                self.assertIn("DFUI Core [2.1.0]", log)
                self.assertIn("--dfui-version", log)
                self.assertIn("DfuiBridge", log)
                self.assertIn("NU1101", log)
                self.assertNotIn("DFUI1001", log)
                self.assertNotIn("DFUI1002", log)

    def test_incomplete_or_invalid_version_stops_before_nuget(self):
        """缺版本、稳定版和错格式都要先报告参数。 / Missing, stable and malformed pins fail before package lookup."""
        for template in TEMPLATES:
            for version in (None, "9.8.7", PREVIEW[:-1], PREVIEW.replace("ab.", "AB.")):
                with self.subTest(template=template, version=version):
                    options = ("--communication-version", version) if version else ()
                    project = self.generate(template, "--with-communication", *options)
                    log = self.restore_error(project)
                    self.assertIn("DFUI1001", log)
                    self.assertIn("--communication-version", log)
                    self.assertNotIn("error NU", log)
                    self.assertFalse((project.parent / "obj" / "project.assets.json").exists())

    def test_valid_version_pins_three_packages_and_requires_feed(self):
        """正确格式只允许开始还原，缺包时仍须失败。 / Valid pins reach NuGet, which must reject missing packages."""
        for template in TEMPLATES:
            with self.subTest(template=template):
                project = self.generate(template, "--with-communication", "--communication-version", PREVIEW)
                refs = ElementTree.parse(project).findall("ItemGroup/PackageReference")
                pins = [(item.get("Include"), item.get("Version")) for item in refs if item.get("Include").startswith(HOST)]
                self.assertCountEqual(pins, [(HOST + suffix, f"[{PREVIEW}]") for suffix in ("", ".Abstractions", ".DfuiBridge")])
                self.dotnet("msbuild", project, "-t:CollectPackageReferences", "-p:EnableWindowsTargeting=true")
                log = self.restore_error(project)
                self.assertNotIn("DFUI1001", log)
                self.assertIn("NU1101", log)
                self.assertIn(HOST, log)
