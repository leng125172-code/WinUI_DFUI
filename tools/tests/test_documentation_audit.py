# ============================================================================
# 文件名称 / File Name   : test_documentation_audit.py
# 项目/模块 / Module      : tools.tests.documentation_audit
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-16
# 修改记录 / History     : 2026-12-16 Codex 初始创建 / Initial creation
#                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
#                          2026-12-21 Codex 验证可选参数文档 / Check optional parameter documentation
#                          2026-12-29 Codex 覆盖长文件头与后续伪造字段 / Cover long headers and misplaced fields
# 功能说明 / Description : 验证双语文档检查对条件编译、接口和枚举的覆盖。
#                          Checks documentation coverage for conditional compilation, interfaces and enums.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-16
# 核心职责 / Core Duty   : 在临时索引中构造合规和缺项样本，验证退出码及声明计数。
#                          Uses a disposable index to check exit codes and declaration counts on valid and invalid examples.
# 关键约束 / Constraints : 只解析测试文本，不编译或执行被检查的项目。
#                          Only parse fixture text. Never build or execute the inspected project.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================

"""在独立目录验证文档检查工具。 / Exercise the documentation checker in an isolated directory."""

import json
from pathlib import Path
import subprocess
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "tools/DocumentationAudit"
DLL = PROJECT / "bin/Release/net10.0/DocumentationAudit.dll"


class DocumentationAuditTests(unittest.TestCase):
    """检查工具须能识别局部漏注。 / Verify that partial documentation cannot mask gaps."""

    @classmethod
    def setUpClass(cls):
        """只构建检查器，构建失败则终止本组。 / Build only the checker and abort the suite on build failure."""
        subprocess.run(["dotnet", "build", str(PROJECT), "-c", "Release", "-warnaserror"], check=True, cwd=ROOT)

    def inspect_sources(self, files, expected):
        """检查临时索引并返回文件级结果。 / Check a disposable index and return per-file results.

        Args:
            files: 相对文件名和内容。 / Relative names and fixture contents.
            expected: 预期进程退出码。 / Expected process exit code.

        Returns:
            按文件名索引的缺项清单。 / File reports indexed by name.
        """
        with tempfile.TemporaryDirectory() as folder:
            for name, data in files.items():
                (Path(folder) / name).parent.mkdir(parents=True, exist_ok=True)
                (Path(folder) / name).write_text(data, encoding="utf-8")
            subprocess.run(["git", "init", "-q"], cwd=folder, check=True)
            subprocess.run(["git", "add", "."], cwd=folder, check=True)
            run = subprocess.run(["dotnet", str(DLL), folder], cwd=ROOT, stdout=subprocess.PIPE)
            self.assertEqual(run.returncode, expected)
            return {item["path"]: item for item in json.loads(run.stdout)["files"]}

    def test_unstaged_split(self):
        """原文件已移走时也应检查新目录的未暂存类型。 / Check an unstaged type even after its tracked source was moved."""
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            subprocess.run(["git", "init", "-q"], cwd=root, check=True)
            old = root / "Group.cs"
            old.write_text("public class Example {}", encoding="utf-8")
            subprocess.run(["git", "add", old.name], cwd=root, check=True)
            (root / "Models").mkdir()
            old.rename(root / "Models" / "Example.cs")
            (root / ".gitignore").write_text("obj/\n", encoding="utf-8")
            (root / "obj").mkdir()
            (root / "obj" / "Generated.cs").write_text("", encoding="utf-8")
            result = subprocess.run(["dotnet", str(DLL), folder], cwd=ROOT, stdout=subprocess.PIPE)
            self.assertEqual(result.returncode, 1)
            self.assertEqual([item["path"] for item in json.loads(result.stdout)["files"]], ["Models/Example.cs"])

    def test_top_level_scope_and_review(self):
        """识别跨条件的独立类型和缺失的审核签名。 / Detect separate conditional types and incomplete sign-off."""
        files = {
            "src/Outer.cs": "internal class Outer { private class Inner {} }",
            "src/Two.cs": "#if A\ninternal enum Mode { A }\n#else\ninternal delegate void Done();\n#endif",
            "src/Signed.cs": "// 审核状态 / Review : [x] 人工复核已通过 (Human Review Passed)\n"
                             "// 审核时间 / Reviewed : 2026-02-30\ninternal class Signed {}",
        }
        result = self.inspect_sources(files, 1)
        self.assertNotIn("multiple-top-level-types", result["src/Outer.cs"]["issues"])
        self.assertIn("multiple-top-level-types", result["src/Two.cs"]["issues"])
        self.assertIn("missing-reviewer", result["src/Signed.cs"]["issues"])
        self.assertIn("invalid-review-date", result["src/Signed.cs"]["issues"])

    def test_contracts(self):
        """以公开契约作正例，防止合规成员被误报。 / Use public contracts as positive cases to detect false positives."""
        path = ROOT / "src/WinUI.DFUI.Communication.Abstractions"
        files = {p.relative_to(path).as_posix(): p.read_text(encoding="utf-8") for p in path.rglob("*.cs")
                 if not {"bin", "obj"}.intersection(p.relative_to(path).parts)}
        reports = self.inspect_sources(files, 0)
        self.assertEqual(set(reports), set(files))
        self.assertGreater(sum(item["declarations"] for item in reports.values()), 0)

    def test_workbench_optional_auth_docs(self):
        """登录参数与常规参数都要有说明。 / Require docs for both optional auth and unconditional parameters."""
        name = "src/WinUI.DFUI.Templates/templates/dfui-workbench/MainWindow.xaml.cs"
        source = (ROOT / name).read_text(encoding="utf-8")
        self.inspect_sources({name: source}, 0)
        for parameter in ("auth", "startup"):
            damaged = source.replace(f'<param name="{parameter}">', '<param name="wrong">')
            issues = self.inspect_sources({name: damaged}, 1)[name]["issues"]
            self.assertTrue(any(issue.endswith(":param:" + parameter) for issue in issues))

    def test_conditional_and_same_line(self):
        """按声明计数，包含隐式接口成员、条件代码和同一行的枚举值。 / Count implicit interface members, conditional code and same-line enum values."""
        text = """public interface I { void Read(); }
#if A && B
public enum State { Ok, Bad }
#else
public class Driver { protected void Stop() {} }
#endif
"""
        report = self.inspect_sources({"Driver.cs.in": text}, 1)["Driver.cs.in"]
        self.assertEqual((report["declarations"], report["incomplete"]), (7, 7))
        self.assertIn("header", report["issues"])

    def test_missing_tags(self):
        """同一声明的多个缺项只计一次。 / Multiple missing tags count once per declaration."""
        text = """/// <summary>Only English</summary>
public class Sample {
    /// <summary>读数。<para>Reading.</para></summary>
    public int Read(int index) => index;
}
"""
        report = self.inspect_sources({"Sample.cs": text}, 1)["Sample.cs"]
        self.assertEqual(report["incomplete"], 2)
        self.assertTrue({"2:summary", "4:param:index", "4:returns"} <= set(report["issues"]))

    def test_header_ends_at_code_or_the_close_of_the_comment(self):
        """允许较长的修改历史，拒绝从正文补齐文件头。 / Allow long histories but reject fields in the body."""
        xml = (PROJECT / "DocumentationAudit.csproj").read_text(encoding="utf-8")
        history = "    2026-12-29 记录 / Note\n" * 100
        self.inspect_sources({"DocumentationAudit.csproj": xml.replace("功能说明", history + "功能说明")}, 0)
        altered = xml.replace("审核状态 / Review", "Review").replace("<Project ", "<!-- 审核状态 / Review -->\n<Project ")
        script = Path(__file__).read_text(encoding="utf-8")
        long_script = script.replace("# 功能说明", "# 修改 / Edit\n" * 100 + "# 功能说明")
        self.inspect_sources({Path(__file__).name: long_script}, 0)
        fake = long_script.replace("审核状态 / Review", "Review") + "\n# 审核状态 / Review\n"
        results = self.inspect_sources({"DocumentationAudit.csproj": altered, Path(__file__).name: fake}, 1)
        for report in results.values():
            self.assertIn("审核状态 / Review", report["issues"])

    def test_language_prefix(self):
        """XML 文件不得照搬 C# 行注释。 / XML files must not copy C# line comments."""
        data = (PROJECT / "DocumentationAudit.csproj").read_text(encoding="utf-8")
        self.inspect_sources({"DocumentationAudit.csproj": data}, 0)
        bad = self.inspect_sources({"DocumentationAudit.csproj": data.replace("<!--", "//")}, 1)
        self.assertIn("comment-syntax", bad["DocumentationAudit.csproj"]["issues"])
