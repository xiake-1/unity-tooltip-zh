// 元数据哈希兼容性测试：模拟 Burst 的引用哈希（AssemblyRef/TypeRef 读取），找出可读的 Harmony 构建。
// 用法：dotnet run -- <dll paths...>
using System;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

internal static class Program
{
    private static int Main(string[] args)
    {
        int bad = 0;
        foreach (var path in args)
        {
            try
            {
                using var fs = File.OpenRead(path);
                using var pe = new PEReader(fs);
                var md = pe.GetMetadataReader();
                foreach (var h in md.AssemblyReferences)
                {
                    var _ = md.GetAssemblyReference(h).GetName();
                }
                foreach (var h in md.TypeReferences)
                {
                    var tr = md.GetTypeReference(h);
                    var ns = tr.Namespace; var nm = tr.Name;
                    _ = ns; _ = nm;
                }
                foreach (var h in md.TypeDefinitions)
                {
                    var td = md.GetTypeDefinition(h);
                    _ = td.Name;
                }
                Console.WriteLine("OK   " + Path.GetFileName(path) + "  (" + Path.GetDirectoryName(path) + ")");
            }
            catch (Exception ex)
            {
                bad++;
                Console.WriteLine("FAIL " + Path.GetFileName(path) + "  (" + Path.GetDirectoryName(path) + "): " + ex.GetType().Name + " " + ex.Message.Substring(0, Math.Min(80, ex.Message.Length)));
            }
        }
        return bad == 0 ? 0 : 1;
    }
}
