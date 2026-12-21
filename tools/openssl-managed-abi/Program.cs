// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : openssl-managed-abi
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-09
// 修改记录 / History     : 2026-12-09 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 核对 openssl-managed-abi 对应的原生互操作边界。
//                          Checks native interop boundaries for openssl-managed-abi.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-09
// 核心职责 / Core Duty   : 将接口声明与测试输入或运行结果对应。
//                          Match interface declarations with test inputs or runtime evidence.
// 关键约束 / Constraints : 按原生接口约定核对参数宽度、句柄归属和释放顺序。
//                          Match native widths and handle ownership and release resources in order.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

try { Probe.Run(args); }
catch (Exception error)
{
    Console.Error.WriteLine("FAIL_OPENSSL_MANAGED_ABI: " + error.GetType().Name + ": " + error.Message);
    Environment.ExitCode = 1;
}

internal static class Probe
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int I0();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate uint U0();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr P0();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void V0();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int I1(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate uint U1(uint value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr PP(IntPtr ptr);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void VP(IntPtr ptr);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int IP(IntPtr ptr);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int IPI(IntPtr ptr, int flag);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void VPI(IntPtr ptr, int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Ctrl(IntPtr ptr, int command, int value, IntPtr data);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr Alloc(nuint bytes, IntPtr file, int line);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void Free(IntPtr ptr, IntPtr file, int line);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void ErrorText(uint code, IntPtr buffer, nuint bytes);
    private static T Fn<T>(IntPtr module, string name) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(module, name));
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    private static void Require(bool ok, string message) { if (!ok) throw new InvalidDataException(message); }

    /// <summary>
    /// Probe 处理 Run 时使用 Require，结果受本次调用上下文约束。
    /// <para>Uses Require in the Probe path for run.</para>
    /// </summary>
    /// <param name="args">当前调用提供的输入参数。 / Arguments supplied for the current invocation.</param>
    public static void Run(string[] args)
    {
        Require(args.Length == 2 && !File.Exists(args[1]), "Manifest and fresh report required");
        using var document = JsonDocument.Parse(File.ReadAllBytes(args[0])); var input = document.RootElement;
        string expected = input.GetProperty("ExpectedArchitecture").GetString()!, fp = input.GetProperty("SourceFingerprint").GetString()!;
        Require(OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture.ToString().Equals(expected, StringComparison.OrdinalIgnoreCase) &&
            RuntimeInformation.OSArchitecture.ToString().Equals(expected, StringComparison.OrdinalIgnoreCase) && expected is "x64" or "arm64", "Native Windows OS/process architecture required");
        string embedded = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "DfuiOpenSslAbiFingerprint").Value!;
        Require(embedded == fp, "Managed source fingerprint mismatch");
        string[] kinds = ["Crypto", "Ssl", "Shim"]; var paths = new Dictionary<string, string>(); var handles = new List<IntPtr>();
        foreach (string kind in kinds)
        {
            string path = Path.GetFullPath(input.GetProperty(kind).GetProperty("Path").GetString()!);
            Require(Hash(path) == input.GetProperty(kind).GetProperty("Sha256").GetString(), "Input module digest mismatch: " + kind);paths[kind] = path;
        }
        var modules = new List<object>(); int nativeFree = 0, managedFree = 0, sslFree = 0, bioFree = 0;
        try
        {
            foreach (string kind in kinds) handles.Add(NativeLibrary.Load(paths[kind]));
            IntPtr crypto = handles[0], ssl = handles[1], shim = handles[2];
            Require(Marshal.PtrToStringUTF8(Fn<P0>(shim, "dfui_abi_fingerprint")()) == fp, "Native shim fingerprint mismatch");
            Require(Fn<U0>(shim, "dfui_abi_native_machine")() == (expected == "x64" ? 0x8664u : 0xaa64u), "Native shim rejected emulation/machine");
            Require(Fn<U0>(shim, "dfui_abi_long_bytes")() == 4 && Fn<U0>(shim, "dfui_abi_size_bytes")() == 8 && IntPtr.Size == 8, "Windows type widths differ");
            Require(Fn<I0>(shim, "dfui_abi_init")() == 1, "No-config SDK initialization failed");
            Require(Fn<U0>(crypto,"OPENSSL_version_major")() == 3 && Fn<U0>(crypto,"OPENSSL_version_minor")() == 5 && Fn<U0>(crypto,"OPENSSL_version_patch")() == 10, "Loaded SDK version differs");
            using (var process = Process.GetCurrentProcess())
                foreach (string kind in kinds)
                {
                    var module = process.Modules.Cast<ProcessModule>().Single(m => Path.GetFullPath(m.FileName).Equals(paths[kind], StringComparison.OrdinalIgnoreCase));
                    Require(Hash(module.FileName) == input.GetProperty(kind).GetProperty("Sha256").GetString(), "Actually loaded module mismatch");
                    modules.Add(new { Kind = kind, Path = module.FileName, Sha256 = Hash(module.FileName) });
                }
            int[] signed = [int.MinValue, -1, 0, 1, int.MaxValue]; uint[] unsigned = [0, 1, 0x7fffffffu, 0x80000000u, uint.MaxValue];
            foreach (int value in signed) Require(Fn<I1>(shim,"dfui_abi_echo_long")(value) == value, "Signed C-long round trip failed");
            foreach (uint value in unsigned) Require(Fn<U1>(shim,"dfui_abi_echo_ulong")(value) == value, "Unsigned C-long round trip failed");
            int[] wantStates = [-1,0,1,2,3,4,5,6,7];
            foreach (int state in wantStates) Require((Fn<I1>(shim,"dfui_abi_writing_state")(state) != 0) == (state == 2), "Want-write state predicate mismatch");
            var malloc = Fn<Alloc>(crypto,"CRYPTO_malloc"); var free = Fn<Free>(crypto,"CRYPTO_free");
            var macroFree = Fn<VP>(shim,"dfui_abi_macro_free"); var sslRelease = Fn<VP>(ssl,"SSL_free"); var bioRelease = Fn<IP>(crypto,"BIO_free");
            var ctxRelease = Fn<VP>(ssl,"SSL_CTX_free"); IntPtr ctx = Fn<PP>(ssl,"SSL_CTX_new")(Fn<P0>(ssl,"TLS_method")());
            Require(ctx != IntPtr.Zero, "Context allocation failed");
            uint expectedError = Fn<U0>(shim,"dfui_abi_expected_system_error")();
            Require((expectedError & 0x80000000u) != 0, "System error high bit missing");
            try
            {
                for (int i = 0; i < 32; i++)
                {
                    IntPtr session = IntPtr.Zero, bio = IntPtr.Zero, a = IntPtr.Zero, b = IntPtr.Zero, buffer = IntPtr.Zero;
                    try
                    {
                        session = Fn<PP>(ssl,"SSL_new")(ctx); bio = Fn<PP>(crypto,"BIO_new")(Fn<P0>(crypto,"BIO_s_mem")());
                        a = malloc(32,IntPtr.Zero,0); b = malloc(32,IntPtr.Zero,0); buffer = malloc(258,IntPtr.Zero,0);
                        Require(session != IntPtr.Zero && bio != IntPtr.Zero && a != IntPtr.Zero && b != IntPtr.Zero && buffer != IntPtr.Zero,"Object allocation failed");
                        int mode = Fn<Ctrl>(ssl,"SSL_CTX_ctrl")(ctx,33,1,IntPtr.Zero);
                        Require((mode & 1) == 1 && mode == Fn<IP>(shim,"dfui_abi_ctx_mode")(ctx),"Actual context C-long control mismatch");
                        Require(Fn<IP>(shim,"dfui_abi_fill_bio")(bio) == 3 && Fn<Ctrl>(crypto,"BIO_ctrl")(bio,10,0,IntPtr.Zero) == 3 &&
                            Fn<IP>(shim,"dfui_abi_bio_pending")(bio) == 3,"Actual BIO C-long control mismatch");
                        foreach (int retry in new[] {0,1,0})
                        {
                            Fn<VPI>(shim,"dfui_abi_bio_retry_mode")(bio,retry);
                            int flags = Fn<IPI>(crypto,"BIO_test_flags")(bio,8);
                            Require(flags == (retry == 0 ? 0 : 8) && flags == Fn<IP>(shim,"dfui_abi_bio_retry")(bio),"Retry transition/macro/export mismatch");
                        }
                        Require(Fn<IP>(shim,"dfui_abi_ssl_want_write")(session) == 0 && Fn<IP>(ssl,"SSL_want")(session) != 2,"Fresh SSL want-state mismatch");
                        Fn<V0>(shim,"dfui_abi_raise_system_error")(); uint error = Fn<U0>(crypto,"ERR_get_error")();
                        Require(error == expectedError && Fn<U0>(crypto,"ERR_get_error")() == 0,"Actual unsigned C-long error queue mismatch");
                        Marshal.WriteByte(buffer,0,0xa5); Marshal.WriteByte(buffer,257,0xa5);
                        Fn<ErrorText>(crypto,"ERR_error_string_n")(error,buffer+1,256);
                        byte[] text = new byte[256]; Marshal.Copy(buffer+1,text,0,text.Length);
                        Require(Array.IndexOf(text,(byte)0) > 0 && Marshal.ReadByte(buffer,0) == 0xa5 && Marshal.ReadByte(buffer,257) == 0xa5,"Error formatting size_t/buffer guard mismatch");
                    }
                    finally
                    {
                        if (session != IntPtr.Zero) { sslRelease(session);sslFree++; }
                        if (a != IntPtr.Zero) { free(a,IntPtr.Zero,0);managedFree++; }
                        if (b != IntPtr.Zero) { macroFree(b);nativeFree++; }
                        if (buffer != IntPtr.Zero) { free(buffer,IntPtr.Zero,0);managedFree++; }
                        if (bio != IntPtr.Zero) { Require(bioRelease(bio) == 1,"BIO release failed");bioFree++; }
                    }
                }
            }
            finally { ctxRelease(ctx); }
            Fn<V0>(crypto,"OPENSSL_cleanup")();
            Require(nativeFree == 32 && managedFree == 64 && sslFree == 32 && bioFree == 32,"Owned release call counts differ");
        }
        finally { for (int i=handles.Count-1;i>=0;i--) NativeLibrary.Free(handles[i]); }
        var report = new { Status="PASS_OPENSSL_MANAGED_ABI_LOCAL_LIMITED",SourceFingerprint=fp,Architecture=expected,Version="3.5.10",
            NativeOsAndProcessMatched=true,CLongBytes=4,SizeTBytes=8,PointerBytes=8,SignedBoundaryCases=5,UnsignedBoundaryCases=5,
            WantPredicateCases=9,LiveWantFalseChecks=32,BioRetryChecks=96,ContextCtrlChecks=32,BioCtrlChecks=32,ErrorHighBitChecks=32,
            ManagedCryptoFreeCalls=managedFree,NativeMacroFreeCalls=nativeFree,SSLFreeCalls=sslFree,BIOFreeCalls=bioFree,OwnedModuleHandlesFreed=3,
            LoadedModules=modules,VendorCodeExecuted=false,OriginalBindingsPatched=false,AllVendorAbiAccepted=false,
            NetworkOrDeviceIo=false,TlsHandshakeExecuted=false,LeakAuditAccepted=false,ProductionSelectionAccepted=false };
        File.WriteAllText(args[1],JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n");
        Console.WriteLine(report.Status);
    }
}
