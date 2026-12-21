/*
============================================================================
文件名称 / File Name   : shim.c
项目/模块 / Module      : openssl-managed-abi
创建人员 / Author      : Codex (AI Assisted)
创建时间 / Created     : 2026-12-09
修改记录 / History     : 2026-12-09 Codex 首次纳入版本库 / First tracked revision
                         2026-12-16 Codex 补充双语说明 / Added bilingual documentation
功能说明 / Description : 执行 shim.c 对应的工程核验。
                         Runs the project checks defined by shim.c.
============================================================================
[AI-Generated]
生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
生成时间 / Generated   : 2026-12-09
核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
                         Evaluate results against the supplied inputs and report discrepancies.
关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
                         Scope results to the supplied inputs and environment. Propagate failures.
审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
============================================================================
*/
/* Original diagnostic shim against public OpenSSL headers. No vendor code. */
#define WIN32_LEAN_AND_MEAN
#define _WIN32_WINNT 0x0A00
#include <windows.h>
#include <errno.h>
#include <openssl/ssl.h>
#include <openssl/bio.h>
#include <openssl/crypto.h>
#include <openssl/err.h>
#include "abi_fingerprint.h"

_Static_assert(sizeof(long) == 4 && sizeof(unsigned long) == 4 && sizeof(void *) == 8 && sizeof(size_t) == 8,
               "Windows LLP64 required");
#define API __declspec(dllexport)
/**
 * @brief dfui_abi_fingerprint  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API const char *dfui_abi_fingerprint(void) { return DFUI_ABI_FINGERPRINT; }
/**
 * @brief dfui_abi_native_machine  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API unsigned int dfui_abi_native_machine(void)
{
    USHORT process = 0, native = 0;
    return IsWow64Process2(GetCurrentProcess(), &process, &native) && process == IMAGE_FILE_MACHINE_UNKNOWN ? (unsigned int)native : 0u;
}
/**
 * @brief dfui_abi_long_bytes  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API unsigned int dfui_abi_long_bytes(void) { return (unsigned int)sizeof(long); }
/**
 * @brief dfui_abi_size_bytes  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API unsigned int dfui_abi_size_bytes(void) { return (unsigned int)sizeof(size_t); }
/**
 * @brief dfui_abi_echo_long  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param value 本次调用使用的标量，遵循声明宽度。 / Scalar passed at its declared width.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API long dfui_abi_echo_long(long value) { return value; }
/**
 * @brief dfui_abi_echo_ulong  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param value 本次调用使用的标量，遵循声明宽度。 / Scalar passed at its declared width.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API unsigned long dfui_abi_echo_ulong(unsigned long value) { return value; }
/**
 * @brief dfui_abi_init  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API int dfui_abi_init(void) { return OPENSSL_init_ssl(OPENSSL_INIT_NO_LOAD_CONFIG, NULL); }
/**
 * @brief dfui_abi_writing_state  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param state 本次调用使用的标量，遵循声明宽度。 / Scalar passed at its declared width.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API int dfui_abi_writing_state(int state) { return state == SSL_WRITING; }
/**
 * @brief dfui_abi_ssl_want_write  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param ssl 按调用约定传递的地址，使用期间必须有效。 / Pointer must remain valid while accessed.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API int dfui_abi_ssl_want_write(const SSL *ssl) { return SSL_want_write(ssl); }
/**
 * @brief dfui_abi_bio_retry  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param bio 按调用约定传递的地址，使用期间必须有效。 / Pointer must remain valid while accessed.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API int dfui_abi_bio_retry(const BIO *bio) { return BIO_should_retry(bio); }
/**
 * @brief dfui_abi_bio_retry_mode  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param bio 按调用约定传递的地址，使用期间必须有效。 / Pointer must remain valid while accessed.
 * @param enabled 本次调用使用的标量，遵循声明宽度。 / Scalar passed at its declared width.
 */
API void dfui_abi_bio_retry_mode(BIO *bio, int enabled)
{
    if (enabled) { BIO_set_retry_write(bio); }
    else { BIO_clear_retry_flags(bio); }
}
/**
 * @brief dfui_abi_ctx_mode  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param ctx 按调用约定传递的地址，使用期间必须有效。 / Pointer must remain valid while accessed.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API long dfui_abi_ctx_mode(SSL_CTX *ctx) { return SSL_CTX_get_mode(ctx); }
/**
 * @brief dfui_abi_fill_bio  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param bio 按调用约定传递的地址，使用期间必须有效。 / Pointer must remain valid while accessed.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API int dfui_abi_fill_bio(BIO *bio) { return BIO_write(bio, "ABI", 3); }
/**
 * @brief dfui_abi_bio_pending  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @param bio 按调用约定传递的地址，使用期间必须有效。 / Pointer must remain valid while accessed.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API long dfui_abi_bio_pending(BIO *bio) { return BIO_ctrl(bio, BIO_CTRL_PENDING, 0, NULL); }
/**
 * @brief dfui_abi_macro_free  释放对应分配路径产生的资源，调用后不可再使用原指针。 / Release the corresponding allocation and do not reuse its pointer.
 * @param ptr 按调用约定传递的地址，使用期间必须有效。 / Pointer must remain valid while accessed.
 */
API void dfui_abi_macro_free(void *ptr) { OPENSSL_free(ptr); }
/**
 * @brief dfui_abi_raise_system_error  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 */
API void dfui_abi_raise_system_error(void) { ERR_clear_error(); ERR_raise(ERR_LIB_SYS, EINVAL); }
/* ERR_PACK is the ordinary library layout, not the system-error layout. */
/**
 * @brief dfui_abi_expected_system_error  核对导出符号的调用约定与返回结果。 / Check the calling convention and result at the native boundary.
 * @return 保留本次原生调用的结果，按声明的类型解释。 / Interpret the native result at its declared type.
 */
API unsigned long dfui_abi_expected_system_error(void) { return ERR_SYSTEM_FLAG | (unsigned long)EINVAL; }
