# C# 项目代码与注释强制规范 (Mandatory C# Coding & Commenting Standards)

在当前项目中创建或修改任何 `.cs` 文件时，**必须严格遵守**以下中英文双语注释规范，不得遗漏或简化。

---

## 一、文件头部注释规范 (File Header Standard)

1. **所有新建 `.cs` 文件顶部必须包含中英文双语文件头**。
2. **如果文件由 AI 创建或主导生成，必须补充 `[AI-Generated]` 扩展信息区块**；如果是人工创建的文件由 AI 修改，需在 `修改记录 / History` 中追加记录，并按需补充 AI 说明。

### 标准文件头模板（AI 创建/生成时必须完整输出）：
```csharp
// ============================================================================
// 文件名称 / File Name   : <FileName.cs>
// 项目/模块 / Module      : <ProjectOrModuleNamespace>
// 创建人员 / Author      : <AuthorName> (AI Assisted)
// 创建时间 / Created     : <YYYY-MM-DD>
// 修改记录 / History     : <YYYY-MM-DD> <AuthorName> 初始创建 / Initial creation
// 功能说明 / Description : <中文一句话说明该文件功能>
//                          <English one-line description of the file>
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : <Tool & Model Name, e.g., Codex CLI / GPT-5>
// 生成时间 / Generated   : <YYYY-MM-DD>
// 核心职责 / Core Duty   : <中文描述核心职责与上下文边界>
//                          <English description of core duty and context boundaries>
// 关键约束 / Constraints : <中文描述并发、事务、依赖或架构禁令>
//                          <English description of concurrency, transaction, dependency, or architectural constraints>
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
```

---

## 二、类、接口、属性与方法 XML 注释规范 (XML Documentation Standard)

1. **覆盖范围**：所有 `public` 和 `protected` 级别的类（`class`）、接口（`interface`）、结构体（`struct`）、记录（`record`）、枚举（`enum`）、属性（`property`）、字段（`field`）及方法（`method`）**必须**编写中英文双语 XML 文档注释（`///`）。
2. **排版格式**：
   - `<summary>` 和 `<remarks>` 必须使用 `<para>英文说明</para>` 分隔中文与英文，确保 IDE IntelliSense 悬浮窗换行美观。
   - `<typeparam>`、`<param>`、`<returns>`、`<exception>` 统一采用 `中文说明 / English description` 单行双语格式。
   - 枚举成员（`enum` members）采用单行双语摘要：`/// <summary>中文说明 / English description</summary>`。
   - 实现接口或重写基类的方法优先使用 `/// <inheritdoc />`；若该方法有额外的异常抛出或特定实现细节，必须补充 `<exception>` 或 `<remarks>` 双语说明。
3. **内容质量要求**：
   - **禁止废话注释**：严禁编写直接翻译代码字面意思的无效注释（例如：禁止写“获取或设置名称 / Gets or sets the name”）。
   - **聚焦意图与边界**：注释必须说明**业务规则、输入边界条件、线程安全性、性能/精度约束及异常触发原因**。
4. **代码行内 AI 备注**：
   - 对于 AI 编写的特殊算法、性能优化、防御性处理或临时绕过（Hack），必须在对应代码上方添加双语行内标记：
     ```csharp
     // [AI-Note] <中文原因说明>
     // [AI-Note] <English reason explanation>
     ```

---

## 三、标准输出示例 (Reference Template)

生成代码时请严格参照以下结构与排版：

```csharp
// ============================================================================
// 文件名称 / File Name   : OrderService.cs
// 项目/模块 / Module      : Sales.Orders
// 创建人员 / Author      : Developer (AI Assisted)
// 创建时间 / Created     : 2026-12-16
// 修改记录 / History     : 2026-12-16 Developer 初始创建 / Initial creation
// 功能说明 / Description : 处理订单创建、状态流转与库存扣减校验。
//                          Handles order creation, state transitions, and inventory deduction validation.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex CLI / GPT-5
// 生成时间 / Generated   : 2026-12-16
// 核心职责 / Core Duty   : 编排订单创建流程并保证库存预占的幂等性。
//                          Orchestrates order creation and ensures idempotency of inventory reservation.
// 关键约束 / Constraints : 依赖分布式锁保障并发安全；禁止在此层直接操作数据库上下文。
//                          Relies on distributed locks for concurrency; direct DbContext access is prohibited.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace Sales.Orders;

/// <summary>
/// 订单状态枚举，定义订单全生命周期流转节点。
/// <para>Enumeration of order statuses defining lifecycle transition nodes.</para>
/// </summary>
public enum OrderStatus
{
    /// <summary>待支付，已锁定库存 / Pending payment, inventory reserved</summary>
    Pending = 0,

    /// <summary>已支付，等待履约发货 / Paid, awaiting fulfillment</summary>
    Paid = 1
}

/// <summary>
/// 订单服务实现类，负责订单创建及库存预占业务编排。
/// <para>Order service implementation responsible for order creation and inventory reservation orchestration.</para>
/// </summary>
/// <remarks>
/// 设计意图：将库存校验前置以减少无效订单落库。<br/>
/// Design Intent: Pre-validates inventory to reduce invalid database writes.
/// </remarks>
public class OrderService
{
    /// <summary>
    /// 单笔订单允许的最大金额上限（单位：元），用于风控拦截。
    /// <para>Maximum allowed amount for a single order (in CNY) for risk control interception.</para>
    /// </summary>
    public decimal MaxSingleOrderAmount { get; set; } = 100_000m;

    /// <summary>
    /// 校验库存并创建待支付订单。
    /// <para>Validates inventory and creates a pending payment order.</para>
    /// </summary>
    /// <typeparam name="TResult">返回结果包装类型。 / Wrapper type of the returned result.</typeparam>
    /// <param name="orderId">全局唯一订单号（不可为空）。 / Globally unique order ID (cannot be null or empty).</param>
    /// <param name="amount">订单总金额（单位：元，须大于 0 且不超过风控上限）。 / Total order amount (in CNY, must be > 0 and within risk limit).</param>
    /// <returns>包含订单快照的执行结果。 / Execution result containing the order snapshot.</returns>
    /// <exception cref="ArgumentException">当 <paramref name="orderId"/> 为空或空白字符时抛出。 / Thrown when <paramref name="orderId"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="amount"/> 小于等于 0 或超出上限时抛出。 / Thrown when <paramref name="amount"/> is &lt;= 0 or exceeds the limit.</exception>
    public Task<TResult> CreateOrderAsync<TResult>(string orderId, decimal amount)
    {
        // [AI-Note] 显式截断小数位以匹配财务系统精度，勿改为四舍五入
        // [AI-Note] Explicitly truncate decimals to match financial system precision; do not round.
        throw new NotImplementedException();
    }
}
```

## 四、其他语言与工程文件

同一规则适用于仓库中维护的全部代码。按文件实际语法保留上面的双语字段、变更历史和审核框。原作者和创建日期先查版本历史，无法确认时明确标注未知。人工创建的文件保留署名，AI 后续修改写入历史。只有取得人工审核或单测记录后才可勾选对应项。

| 文件 | 文件头及行内说明 | 对外契约 |
| --- | --- | --- |
| Python | 用 `#`，保留解释器行和编码声明的位置 | 模块、类和函数使用文档字符串，按参数、返回值、异常和副作用说明 |
| PowerShell | 用 `#`，保留脚本执行要求 | 用基于注释的帮助说明用途、参数、输入输出和失败条件 |
| Shell、YAML | 用 `#`，Shell 的解释器行保持第一行 | 在函数、作业或复用步骤前注明输入、退出码、权限及产物 |
| Windows 批处理 | 用 `rem`，保留关闭回显的首条命令和原有编码约束 | 在入口和子例程前说明位置参数、环境、返回码和文件改动 |
| C | 文件头用块注释，接口采用 Doxygen | 说明指针所有权、空值、单位、缓冲区长度、线程与错误码 |
| XAML、MSBuild 及其他 XML | XML 声明在前，文件头和节点说明放在 XML 注释中，分隔线改用等号 | 说明资源键或绑定来源、属性覆盖顺序、目标执行条件和输出 |

双语说明必须能从实现、测试或设计契约核实。特殊算法、防御分支、性能取舍和临时兼容措施就近写两行 `[AI-Note]`，分别说明中文和英文原因。禁止将原始地址、授权值或凭据写入示例。严格 JSON 等不接受注释的格式采用同名旁注文档，不能破坏解析。生成文件从生成模板更新，第三方原件、签名文件和历史验收快照保留原始字节，在来源清单中说明用途与边界。

## 五、检查方式

在仓库根目录执行以下命令。检查工具使用当前 .NET SDK 自带的 Roslyn，检查 Git 工作区中现存的已跟踪文件和未被忽略的新增文件，跳过符号链接。

```sh
dotnet build tools/DocumentationAudit -c Release -warnaserror
dotnet tools/DocumentationAudit/bin/Release/net10.0/DocumentationAudit.dll . > documentation-audit.json
```

返回 0 表示未发现结构缺项，1 表示仍有缺项，2 表示读取 Git 清单失败。报告中 `declarations` 是检查的 C# 声明数量，`incomplete` 是存在缺项的声明数量。一个声明可有多项问题。文件头问题单独记录。

工具检查文件头、人工签名字段和 C# XML 注释格式，并检查 src 下的独立顶层类型是否分文件。条件编译按默认、全部启用和单个符号启用三种方式解析，不能穷举任意布尔组合。其他语言的语法、注释与业务含义是否一致、继承说明是否适用、异常与特殊分支是否遗漏，仍需对照源码和测试复核。报告不自动勾选审核状态。

## 文件组织与人工复核 / Source layout and review

生产项目按功能和命名空间组织目录。一个独立顶层类型对应一个同名 C# 文件。只服务于外部类型的私有实现可以嵌套。XAML 后置代码保留 `.xaml.cs`，同一类型按职责拆分时用 `类型名.职责.cs`。移动文件时保留现有公开类型全名。目录可以在既有命名空间下继续按功能分组。

Group sources by feature and namespace. Give each independent top-level type its own C# file. Keep private helpers nested when they belong to a single owner. Preserve XAML code-behind names, use `Type.Feature.cs` for partial types and retain the fully qualified names of public types.

文件拆分后逐项核对链接编译、嵌入示例、模板、条件编译和离线包清单。按原始路径和摘要重放的历史用例保留原有输入。当前源码的回归结果单独记录。

After a split, check linked sources, embedded examples, templates, build symbols and offline manifests. Preserve pinned inputs for historical replay. Record current regression results separately.

只有人工审核者可以确认人工复核通过。通过后在同一文件头记录审核人员和日期。单元测试有独立依据时再勾选。下例仅展示人工复核通过，替换占位符后使用。

Only the reviewer may mark human review complete. Record the reviewer and date in the same header. Check unit tests separately when supported by test evidence. Replace both placeholders in this example.

```csharp
// 审核状态 / Review      : [x] 人工复核已通过 (Human Review Passed)  [ ] 单元测试已通过 (Unit Tests Passed)
// 审核人员 / Reviewer    : <审核人>
// 审核时间 / Reviewed    : <YYYY-MM-DD>
```

变更代码逻辑时将旧审核信息移入修改记录，恢复待复核状态，并重新核对测试结果。仅拆分文件时，保留未改动类型的原审核记录。新文件单独复核，不复制原文件的签名。

When behavior changes, move prior approval to history, mark the file pending and recheck tests. Preserve existing sign-off on an unchanged type retained in place. Review extracted files separately without copying the original signature.

[源码旁注索引 / Source notes](source-notes/README.md) 按源文件路径列出严格 JSON 和需要保留原始字节的输入。核对固定输入时，先比对原件摘要，再阅读对应说明。检查工具只统计源码中的注释，旁注需单独核对。

The index uses repository-relative paths. Match pinned files by digest before consulting their notes. The source audit counts inline documentation only. Review external notes separately.
