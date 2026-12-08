# 长稳线程来源观测接续

日期：2026-12-09。状态：**新增观测、短负载和签出修正后的双架构CI已验证；新八小时诊断仍在运行，资源问题尚未关闭。**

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

## 正在运行的诊断

- 新八小时诊断：来源`86b63f0`的上述实际包/消费程序，独立目录`artifacts/communication-thread-observation-86b63f0-8h/`。UTC 2026-12-08 18:17:04启动，运行时长28800秒，预热3600秒，原资源判据不变。进程/退出/原始记录另存，原48799bf运行未重启或覆盖。当前不作长稳通过声明。
- 首轮[Windows CI48128429607](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48128429607)在x64实际SDK消费前失败，ARM64被跳过。新加入严格字节绑定的四份消费程序源码未声明固定LF，Windows签出转换导致与Git blob不同；错误日志保留。
- 修正仅给`tools/communication-package-consumer/*.cs`增加LF签出规则，保留严格字节校验。新增真实临时Git仓库与`core.autocrlf=true`克隆回归：四份消费源码保持Git原字节；未覆盖的控制文件确实转换CRLF并被同一验证器拒绝。包证据回归增加至39项，0失败。
- 修正源`1ce8d77`的[Windows CI48130204190](https://github.com/leng125172-code/WinUI_DFUI/actions/runs/48130204190)已completed/success：x64作业147704022616、原生ARM64作业147712972307均success，含实际SDK预览包消费、合同与Gallery模型/原生运行等检查。未请求最终Shipped API转正门禁。消费程序/运行时代码与已运行的86b63f0相同，新八小时诊断保持原来源和进程，不重启；本次核对运行约35分钟，尚无终态。

全部负载均为自主模拟器，不含HSL/SDK客户端、实际设备、WinUI交互或26小时授权验收。P0供应/ABI/授权门槛、完整协议适配、DFUI桥接和最终交付仍待完成。
