# 长稳线程来源观测接续

日期：2026-12-09。状态：**新增观测、短负载和签出修正后的双架构CI已验证；同源八小时自主软件模拟已正常结束并通过原资源门槛。**

历史`48799bf`八小时运行因稳定期进程线程中位数20→21未通过资源门槛，详见[原始复核](P1_EIGHT_HOUR_48799BF_REVIEW.md)。本批保持原报告、预热窗口及资源稳定判据；新增观测用于区分上下文，不替代进程线程数门槛。

## 记录内容与含义

每条资源JSONL增加`ThreadObservation`，同时保存原有`Resource.Threads`和逐设备的Owner/命令/采集快照：

| 观测 | 含义与边界 |
|---|---|
| ProcessThreads | 原进程OS线程数，与同条Resource.Threads相同 |
| PoolThreads / PoolPending / PoolCompleted | CLR线程池线程数、待执行及累计已完成工作项；不是会话专属线程 |
| Available / Minimum / Maximum Worker/Io Capacity | 线程池容量上下文；剩余容量不是正在执行线程数，不用相减来声称精确归属 |
| OwnedSessions / Scopes / Leases | 来自同条已序列化设备快照的当前所有权计数 |
| ActiveLifecycleCalls / ActiveAbortCalls | 生命周期/中断调用数，不是独立线程数或所有异步任务数 |
| PollingLoopsStarted / CommandLoopsStarted | 已创建启动的循环标志；停止后仍可保留历史值，不等于循环仍在执行 |
| PollingReadsActive | 采集读取状态，结合IO预算与释放信号核对 |
| ProbeTasksIncomplete / Succeeded / Faulted / Cancelled | 三个固定消费/命令任务的状态计数；未完成包含等待，不写成“正在执行” |
| SupervisorCompleted / ResourcesReleased | 顶层运行时完成/释放任务是否成功完成；没有虚构逐设备Task完成信息 |

这些读取不是进程全局原子快照，报告明确标记`NON_ATOMIC_CONTEXT_NOT_OS_THREAD_ATTRIBUTION`。不同计数之间的变化只能提供调查线索，不能仅凭差值断言历史多出的一个线程来自哪里。既有PublicAPI没有增加或修改。

## 实际验证

最终源码`86b63f007bc27e25dcaead43584692b3d944c05d`从四个真实SDK预览nupkg/symbol包严格构建并由独立Console消费；408项通讯合同0失败/跳过，38项包/证据拒绝测试通过。源码严格构建0警告/错误。消费程序的四份C#输入现在单独绑定已提交字节、逐文件摘要及聚合指纹，并在验证结束再次核对，避免只固定库源码而遗漏探针变化。

实际Linux x64短负载运行30.0185459秒，停止17.3429ms，20轮双Host生命周期完成。所有会话/Scope/Lease/生命周期调用归零，三个探针任务均成功完成，Supervisor完成与ResourcesReleased均true。观察到进程线程23～35、线程池12～25；这些是启动阶段短观测，不能解释或豁免旧八小时失败。

实际运行的结束快照仍有CLR线程池线程存在，同时应用所有权与任务均完成，这也说明“进程仍有线程”和“会话任务未释放”需要分别记录。短测不取得八小时资格。将实际结束快照改成1个任务未完成/2个成功的负例已被验证器拒绝，原报告未修改。

最终实际包报告保存在`artifacts/communication-thread-observation-final/report.json`；其消费程序源指纹为`21b3a5c07e26fe2d418fcde012242f781df657d7dbac70dd2d5bafe49eef7896`。中断前已完成的`06675b8`首轮结果另行保留；命名修正后的最终结果属于`86b63f0`，没有重复冒称同一份产物。

## 八小时诊断终态

来源`86b63f0`的实际预览包/独立消费程序在`artifacts/communication-thread-observation-86b63f0-8h/`中正常自行结束：UTC 2026-12-08 18:17:04至2026-12-09 02:17:05，实际运行28800.0060965秒，退出码0、未强制终止。28800条命令全部确认；20×100点累计接受572596800个模拟样本，停止53.2099ms、流量排空92.6978ms、Host拆除159.0857ms，最终IO、命令容量、会话、Scope、Lease、订阅和缓冲均归零。

独立验证重新读取959条资源记录与全部回执，核对原包/消费程序摘要、UTC时长、预热后首尾窗口、半小时WorkingSet中位数、采样间隔、线程/句柄和线程上下文释放。稳定期WorkingSet中位数78413824→33036288（-57.87%），进程线程20→20，句柄117→117，最长严格递增RSS序列2档，最大采样间隔30.112秒；五项原资源门均通过，原报告`EightHourResourceQualification=PASS`得到重算确认。结束后3个探针任务成功，OwnedSession/Scope/Lease均为0，Supervisor完成且ResourcesReleased=true。独立收据为`independent-final-verification.json`，原报告SHA256为`7c0f41ed93fd03816d43401291fa59880dd0a1a44e768637889b9d7789f1b784`。

历史`48799bf`失败报告与判据保持不变；新运行没有改写旧证据。当前HEAD相对`86b63f0`在`src`、消费程序与测试路径没有变化，因此该结果适用于这批自主通讯运行时代码，但仍仅是Linux x64纯软件模拟的八小时资源资格，不包含HSL/SDK客户端、实际设备、TLS、WinUI交互、Windows长稳或合法授权26小时验收。

首轮[Windows CI48128429607](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48128429607)因消费程序源码签出换行不匹配而失败，ARM64被跳过；错误记录保留。修正仅固定`tools/communication-package-consumer/*.cs`为LF并保留严格字节校验，39项证据回归通过。修正源`1ce8d77`的[Windows CI48130204190](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48130204190)已在x64/原生ARM64 completed/success，含实际预览包消费、合同与Gallery模型/原生运行检查；未请求最终Shipped API转正。

P1八小时自主模拟资源子门现有通过证据，但P1正式API/版本/生产包整体仍未验收。P0供应/ABI/授权门槛、完整协议适配、DFUI桥接、真实Win11交互、现场/授权长稳和最终交付继续开放。
