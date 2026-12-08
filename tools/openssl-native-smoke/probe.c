/* Original standalone SDK probe. No vendor bindings, network or device I/O. */
#define WIN32_LEAN_AND_MEAN
#define _WIN32_WINNT 0x0A00
#include <windows.h>
#include <stdio.h>
#include <string.h>
#include <openssl/ssl.h>
#include <openssl/crypto.h>
#include <openssl/bio.h>
#include "source_fingerprint.h"

_Static_assert(sizeof(void *) == 8 && sizeof(size_t) == 8 && sizeof(long) == 4,
               "unexpected Windows C type widths");

static int fail(const char *message)
{
    fprintf(stderr, "FAIL_OPENSSL_NATIVE_LOCAL: %s\n", message);
    return 1;
}

static int module_path(const char *name, char *utf8, int capacity)
{
    wchar_t path[4096];
    HMODULE module = GetModuleHandleA(name);
    DWORD length = module ? GetModuleFileNameW(module, path, 4096) : 0;
    return length && length < 4096 && WideCharToMultiByte(CP_UTF8, WC_ERR_INVALID_CHARS,
        path, -1, utf8, capacity, NULL, NULL) > 0;
}

static void json_string(const char *text)
{
    const unsigned char *cursor = (const unsigned char *)text;
    putchar('"');
    while (*cursor) {
        unsigned char c = *cursor++;
        if (c == '"' || c == '\\') { putchar('\\'); putchar(c); }
        else if (c < 32) printf("\\u%04x", (unsigned int)c);
        else putchar(c);
    }
    putchar('"');
}

int main(int argc, char **argv)
{
    USHORT process_machine = 0, native_machine = 0;
#if defined(_M_ARM64)
    const char *architecture = "arm64";
    const USHORT expected_machine = IMAGE_FILE_MACHINE_ARM64;
#elif defined(_M_X64)
    const char *architecture = "x64";
    const USHORT expected_machine = IMAGE_FILE_MACHINE_AMD64;
#else
#error Only native Windows x64 and ARM64 are supported by this probe.
#endif
    SSL_CTX *context;
    unsigned int i;
    char crypto_path[16384], ssl_path[16384];
    if (argc != 2 || strcmp(argv[1], architecture) != 0)
        return fail("requested architecture differs from compiled architecture");
    if (!IsWow64Process2(GetCurrentProcess(), &process_machine, &native_machine)
        || process_machine != IMAGE_FILE_MACHINE_UNKNOWN || native_machine != expected_machine)
        return fail("native OS/process architecture required; emulation rejected");
    if (OPENSSL_version_major() != 3 || OPENSSL_version_minor() != 5 || OPENSSL_version_patch() != 10)
        return fail("loaded SDK version differs from fixed input");
    if (!module_path(DFUI_CRYPTO_DLL, crypto_path, (int)sizeof(crypto_path))
        || !module_path(DFUI_SSL_DLL, ssl_path, (int)sizeof(ssl_path)))
        return fail("loaded SDK module path unavailable");
    if (!OPENSSL_init_ssl(OPENSSL_INIT_NO_LOAD_CONFIG, NULL))
        return fail("SDK initialization failed");
    context = SSL_CTX_new(TLS_method());
    if (!context) return fail("context allocation failed");
    if (!SSL_CTX_set_min_proto_version(context, TLS1_2_VERSION)) {
        SSL_CTX_free(context); return fail("context control failed");
    }
    SSL_CTX_set_verify(context, SSL_VERIFY_PEER, NULL);
    for (i = 0; i < 32; ++i) {
        SSL *session = SSL_new(context);
        BIO *input = BIO_new(BIO_s_mem()), *output = BIO_new(BIO_s_mem());
        BIO *buffer = BIO_new(BIO_s_mem());
        void *allocation = OPENSSL_malloc(32);
        char data[4];
        if (!session || !input || !output || !buffer || !allocation) {
            SSL_free(session); BIO_free(input); BIO_free(output); BIO_free(buffer);
            OPENSSL_free(allocation); SSL_CTX_free(context);
            return fail("memory object allocation failed");
        }
        if (BIO_write(buffer, "DFUI", 4) != 4 || BIO_read(buffer, data, 4) != 4
            || memcmp(data, "DFUI", 4) || BIO_ctrl_pending(buffer) != 0
            || BIO_should_retry(buffer) || SSL_is_init_finished(session) || SSL_want_write(session)) {
            SSL_free(session); BIO_free(input); BIO_free(output); BIO_free(buffer);
            OPENSSL_free(allocation); SSL_CTX_free(context);
            return fail("local memory object check failed");
        }
        /* Ownership of input/output transfers to SSL; never free these again. */
        SSL_set_bio(session, input, output);
        SSL_free(session);
        BIO_free(buffer);
        OPENSSL_free(allocation);
    }
    SSL_CTX_free(context);
    OPENSSL_cleanup();
    printf("{\"Status\":\"PASS_OPENSSL_NATIVE_LOCAL_NOT_VENDOR_ABI_OR_TLS_ACCEPTANCE\","
           "\"SourceFingerprint\":\"%s\",\"Architecture\":\"%s\","
           "\"Version\":\"3.5.10\",\"PointerBytes\":8,\"SizeTBytes\":8,\"CLongBytes\":4,"
           "\"Iterations\":32,\"SSLFreeCalls\":32,\"ExplicitBIOFreeCalls\":32,"
           "\"BIOsTransferredToSSL\":64,\"CryptoFreeCalls\":32,"
           "\"NativeOsAndProcessMatched\":true,\"NetworkOrDeviceIo\":false,"
           "\"VendorCodeExecuted\":false,\"ManagedBindingAbiAccepted\":false,"
           "\"TlsHandshakeOrCertificateValidationAccepted\":false,"
           "\"AllocatorLeakCheckAccepted\":false,\"LoadedCryptoPath\":", DFUI_SOURCE_FINGERPRINT, architecture);
    json_string(crypto_path); printf(",\"LoadedSslPath\":"); json_string(ssl_path); printf("}\n");
    return 0;
}
