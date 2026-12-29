# 通讯模板实窗验收 / Communication template window checks

在已解锁的 Windows 11 x64 或原生 Windows ARM64 桌面上运行。需要 64 位 Python、Git、.NET 10、匹配的 Windows SDK 和 WinUI 构建工具。验收脚本拒绝会话 0、交叉构建、仿真进程、最小化或不在输入桌面的窗口。无交互桌面时保留失败日志，改用有桌面的同架构执行机，从同一提交重新生成全部输入。

Run on an unlocked Windows 11 x64 or native Windows ARM64 desktop with 64-bit Python, Git, .NET 10 and matching Windows SDK and WinUI build tools. Session zero, cross-builds, emulation and windows minimized or missing from the input desktop fail the check. If no interactive desktop is available, retain the failure log and regenerate the inputs from the same commit on a matching interactive machine.

## 接入 / Integration

在同一次 Windows 作业内，先按 `.github/workflows/windows.yml` 完成对应架构的本地包制作、模板矩阵和 `Verify-TemplateRuntime.py`。保留仓库下的 `artifacts/nuget`、`artifacts/communication-package-<arch>` 和 `artifacts/communication-gallery-package-<arch>` 原目录。下列 `$root` 沿用该次 `Verify-Templates.ps1` 的独立输出目录。仅执行本机一条命令，在复制报告或删除目录前执行。

In the same Windows job, follow `.github/workflows/windows.yml` through the native package, template matrix and `Verify-TemplateRuntime.py` steps. Keep the three original artifact directories above and use the isolated `$root` from `Verify-Templates.ps1`. Run only the matching command before exporting reports or removing inputs.

```powershell
# Windows 11 x64
python tools/Verify-TemplateWindows.py --root $root --platform x64
if ($LASTEXITCODE -ne 0) { throw 'Windows 11 x64 template startup failed.' }
```

```powershell
# 原生 ARM64 交互执行机 / Native ARM64 interactive runner
python tools/Verify-TemplateWindows.py --root $root --platform ARM64
if ($LASTEXITCODE -ne 0) { throw 'Native ARM64 template startup failed.' }
```

两个项目分别从模板包重新生成，在独立目录还原。只有带 `DfuiVerifyTemplateWindow=true` 的这次构建才链接观察器及两份带观察调用的代码副本。原始模板、XAML、通讯模块、登录及禁连设置均不修改。检查器在窗口激活前订阅根元素 Loaded，等待模板原有 StartAsync 和通讯主管 Ready，核对进程、窗口和程序集后由原宿主关闭窗口。桥接程序集只核对加载身份，不启用可观测性或设备连接。

Each project is generated again from the template package and restored in its own directory. Only this build with `DfuiVerifyTemplateWindow=true` links the observer and two instrumented source copies. The templates, XAML, communication module, authentication and disabled configuration remain unchanged. The observer attaches before activation, waits for the root Loaded event, the original StartAsync and supervisor readiness, then lets DFUI close the window after external process, window and assembly checks. The bridge assembly is loaded for identity only. Observability and device connections remain disabled.

保留 `$root/native-windows.json`、`$root/windows/*/events/*.json`、构建日志及相应包清单。两个窗口均需证明宿主停止、服务容器释放、主管结束、资源归还及退出码 0。保留此前的 `native-template.json` 作为无窗模块验收。测试不覆盖长稳、30 分钟交互、DPI 切换或现场验收。

Keep `$root/native-windows.json`, `$root/windows/*/events/*.json`, build logs and matching package manifests. Both windows must prove host shutdown, provider disposal, supervisor completion, resource release and exit code zero. Retain the preceding `native-template.json` as module-only evidence. This check covers neither the soak, the 30-minute interaction, DPI changes nor field validation.
