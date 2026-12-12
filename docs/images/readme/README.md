# README 实窗截图

这里按来源记录 README 使用的 Windows x64 Gallery / Demo 实窗画面：2.1.0 阶段、早期独立功能批次、2.2.0 本地候选包的基础桌面观察，以及更早的 Demo 消费者验证。各组不能互相替代。设备、工位、指标和操作员是演示数据。图片没有重新绘制，也不能作为真实设备接入或当前 2.2.0 发布验收的证据。

## 2.1.0 Gallery 与 Demo

以下图片用于展示 2.1.0 阶段 UI；来源与验收边界见 [Gallery 与双模板最终验收](../../GALLERY_STAGE4_ACCEPTANCE.md)。

| 文件 | 画面来源 |
| --- | --- |
| `gallery-home.png` | 阶段 4 最终安装版 Gallery 首页 |
| `gallery-templates.png` | 阶段 4 Gallery 双模板页 |
| `gallery-gauge.png` | 阶段 2 Gallery 环形仪表与代码区 |
| `gallery-table.png` | 阶段 2 Gallery 数据表格 |
| `demo-overview.png` | 阶段 4 Demo 深色总览 |
| `demo-settings.png` | 阶段 2 Demo 重启后的深色设置页 |
| `demo-secondary.png` | 阶段 4 候选验收包中的独立设备看板窗口；原件 SHA256 `9f8b8dc4adbfa880a8c2fbb2407e45adeb36c2c67cf682e050396454ae4ba985` |

`demo-secondary.png` 原件来自本机 `work/gallery-and-templates/stage4/evidence-stage4-candidate.zip` 内同名文件；归档 SHA256 `95a176b1d4a630d5de9c4d74481df1f54519a1b6882412dba5e2bad982ab0616`。看板显示演示宿主心跳，不是设备遥测或通讯验收。

## 2.1.0 Gallery 交互与系统矩阵补充画面

以下五张图片直接复制自阶段 1 已接受的 Win11 x64 原始截图、交互回执或系统矩阵证据包，未重新绘制。阶段 4 验收记录确认相关四库实现相对阶段 1 没有改变。图片展示当时的 Gallery 演示输入、任务和系统主题，不是 2.2.0 正式发布或设备现场的验收。

| 文件 | 实际画面 | 原件 SHA256 | 来源 |
| --- | --- | --- | --- |
| `gallery-numpad.png` | `IndustrialNumPad` 确认 42.5 后的触屏输入 | `931ed868a0379bf521fa1b821ff41caee0d1cb9d86bd303e5b4594f221898cb8` | 阶段 1 系统矩阵 `numpad-proof/numpad-confirmed.png` |
| `gallery-gauge-level-warning.png` | `IndustrialRadialGauge` 液位模式预警 | `b3fe406f383106a429e6f78c571f0812943fd8e6c71578af1992e0d3825621dd` | 阶段 1 交互回执 `live-properties/gauge-warning.png` |
| `gallery-gauge-high-contrast.png` | 夜空高对比度下的 `IndustrialRadialGauge` | `eede2d72f1920c8c58d9ed03fc6bcbb70abc17c5e0c4dc1ab50e66e284b890ac` | [系统矩阵证据包](../../GALLERY_STAGE1_ACCEPTANCE.md) `hc-gauge.png`；包 SHA256 `6967470d06c805d83d0c51b78269e149bfac0ad036a300885b525cd4c9d597d4` |
| `gallery-feedback-dark.png` | 深色 `NativeFeedback` 的进度和信息栏 | `436e7c9c428825e734fee710612c6331699dbef7a7f091ce64d76b63f3b03601` | 同一系统矩阵证据包 `dark-feedback.png` |
| `gallery-task-panel.png` | `IndustrialTaskPanel` 跨页后完成的后台任务 | `d50db716fd9f0f1998f8520c24d4c7d19e5fe46f020fc038e7c26262bff840a4` | 阶段 1 最终回执 `proof/desktop/task-cross-page-completed.png` |
| `gallery-notification-dark.png` | 深色 `IndustrialNotificationCenter` 中已显示的窗口通知 | `884a4e771e13e8428bac617bef61025296bc506adb31fb1f8ecc952c85ae5112` | 阶段 1 已接受证据包 `raw-proof.zip` 内 `desktop/notifications-dark-shown.png` |
| `gallery-reauth.png` | `IDfuiReAuthService` 就地二次复核弹窗 | `2a47de540a8b628c83c764b59bd9ba1bb1ee98794159fa3b8ce138a1920fdfc3` | 同一阶段 1 证据包内 `desktop/reauth-dialog-first.png` |

阶段 1 已接受证据包位于本机 `work/gallery-and-templates/stage1-final/evidence-stage1-accepted.zip`，归档 SHA256 `2118783c463b17e3f846564700ec27cdfeec4b5d21df52d9dda28833d4f8220a`。这些截图只包含公开 UI 和演示数据；没有上传 QA 账号记录、原始验收归档或厂商通讯代码。

## 早期独立 Gallery 功能批次

以下四张来自 2.1.0 之前的独立受控批次，说明当时的视觉与交互状态，不作为 2.1.0 或 2.2.0 整体验收的新证据。

| 文件 | 画面 | 原件 SHA256 | 来源与边界 |
| --- | --- | --- | --- |
| `gallery-table-error.png` | `IndustrialDataTable` 错误预览与重试入口 | `74d795377cf076ef8822406bf7f30a0ed5f995d01e5747add3d8c0ae99a39648` | `work/gallery-and-templates/table/evidence-verified-table.zip` 内 `desktop/table-error-settled.png`；归档 SHA256 `d5f53094cd59302e33fe2bb4d5c052b0b99ee7c7efcd22ec4b29534304fe168e` |
| `gallery-dialog-input.png` | `IDfuiDialogService` 窗口内文本输入弹窗 | `8be40fbd2a7960d30d4e15158173d2713aa624d2c698564de78207abaa2f7552` | `work/gallery-and-templates/operations/evidence-verified-operations.zip` 中的 `proof.zip` 内 `desktop/ops-text-modal.png`；归档 SHA256 `cc93ff84c9f6eb73c2800b6a68cc72303ad3827bebda04f010dab082a0457392`，验证结果为 `PASS_BOUNDED_BATCH` |
| `gallery-config-written.png` | Gallery 演示采集周期保存并读回 | `5373c40bf9016c37fe3d6889104e81301c45c97a5142a751136e0a14357f247b` | `work/gallery-and-templates/services/evidence-verified-services.zip` 内 `desktop/options-written.png`；归档 SHA256 `b91651841660d0a63ce3b9cb7e951eccd6f6aba5319bd29fadbed9d4cebbbc69`，独立验证 `PASS`，范围为服务示例候选 |
| `gallery-sqlite-audit.png` | Gallery 示例 SQLite 审计完整性结果 | `64dc191c3b772c5e3b61c460c1f3bba76f18d62c7a1ffcbc2d53d657b1ae59ae` | 同一服务示例候选归档内 `desktop/v3-audit-result.png`；与配置图共享上述归档和验收边界 |

## 2.2.0 本地候选包 Gallery 画面

下列三张图片另取自 Win11 x64 的 `artifacts/win11-ui-ssh-probe/gallery-readme-sweep-3`。对应本地 `gallery-desktop.json` 记录 `PASS_BASIC`、96 DPI、Gallery 无登录启动、真实搜索和示例代码复制；这是基础桌面观察，不是正式发布、完整 30 分钟交互或通讯协议验收。原始检查记录留在本地未上传。

| 文件 | Gallery 画面 | 原件 SHA256 |
| --- | --- | --- |
| `gallery-tabs-candidate.png` | 浅色 `NativeTabNavigation` 标签与代码区 | `cba2f250b2fa74fc332240123d8f81ea4a0c527fd847fa7a0107d35580229b68` |
| `gallery-feedback-candidate.png` | 深色 `NativeFeedback` 信息栏、进度与属性 | `7f6ba30ebfa7c318429df95927153b092a0021c95f5f0f5436a150da2dadc627` |
| `gallery-access-candidate.png` | 深色 `Access` 演示角色、权限与禁用按钮 | `d19fc9180e07846a8c376157e0ff099822edbc93acdd9c083c8644c1225ef3d9` |

三张图片只含公开 Gallery 的演示状态；其中角色不代表真实身份源或生产授权。

## 历史 Demo 实窗交互画面

以下五张原图复制自本地 `artifacts/demo-acceptance/` 的 2026-11-30 Windows x64 `Verify-Demo.ps1` 验证输出，没有裁切或重绘。原始 `run.ps1` 指向 `WinUI_DFUI-v1-consumer` 的 `demo-x64` 独立消费者；`verification.json` 记录 96 DPI、20 项检查、`error: null`，其中包括失败重试、650 px 窄窗、深色主题与全局强调色。该输出未记录可核对的应用提交或包版本，因此这里只用于展示当时的界面与交互，不计作 2.1.0 或 2.2.0 的新增验收。设备、工位和身份是演示数据。

| README 文件 | 原始文件 | SHA256 | 展示内容 |
| --- | --- | --- | --- |
| `demo-startup.png` | `01-loading.png` | `da4d8fb6746e9f1b5b94f2001135455b68d48513048f1a6d9d745b55e6cd6c0d` | 宿主启动任务进度 |
| `demo-narrow.png` | `07-narrow.png` | `199124b464974cf3dadecc20948ec897f06b12bd350724ffe0b3576ba1f18ea0` | 650 px 窄窗和紧凑侧栏 |
| `demo-cyan.png` | `15-dark-cyan-accent.png` | `66315d48d4b679232147d33a4ec39bf6bbdff4ee86050be2529b02517438130d` | 深色主题与青色强调色 |
| `demo-rail-expanded.png` | `09-rail-expanded.png` | `f6ed5e36e80c291d3f633527cd70975af9e4ec756cb2931b4bc3db0a7191c019` | 展开的工作区导航侧栏 |
| `demo-stations.png` | `14-dark-stations.png` | `5c5de922faae0a7f2a0a97871fea8ec31b37b1e5a99c80f4a6c37999278fb78e` | `IHost` 心跳与演示工位状态 |
