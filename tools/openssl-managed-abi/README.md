# 独立 OpenSSL 托管 / 原生 ABI 诊断

本目录为自主诊断代码，仅引用官方 OpenSSL 3.5.10 公共接口，不包含、输出或装载 HSL 源码/程序集，不修补厂商绑定。运行入口：

```powershell
python tools/Verify-OpenSslManagedAbi.py --expected x64 --output artifacts/openssl-managed-abi-x64
# 在原生 Windows ARM64 上改为 --expected arm64 和独立输出目录。
```

输出目录必须不存在。入口重建固定摘要的官方 SDK，复用 `tools/openssl-native-smoke/source-lock.json` 的来源/通知；不使用系统安装或另一个作业的二进制。自主 C shim 使用 `/W4 /WX`，托管程序使用 `-warnaserror`。原 SDK 的警告仍保存在父诊断日志，不据此声称生产 SDK 零警告。

## 实际范围

| 检查 | 可接受的结论 |
|---|---|
| 原生系统、进程、PE 与已加载模块路径/摘要 | x64 或 ARM64 本机构建运行，不接受仿真或错架构；托管及 shim 绑定同一源码指纹 |
| Windows LLP64 | `long` / `unsigned long` 为 4 字节，指针 / `size_t` 为 8；各 5 个正负/高位边界回传 |
| `SSL_CTX_ctrl` / `BIO_ctrl` | 每项 32 次实际调用，与同一 SDK 的 C 宏/函数结果核对；不是全部控制命令覆盖 |
| 重试宏 | 内存 BIO 每轮关闭、开启、关闭重试标志；96 次同时核对期望的 0/8 和宏/导出值，不能仅凭两者相等通过 |
| want-write 宏 | 9 个状态谓词值及 32 个新建 SSL 的假状态；**没有验证真实 SSL 进入 want-write 真状态** |
| 错误队列 | 32 次当前线程系统错误的无符号高位、取出后清空、`size_t` 格式化长度和缓冲区哨兵；系统错误布局不使用普通 `ERR_PACK` |
| 分配/释放 | 同一 SDK 的 `CRYPTO_malloc` 配对 64 次托管 `CRYPTO_free`、32 次 C `OPENSSL_free`；32 个 SSL、32 个 BIO、上下文及 3 个模块句柄释放 |

`SSL_CTX_get_mode` 在固定版本头文件中展开为 `SSL_CTX_ctrl(ctx, SSL_CTRL_MODE, 0, NULL)`，返回 C `long`；不要与返回 `uint64_t` 的 options 接口混淆。宽度回传只证明所选边界，不是厂商全部 ABI 验收。释放调用数量也不是泄漏审计。

通过报告明确禁止扩张为：厂商绑定已修复/完整 ABI 通过、网络或设备 IO、TLS 握手、证书与密钥协商、协议/现场验收、泄漏审计或生产依赖选择。原 SDK `no-asm` 诊断配置、编译警告、签名/组合分发及私有实际适配仍需分别解决。

## 证据和拒绝

入口记录 8 份精确输入及聚合指纹、实际 DLL/托管程序集摘要、已加载模块、运行计数与父 SDK 报告摘要，结束后再次核对输入。另执行错误架构负例，必须非零退出且不生成通过报告。

`tools/tests/test_openssl_managed_abi.py` 使用自主夹具检查架构/来源/版本、计数、模块字节/PE 与范围扩大均被拒绝，并实际构建托管入口验证不支持的架构在装载 SDK 前失败。这些测试可以在 Linux 执行，**不能替代 Windows 原生 ABI 运行**。CI 仅上传报告/日志和来源通知，不上传 SDK 或探针二进制。

公共接口依据：[OpenSSL 内存分配](https://docs.openssl.org/3.5/man3/OPENSSL_malloc/)、[BIO 重试宏](https://docs.openssl.org/3.5/man3/BIO_should_retry/)、[错误队列](https://docs.openssl.org/3.5/man3/ERR_put_error/)，以及固定归档的 `ssl.h` / `bio.h` / `crypto.h` / `err.h`。文档不替代实际归档与运行证据。
