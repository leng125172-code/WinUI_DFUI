# Gallery / Demo 启动慢：首次只读核查

日期：2026-12-08。用户反馈两个WinUI应用启动偏慢。本记录是源码和虚拟机当前入口/配置核查，**尚未进行冷/热启动分段计时，不是性能验收或已修复声明**。

## 已核对

- 虚拟机桌面两个普通入口均指向已保留的`319cdc3`应用目录，实际DLL ProductVersion包含对应commit。当前通讯分支的改动尚未接入这两个应用，没有以通讯P1候选替换用户入口。
- 两个入口通过cmd设置.NET根目录后start应用，没有发现timeout/ping等人工等待语句。无需运行编译器或dotnet run。
- Demo已部署appsettings中StagePreviewMilliseconds=220、SimulateFirstLoadFailure=false；LineCatalog.LoadAsync有三次阶段等待，标称660ms。StartupOverlay在动画启用、正常模板下依次等待540ms扫光和300ms淡出。两部分共标称约1.5s，另加实际文件读取、首屏及调度耗时。这是演示配置/动画行为，可解释一部分Demo感受。
- Gallery主启动不经过Demo LineCatalog的三次等待或StartupOverlay揭幕；不能用上述1.5s解释Gallery。
- 两个项目都显式WindowsAppSDKSelfContained=true，项目文件没有显式PublishReadyToRun；尚未检查实际发布DLL的预编译头，不把项目属性直接当作已测JIT瓶颈。
- 公共LaunchWindowAsync先等窗口布局配置读取，InitializeResources在窗口构造前恢复主题/合并资源；窗口Activate后才安排Host启动。Gallery的首页导航在Host.StartAsync完成后执行。需要分开测“进程到窗口”“窗口到首页”“Demo揭幕完成”。
- 核查时虚拟机为8逻辑CPU、约16GiB内存，空闲可用约10.8GiB，两个应用均未运行。这是空闲快照，没有启动期CPU/磁盘/图形测量，不能据此归因或建议硬件扩容。

## 下一步优先级

1. 普通Demo可将阶段预览设置为0；启动效果的完整演示保留在重新播放/展厅示例中。这里尚未修改用户配置或动画。
2. 在同一已交付包上记录多次冷/热启动：进程创建、App/Host构建、布局读取、主题资源、窗口构造/Activate、Host启动、首页Loaded和Demo揭幕完成；记录是否动画开启与虚拟机CPU/IO背景负载。
3. 据实测决定资源/服务延后初始化和发布预编译的收益；保持启动主题正确、单实例与窗口恢复合同，不通过先闪错误主题或跳过必要初始化换取时间。

此次没有关闭/启动用户应用、改虚拟机配置、改桌面快捷方式或部署新UI包；完整耗时和优化效果仍待实测。
