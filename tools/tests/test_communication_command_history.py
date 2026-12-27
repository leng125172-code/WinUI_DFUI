# ============================================================================
# 文件名称 / File Name   : test_communication_command_history.py
# 项目/模块 / Module      : tools/tests
# 创建人员 / Author      : Codex (AI Assisted)
# 创建时间 / Created     : 2026-12-28
# 修改记录 / History     : 2026-12-28 Codex 初始创建 / Initial creation
# 功能说明 / Description : 用合成数据核对轮转命令回执、逐台计数和结束报告。
#                          Reconcile synthetic round-robin command receipts, device counters and terminal reports.
# ----------------------------------------------------------------------------
# [AI-Generated]
# 生成工具 / AI Tool     : Codex / GPT-6
# 生成时间 / Generated   : 2026-12-28
# 核心职责 / Core Duty   : 识别重复操作、错投设备、计数回落和伪造的结束记录，允许采样时差。
#                          Detect duplicate operations, misrouting, counter regressions and altered final records while allowing sampling skew.
# 关键约束 / Constraints : 仅在临时目录写合成输入，诊断结果不能改写原报告或代替长稳验收。
#                          Use synthetic inputs in temporary storage only. Diagnostics cannot rewrite or qualify a run.
# 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
# ============================================================================
"""离线核对模拟命令的完整历史。 / Check simulated command histories offline."""

import hashlib
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
from uuid import UUID


_SPEC = importlib.util.spec_from_file_location(
    "communication_command_history", Path(__file__).resolve().parents[1] / "Analyze-CommunicationCommandHistory.py")
_HISTORY = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(_HISTORY)
_DEVICES = tuple(f"load-{index}" for index in range(20))
_AGGREGATES = ("CommandsAccepted", "CommandsAcknowledged", "Receipts")
_COUNTERS = ("Accepted", "Completed", "RememberedOperations", "Rejected", "Outstanding")


def _commands(accepted, pending=0):
    """构造守恒的设备命令计数。 / Construct balanced command counters for one device."""
    return dict(Accepted=accepted, Completed=accepted - pending, RememberedOperations=accepted,
                Rejected=0, Outstanding=pending)


def _resource(second, count, pending=None):
    """按轮转次序分配已接收命令，可指定一台仍在等待确认的设备。 / Distribute accepted commands and optionally leave one pending."""
    rounds, extra = divmod(count, len(_DEVICES))
    devices = [dict(DeviceId=name, Commands=_commands(rounds + int(i < extra), int(i == pending)))
               for i, name in enumerate(_DEVICES)]
    complete = count - int(pending is not None)
    return dict(Resource=dict(Seconds=second), Devices=devices, CommandsAccepted=count,
                CommandsAcknowledged=complete, Receipts=complete)


def _records(count=21):
    """生成可复现的 UUIDv4 和恰好覆盖最后一条回执的结束快照。 / Build repeatable UUIDv4 inputs and an inclusive final timestamp."""
    commands = [dict(OperationId=str(UUID(int=(0xABCDEF << 96) + index, version=4)),
                     DeviceId=_DEVICES[index % len(_DEVICES)], Stage="Acknowledged", Seconds=index + 1.0)
                for index in range(count)]
    resources = [_resource(0, 0), _resource(max(1, count), count)]
    report = dict(Mode="software_simulation_only_no_vendor_or_field", Result="FAIL", Devices=20,
                  AcceptedCommands=count, AcknowledgedCommands=count, CommandReceipts=count,
                  ResourceRows=len(resources))
    return commands, resources, report


class CommunicationCommandHistoryTests(unittest.TestCase):
    """独立核对命令、资源和报告三份记录。 / Reconcile the receipt, resource and report files independently."""

    def setUp(self):
        """每项测试使用专属目录，并在退出后删除。 / Allocate a private temporary directory and remove it on cleanup."""
        directory = tempfile.TemporaryDirectory(prefix="dfui-command-history-")
        self.addCleanup(directory.cleanup)
        self.path = Path(directory.name)

    def _summarize(self, commands, resources, report):
        """仅写入本次合成输入，返回诊断结果并保留解析异常。 / Write only the synthetic case and propagate parser errors."""
        for name, rows in (("command-receipts.jsonl", commands), ("resources.jsonl", resources)):
            (self.path / name).write_bytes(b"".join(json.dumps(row).encode("utf-8") + b"\n" for row in rows))
        (self.path / "report.json").write_bytes(json.dumps(report).encode("utf-8"))
        return _HISTORY.summarize(self.path)

    def test_intermediate_skew_preserves_failure_and_final_routing(self):
        """设备快照和全局计数取自不同时刻。末行一致也不能把失败改判为通过。
        Device and global samples may be taken at different instants. Final agreement cannot turn failure into success.
        """
        commands, resources, report = _records()
        # [AI-Note] 先取到第 4 台设备的在途命令，随后它已完成。全局计数领先设备快照也允许。
        # [AI-Note] The fourth device completed its pending command after sampling. Later global counters may also be ahead.
        first = _resource(4.0, 4, pending=3)
        first.update(CommandsAcknowledged=4, Receipts=4)
        later = _resource(14.0, 13)
        later.update(CommandsAccepted=14, CommandsAcknowledged=14, Receipts=14)
        resources[1:1] = [first, later]
        report["ResourceRows"] = 4
        result = self._summarize(commands, resources, report)
        self.assertEqual(result["kind"], "diagnostic_only_not_qualification")
        self.assertEqual(result["terminalResult"], "FAIL")
        self.assertEqual(result["commandReceipts"], 21)
        self.assertEqual(result["resourceRows"], 4)
        self.assertEqual(result["perDevice"], {name: 2 if name == "load-0" else 1 for name in _DEVICES})
        self.assertEqual((self.path / "report.json").read_bytes(), json.dumps(report).encode("utf-8"))

    def test_single_receipt_includes_idle_devices_and_keeps_diagnostic_scope(self):
        """单条回执有效，未轮到的设备仍须显示零次。 / Include all idle devices even when only one command was issued."""
        commands, resources, report = _records(1)
        report["Result"] = "PASS"
        result = self._summarize(commands, resources, report)
        self.assertEqual(result["kind"], "diagnostic_only_not_qualification")
        self.assertEqual(result["terminalResult"], "PASS")
        self.assertEqual(result["perDevice"], {name: int(name == "load-0") for name in _DEVICES})
        self.assertEqual((result["commandReceipts"], result["resourceRows"]), (1, 2))

    def test_hashes_cover_original_bytes_and_preserve_resource_verdict(self):
        """换行和空格必须进入原始摘要，资源验收失败仍须保留。 / Hash original whitespace and preserve a failed resource verdict."""
        commands, resources, report = _records()
        report.update(Result="PASS", EightHourResourceQualification="FAIL_OR_REQUIRES_REVIEW")
        baseline = self._summarize(commands, resources, report)
        raw = {}
        for name in ("command-receipts.jsonl", "resources.jsonl", "report.json"):
            path = self.path / name
            raw[name] = b"  " + path.read_bytes().replace(b"\n", b"\r\n")
            path.write_bytes(raw[name])
        result = _HISTORY.summarize(self.path)
        self.assertEqual(result["terminalResult"], "PASS")
        self.assertEqual(result["resourceQualification"], "FAIL_OR_REQUIRES_REVIEW")
        self.assertEqual(result["kind"], "diagnostic_only_not_qualification")
        self.assertEqual(result["inputsSha256"], {name: hashlib.sha256(data).hexdigest() for name, data in raw.items()})
        for name, data in raw.items():
            self.assertNotEqual(result["inputsSha256"][name], baseline["inputsSha256"][name])
            self.assertEqual((self.path / name).read_bytes(), data)

    def test_reject_shadowed_json_fields(self):
        """即使最后一个同名字段合法，也不能覆盖先前的错误值。 / Reject conflicting duplicate fields even when the final value looks valid."""
        for name, key, shadow in (("command-receipts.jsonl", "Stage", "Sent"),
                                  ("resources.jsonl", "Rejected", 1), ("report.json", "Result", "PASS")):
            self._summarize(*_records())
            path = self.path / name
            field = json.dumps(key).encode("utf-8") + b": "
            original = path.read_bytes()
            self.assertIn(field, original)
            path.write_bytes(original.replace(field, field + json.dumps(shadow).encode("utf-8") + b", " + field, 1))
            with self.subTest(name=name, key=key), self.assertRaises(ValueError):
                _HISTORY.summarize(self.path)

    def test_reject_empty_history_and_single_resource_row(self):
        """即使总数相符，也要拒绝空回执和缺少起始快照的记录。 / Reject empty receipts or a lone final snapshot despite matching totals."""
        with self.assertRaises(ValueError):
            self._summarize(*_records(0))
        commands, resources, report = _records()
        with self.assertRaises(ValueError):
            self._summarize(commands, resources[-1:], {**report, "ResourceRows": 1})

    def test_reject_replayed_or_noncanonical_operation_ids(self):
        """跨轮次复用、错误版本和非规范 UUID 均须拒绝。 / Reject cross-round replay, wrong versions and noncanonical UUIDs."""
        commands, resources, report = _records()
        original = commands[-1]["OperationId"]
        for value in (commands[0]["OperationId"], original.upper(), original.replace("-", ""), "{" + original + "}",
                      str(UUID(original, version=1)), "invalid", None, False, 1):
            with self.subTest(value=value), self.assertRaises(ValueError):
                commands[-1]["OperationId"] = value
                self._summarize(commands, resources, report)

    def test_reject_wrong_stage_and_permuted_receipt_routes(self):
        """交换两个目的设备不影响逐台总数，但破坏轮转顺序。 / Swapping two destinations preserves device totals but breaks routing order."""
        for key, value in (("Stage", "acknowledged"), ("Stage", "Sent"), ("Stage", 1),
                           ("DeviceId", "load-20"), ("DeviceId", "LOAD-0"), ("DeviceId", "load-00")):
            commands, resources, report = _records()
            commands[-1][key] = value
            with self.subTest(key=key, value=value), self.assertRaises(ValueError):
                self._summarize(commands, resources, report)
        commands, resources, report = _records()
        commands[19]["DeviceId"], commands[20]["DeviceId"] = commands[20]["DeviceId"], commands[19]["DeviceId"]
        with self.assertRaises(ValueError):
            self._summarize(commands, resources, report)

    def test_reject_misallocated_final_counts_with_identical_totals(self):
        """将一条已完成命令记到另一设备，保留全部全局总量及逐台守恒。 / Shift a completed command without changing totals or local balance."""
        commands, resources, report = _records()
        devices = resources[-1]["Devices"]
        devices[0]["Commands"] = _commands(1)
        devices[1]["Commands"] = _commands(2)
        self.assertEqual(sum(item["Commands"]["Completed"] for item in devices), len(commands))
        with self.assertRaises(ValueError):
            self._summarize(commands, resources, report)

    def test_reject_invalid_receipt_and_resource_times(self):
        """两条时间轴必须各自递增，最后一张快照必须覆盖所有回执。 / Require strictly increasing clocks and final coverage of all receipts."""
        invalid = (None, False, True, -1, "1", float("nan"), float("inf"))
        for value in (*invalid, 0, 2, 3):
            commands, resources, report = _records()
            commands[0]["Seconds"] = value
            with self.subTest(receipt=value), self.assertRaises(ValueError):
                self._summarize(commands, resources, report)
        for value in (*invalid, 21, 22):
            commands, resources, report = _records()
            resources[0]["Resource"]["Seconds"] = value
            with self.subTest(resource=value), self.assertRaises(ValueError):
                self._summarize(commands, resources, report)
        commands, resources, report = _records()
        commands[-1]["Seconds"] = 21.001
        with self.assertRaises(ValueError):
            self._summarize(commands, resources, report)

    def test_reject_oversized_integer_timestamps_as_value_errors(self):
        """整数超出上限或浮点转换范围时都应报告输入错误。 / Reject integer times beyond the limit or float range as invalid input."""
        for seconds in (2**63, 10**400):
            for receipt in (False, True):
                commands, resources, report = _records()
                # [AI-Note] 末行与可选的末条回执仍保持时序，排除仅因时间倒退或未覆盖而失败。
                # [AI-Note] Keep the final resource and optional receipt ordered so neither reversal nor missing coverage explains rejection.
                resources[-1]["Resource"]["Seconds"] = seconds
                if receipt:
                    commands[-1]["Seconds"] = seconds
                with self.subTest(seconds=seconds, receipt=receipt), self.assertRaises(ValueError):
                    self._summarize(commands, resources, report)

    def test_reject_missing_duplicate_or_reordered_devices_on_any_row(self):
        """起始快照和末行都要按数字顺序列齐二十台设备。 / Require all twenty devices in numeric order on both snapshots."""
        for index in (0, 1):
            for change in ("missing", "extra", "duplicate", "reverse", "misnamed"):
                commands, resources, report = _records()
                devices = resources[index]["Devices"]
                if change == "missing":
                    devices.pop()
                elif change == "extra":
                    devices.append(dict(DeviceId="load-20", Commands=_commands(0)))
                elif change == "duplicate":
                    devices[2]["DeviceId"] = devices[1]["DeviceId"]
                elif change == "reverse":
                    devices.reverse()
                else:
                    devices[-1]["DeviceId"] = "load-019"
                with self.subTest(index=index, change=change), self.assertRaises(ValueError):
                    self._summarize(commands, resources, report)

    def test_reject_unbalanced_device_history_and_undrained_tail(self):
        """拒绝丢失去重记录、未对账命令、拒绝计数及收尾时遗留的在途命令。
        Reject missing remembered operations, unbalanced commands, rejections and outstanding work at the end.
        """
        for field in _COUNTERS:
            commands, resources, report = _records()
            middle = _resource(4, 4)
            middle["Devices"][0]["Commands"][field] += 1
            with self.subTest(field=field), self.assertRaises(ValueError):
                self._summarize(commands, [resources[0], middle, resources[1]], {**report, "ResourceRows": 3})
        commands, resources, report = _records()
        resources[-1]["Devices"][0]["Commands"] = _commands(2, pending=1)
        with self.assertRaises(ValueError):
            self._summarize(commands, resources, report)

    def test_reject_counter_rollbacks_before_a_valid_final_snapshot(self):
        """即使末行恢复正确，也不能掩盖中途全局或单台累计值回落。 / A valid final row must not conceal earlier counter regressions."""
        for key in (*_AGGREGATES, "Accepted", "Completed"):
            commands, resources, report = _records()
            first = _resource(4, 4, pending=3)
            later = _resource(10, 10)
            if key == "Accepted":
                later["Devices"][3]["Commands"] = _commands(0)
            elif key == "Completed":
                later["Devices"][0]["Commands"] = _commands(1, pending=1)
            else:
                later[key] = first[key] - 1
            with self.subTest(key=key), self.assertRaises(ValueError):
                self._summarize(commands, [resources[0], first, later, resources[1]], {**report, "ResourceRows": 4})

    def test_reject_invalid_counter_types_even_when_numerically_equal(self):
        """拒绝布尔、浮点、字符串和负值，尤其不能将 False 当作合法的零。 / Reject booleans, floats, strings and negative counts even when False equals zero."""
        for key in (*_AGGREGATES, *_COUNTERS):
            for value in (False, 0.0, "0", -1, None):
                commands, resources, report = _records()
                target = resources[0] if key in _AGGREGATES else resources[0]["Devices"][0]["Commands"]
                target[key] = value
                with self.subTest(key=key, value=value), self.assertRaises(ValueError):
                    self._summarize(commands, resources, report)

    def test_reject_terminal_aggregate_and_report_drift(self):
        """逐项核对结束计数、资源行数、设备数及模拟范围。 / Check each terminal counter, resource row count, device count and simulation mode."""
        for key in _AGGREGATES:
            commands, resources, report = _records()
            resources[-1][key] -= 1
            with self.subTest(aggregate=key), self.assertRaises(ValueError):
                self._summarize(commands, resources, report)
        commands, resources, report = _records()
        for key in ("Devices", "AcceptedCommands", "AcknowledgedCommands", "CommandReceipts", "ResourceRows"):
            for value in (report[key] + 1, float(report[key])):
                with self.subTest(report=key, value=value), self.assertRaises(ValueError):
                    self._summarize(commands, resources, {**report, key: value})
        for key, value in (("Mode", "software_simulation_only"), ("Result", "UNKNOWN"), ("Result", None)):
            with self.subTest(report=key, value=value), self.assertRaises(ValueError):
                self._summarize(commands, resources, {**report, key: value})
