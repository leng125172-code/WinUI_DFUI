// ============================================================================
// 文件名称 / File Name   : ReleaseSymbolIdentity.cs
// 项目/模块 / Module      : WinUI.DFUI.Tools
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-30
// 修改记录 / History     : 2026-12-30 Codex 首次创建 / Initial creation
// 功能说明 / Description : 将当前外置符号包的标识与同包目标程序集的调试记录逐一比对。
//                          Match the external symbols to debug records in the paired package.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-30
// 核心职责 / Core Duty   : 按目标路径、Portable CodeView 和内嵌符号确认配对。
//                          Bind the asset path, portable CodeView records and any embedded symbols.
// 关键约束 / Constraints : 仅读包内字节，不执行程序集，不访问调试路径。
//                          Read package bytes only. Never load product assemblies or resolve debug paths.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#nullable enable
using System;
using System.IO;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace WinUI.DFUI.Tools
{
    /// <summary>
    /// 对已确认包名、版本和符号成员的外置 Portable PDB 执行配对检查。
    /// <para>Checks a portable PDB after package identity, version and symbol selection are verified.</para>
    /// </summary>
    public static class ReleaseSymbolIdentity
    {
        /// <summary>
        /// 逐一核对可移植调试记录，拒绝无依据或相互冲突的配对。
        /// <para>Check every portable debug identity and reject missing or conflicting evidence.</para>
        /// </summary>
        /// <param name="packagePath">同包名、同版本的 nupkg。 / Matching package ID and version in the nupkg feed.</param>
        /// <param name="symbol">调用方打开的 snupkg 中唯一的 PDB。 / Sole PDB in the caller-owned open snupkg.</param>
        /// <exception cref="InvalidDataException">成员有歧义、身份缺失或不一致。 / Missing, ambiguous or conflicting identities.</exception>
        /// <exception cref="BadImageFormatException">PE 或符号元数据不合法。 / Malformed PE or symbol metadata.</exception>
        /// <exception cref="IOException">包或条目无法读取。 / Package or entry read failure.</exception>
        public static void Verify(string packagePath, ZipArchiveEntry symbol)
        {
            using var package = ZipFile.OpenRead(packagePath);
            string expected = Path.ChangeExtension(symbol.FullName, ".dll");
            ZipArchiveEntry? assembly = null;
            foreach (var entry in package.Entries)
            {
                if (!string.Equals(entry.FullName, expected, StringComparison.OrdinalIgnoreCase)) continue;
                if (assembly != null || entry.FullName != expected)
                    throw new InvalidDataException("Ambiguous assembly path.");
                assembly = entry;
            }
            if (assembly == null) throw new InvalidDataException("Matching assembly path missing.");

            // [AI-Note] 压缩条目流未必支持定位。仅在内存中读取两个目标成员。
            // [AI-Note] Compressed entry streams may not support seeking. Buffer just the two selected assets.
            using var image = new MemoryStream();
            using var symbols = new MemoryStream();
            using (var stream = assembly.Open()) stream.CopyTo(image);
            using (var stream = symbol.Open()) stream.CopyTo(symbols);
            image.Position = symbols.Position = 0;
            using var pe = new PEReader(image);
            using var provider = MetadataReaderProvider.FromPortablePdbStream(symbols);
            var identity = ReadId(provider);
            bool found = false;
            foreach (var entry in pe.ReadDebugDirectory())
            {
                // [AI-Note] 不能因首条匹配就接受其他冲突记录。内嵌符号也不能代替外置包。
                // [AI-Note] Check for later conflicting records. Embedded data cannot replace the external package.
                if (entry.IsPortableCodeView)
                {
                    var cv = pe.ReadCodeViewDebugDirectoryData(entry);
                    if (cv.Age != 1 || cv.Guid != identity.Guid || entry.Stamp != identity.Stamp)
                        throw new InvalidDataException("Portable CodeView identity mismatch.");
                    found = true;
                }
                else if (entry.Type == DebugDirectoryEntryType.EmbeddedPortablePdb)
                {
                    using var embedded = pe.ReadEmbeddedPortablePdbDebugDirectoryData(entry);
                    if (ReadId(embedded) != identity)
                        throw new InvalidDataException("Embedded portable PDB identity mismatch.");
                }
            }
            if (!found) throw new InvalidDataException("Portable CodeView identity missing.");
        }

        /// <summary>
        /// 从 Portable PDB 的调试元数据中取得完整标识。
        /// <para>Read the complete identity from portable debug metadata.</para>
        /// </summary>
        /// <param name="provider">在调用期间保持打开的元数据源。 / Metadata source kept open by the caller.</param>
        /// <returns>包含 GUID 和 Stamp 的标识。 / The GUID and stamp encoded in the PDB.</returns>
        /// <exception cref="InvalidDataException">缺少可用调试标识。 / No usable debug identity.</exception>
        /// <exception cref="BadImageFormatException">符号元数据损坏。 / Malformed symbol metadata.</exception>
        private static BlobContentId ReadId(MetadataReaderProvider provider)
        {
            var header = provider.GetMetadataReader().DebugMetadataHeader;
            if (header == null || header.Id.Length != 20)
                throw new InvalidDataException("Portable PDB identity missing.");
            var result = new BlobContentId(header.Id);
            if (result.Guid == Guid.Empty) throw new InvalidDataException("Portable PDB GUID missing.");
            return result;
        }
    }
}
