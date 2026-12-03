# B1 控件实验室验收记录

日期：2026-12-04。结论：**控件实验室子项完成**。长稳基准、B2 与 2.0.0/main 交付继续执行。

## 源码与门禁

- 功能源码提交：`8390ff6dcf69b263b173f813b80b460db05b825e`，分支 `feature/capability-expansion`；后续仅文档/项目进度更新不改变验收源码。
- [GitHub Actions #266](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/47218741412)：`build-test-pack`、`test-native-arm64` 全部成功。
- x64 与 Windows 原生 ARM64：各534/534单测通过，0失败、0跳过。构建无警告、无错误，通过Public API检查；8个独立模板应用生成构建与真实NuGet消费者通过。
- ARM64最高可验证标准为原生CI执行、真实包消费及PE/哈希核验，不声明ARM64物理桌面验收。

## 实验室覆盖与交互

- 复用已有35个公开控件，归入24组；另列7个行为/服务辅助入口，没有新增替代控件。
- 真实NuGet消费者覆盖73个状态及3组组合检查，共76项通过：实际标记加载、任务/通知操作、搜索、主题/主题色、三个真实Demo角色/Access权限、离页释放与缓存重建。
- 73份实际显示的C#片段使用已声明的services/windowRoot上下文编译，0警告/0错误；XAML/C#复制均与显示内容逐字相同，反馈可见，测试后原剪贴板文本已还原。
- 普通Demo真实登录、导航入口、键盘搜索、滚动、分页、代码标签及窄窗口完成交互验证。窗口截图包含1186×793与680×793。
- 深色→首次进入设置→返回缓存实验室保持深色。修正设置页XAML初始化选择事件覆盖主题的问题，正常用户切换不受影响。
- 实际系统“夜空”高对比度及运行中125%缩放完成缓存页、选择器、预览与代码区验证；只读交互桌面探针确认高对比度开启/DPI96、125%时DPI120。
- 测试后恢复原100%缩放/DPI96、非高对比度；系统浅深色偏好和高对比度标志与测试前一致，自建进程/任务均0，隔离配置还原。

## 同源包与调试符号

- CI的7份`.nupkg`和5份`.snupkg`校验通过，版本均为`2.0.0-preview.82`；逐文件SHA256见 [校验清单](verification/control-lab-ci266-SHA256SUMS.txt)。
- 包内仓库提交指向`8390ff6`。5对程序/Portable PDB匹配，123份框架源码文档校验和匹配；Windows文本换行按实际检出形式校验。
- 13个ARM64 PE文件及原生执行报告中的哈希逐一对应；模板消费的包SHA512和运行时DLL与这次CI产物一致。
- 普通Demo使用独立包缓存从这次CI的4个包重新构建，关闭验收观察器；实际运行时DLL与包内DLL一致，程序/PDB匹配且89份Demo源码校验和一致。
- 该普通Demo再次通过登录、实验室分页操作、首次设置页往返、深色代码区交互；安装时349个文件与验收输出逐一比较SHA256。
- 框架保持AGPL-3.0-only，字体包保持原有Noto OFL许可文件；版本转正和API迁移属于后续B2。

## 虚拟机入口

Windows桌面 **WinUI DFUI Demo** 快捷方式已指向新版启动入口。打开后，侧栏选择“控件实验室”。

- 新版目录：`C:\Users\user\Apps\WinUI-DFUI\2.0.0-preview.82-8390ff6-desktop`。
- 固定入口：`C:\Users\user\Apps\WinUI-DFUI\StartDemo.cmd`。
- 旧版`2.0.0-preview.82-689e78d-desktop`保留；旧启动文件备份为`StartDemo.before-lab-8390ff6.cmd`。
- 采用已授权的文件复制更新，没有修改脚本执行策略或强制结束用户程序。

## 留档证据

任务工作目录`work/commercial-b-gallery/`保存原始截图、编译日志、TRX、真实包资产、交互回执与校验脚本。

| 证据ZIP | SHA256 |
| --- | --- |
| `evidence-verified-interaction-dev10.zip`（73片段/76检查/键盘与复制） | `992d32b82f7f1cb60b0a979b56b54af49be69a0ed2f48d742f52a1ccebc252a4` |
| `evidence-verified-system-dev12.zip`（主题修复/HC/DPI/全量单测） | `73de4a5ff24f1732de9145fb40edc001b858c9facb4bf48e24d3c8a664eef0f2` |
| `evidence-verified-gallery-final266.zip`（以上两包、最终CI产物、普通Demo入口与验证） | `1a58be3158a7b709f22878b41d0109f7783f1e35f1b725186ee8190564b5e38c` |

本子项关闭不代表阶段B或2.0.0目标完成。下一项为至少500次导航回收、10,000条通知过期清理及SQLite持续写入/保留期资源基准。
