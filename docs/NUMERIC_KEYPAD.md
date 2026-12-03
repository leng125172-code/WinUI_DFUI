# 数字小键盘

`IndustrialNumPad` 是可继承、可换模板的工控数值草稿编辑器，复用现有原生 Button、主题资源与 `NumberBox`，不替换原生输入框。当前仍为未发布的 `2.0.0-preview.82` 开发候选，API 保持 Unshipped。

## 嵌入编辑

```xml
<controls:IndustrialNumPad
    Value="{Binding SetPoint, Mode=TwoWay}"
    Minimum="-100" Maximum="100"
    AllowDecimal="True" AllowNegative="True"
    ValueCommitted="OnValueCommitted" />
```

`DisplayText` 是当前草稿，`Value` 是已确认的值。数字、正负切换、退格和清空只修改草稿。空草稿、仅负号、末尾小数点、超出范围及不可表示的数值均禁用确认，不静默钳制。允许暂时超出范围的前缀，例如在 `[100, 200]` 中逐键输入 `125`。整数模式禁止小数键，并拒绝已有的非整数草稿；禁止负数同样会重新校验已有草稿。

`TryConfirm()` 在已加载且启用、输入完整并符合当前策略时提交。一次草稿修订只接受一次确认；修改后才能再次提交。`ValueCommitted` 的不可变参数包含本次接受的 `double` 值。递归确认会被拒绝。提交前的展示绑定回调若禁用控件或改变策略，会中止本次写入；一旦写入 `Value`，就是提交点，之后订阅者修改策略不会将已发布的提交伪装成失败。事件订阅者抛出异常会向调用者传播，但不会锁住后续编辑会话。

`Cancel()` 恢复最近已确认值并发出 `Cancelled`；`Reset()` 恢复草稿而不发取消事件。外部改变 `Value`、更换区域格式或卸载控件会重置草稿。非法范围或区域名称禁用确认。

## 关联原生 NumberBox

```csharp
private Flyout? _numericEditor;

private void OpenNumericEditor(object sender, RoutedEventArgs args)
{
    _numericEditor?.Hide();
    _numericEditor = DfuiNumPad.ShowFor(SetPointNumberBox);
}

// 页面离开时关闭自己的弹层。
private void LeavePage() => _numericEditor?.Hide();
```

每次 `ShowFor` 都从目标当前 `Value`、`Minimum` 和 `Maximum` 建立新的单次会话。输入过程中不会写目标，确认才更新原生 `Value`；已有 TwoWay 绑定保持有效，后续源值更新仍可到达输入框。Esc、取消或点击外部放弃草稿。目标被禁用、卸载、外部改值或改范围时，会话立即失效。同一 XamlRoot 打开新的关联会话会使旧会话失效；不同窗口互不替换。

返回的原生 `Flyout` 仅用于关闭本次会话；关闭后编辑器禁用并解除所有目标监听。需要再次编辑时重新调用 `ShowFor`，不要重新显示已结束的 Flyout。只允许关联已加载且启用的 `NumberBox`，错误调用抛出异常。

## 格式、精度与键盘

- `CultureName` 为空时在重置时捕获 `CurrentCulture`；也可显式使用 `en-US`、`de-DE` 等。显示和小数键使用相同区域分隔符；多字符分隔符及负号按一个编辑令牌退格。
- 使用 `double` 与原生 NumberBox 互通，保留其浮点精度语义，不用于需要十进制精确性的金额计算。预填值以可往返的固定小数展开，支持有限 double 范围；输入溢出或下溢到零不能确认。
- 原生按钮支持 Tab、空格、Enter 和 UI Automation Invoke；焦点在小键盘内时，数字行/数字区、数字区小数键与符号键、Backspace、Delete、Esc 可编辑或取消。Enter 激活当前聚焦按钮。
- 默认按键至少 44 DIP 宽、48 DIP 高；数字显示支持水平滚动。使用 `DfSurface`、`DfInk`、语义错误资源及 VSM，保留原生焦点视觉和按钮禁用状态。

普通 Demo 入口为“反馈与状态 → 触屏数字小键盘”，复用 `IndustrialPageLayout` 的统一留白。页面只编辑示例数值，不操作设备；设备权限、校验与通讯仍由应用业务层承担。
