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
API const char *dfui_abi_fingerprint(void) { return DFUI_ABI_FINGERPRINT; }
API unsigned int dfui_abi_native_machine(void)
{
    USHORT process = 0, native = 0;
    return IsWow64Process2(GetCurrentProcess(), &process, &native) && process == IMAGE_FILE_MACHINE_UNKNOWN ? (unsigned int)native : 0u;
}
API unsigned int dfui_abi_long_bytes(void) { return (unsigned int)sizeof(long); }
API unsigned int dfui_abi_size_bytes(void) { return (unsigned int)sizeof(size_t); }
API long dfui_abi_echo_long(long value) { return value; }
API unsigned long dfui_abi_echo_ulong(unsigned long value) { return value; }
API int dfui_abi_init(void) { return OPENSSL_init_ssl(OPENSSL_INIT_NO_LOAD_CONFIG, NULL); }
API int dfui_abi_writing_state(int state) { return state == SSL_WRITING; }
API int dfui_abi_ssl_want_write(const SSL *ssl) { return SSL_want_write(ssl); }
API int dfui_abi_bio_retry(const BIO *bio) { return BIO_should_retry(bio); }
API void dfui_abi_bio_retry_mode(BIO *bio, int enabled)
{
    if (enabled) { BIO_set_retry_write(bio); }
    else { BIO_clear_retry_flags(bio); }
}
API long dfui_abi_ctx_mode(SSL_CTX *ctx) { return SSL_CTX_get_mode(ctx); }
API int dfui_abi_fill_bio(BIO *bio) { return BIO_write(bio, "ABI", 3); }
API long dfui_abi_bio_pending(BIO *bio) { return BIO_ctrl(bio, BIO_CTRL_PENDING, 0, NULL); }
API void dfui_abi_macro_free(void *ptr) { OPENSSL_free(ptr); }
API void dfui_abi_raise_system_error(void) { ERR_clear_error(); ERR_raise(ERR_LIB_SYS, EINVAL); }
/* ERR_PACK is the ordinary library layout, not the system-error layout. */
API unsigned long dfui_abi_expected_system_error(void) { return ERR_SYSTEM_FLAG | (unsigned long)EINVAL; }
