using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace TooltipIlProbe
{
    // T-014：IL 探查工具——定位引用 tooltip 字面量（ldstr）的托管方法与签名（简报 §6）。
    // 用法：dotnet run -- <程序集路径>...；结果打印到 stdout（报告见 report.md）。
    internal static class Program
    {
        private static readonly string[] Literals =
        {
            "The local position of this GameObject relative to the parent.",
            "The local scaling of this GameObject relative to the parent.",
            "The local rotation of this GameObject relative to the parent.",
            "Due to floating-point precision limitations, it is recommended to bring the world coordinates of the GameObject within a smaller range.",
            "Mass of this rigid body.",
        };

        private static int Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "--disasm")
            {
                // T-004 前置：反汇编指定方法，观察 ldstr 之后字面量流向（字段/局部/属性）
                var typeName = args[1];
                var methodName = args.Length > 2 ? args[2] : null;
                Disassemble(typeName, methodName);
                return 0;
            }

            if (args.Length >= 2 && args[0] == "--scan-methods")
            {
                // 扫描方法名包含指定子串的方法（定位文档 tooltip 解析器等托管切点）
                var needle = args[1].ToLowerInvariant();
                var scanPaths = new[]
                {
                    @"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll",
                    @"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEditor.dll",
                };
                foreach (var scanPath in scanPaths)
                {
                    AssemblyDefinition asm;
                    try { asm = AssemblyDefinition.ReadAssembly(scanPath); }
                    catch (Exception ex) { Console.WriteLine("READ ERROR " + scanPath + ": " + ex.Message); continue; }
                    foreach (var module in asm.Modules)
                    {
                        foreach (var type in module.GetTypes())
                        {
                            foreach (var method in type.Methods)
                            {
                                if (method.Name.ToLowerInvariant().Contains(needle))
                                {
                                    Console.WriteLine(Path.GetFileName(scanPath) + " :: " + type.FullName + " :: " + Describe(method));
                                }
                            }
                        }
                    }
                }
                return 0;
            }

            if (args.Length >= 1 && args[0] == "--tooltip-literals")
            {
                // T-015：收集「调用 TrTextContent 的方法」内的全部 ldstr 字面量（tooltip 源代理集），
                // 每行一条；由 python 与 po 未翻译集求交得机翻候选。
                var set = new SortedSet<string>(StringComparer.Ordinal);
                var scanPaths = new[]
                {
                    @"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll",
                    @"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEditor.dll",
                };
                foreach (var scanPath in scanPaths)
                {
                    AssemblyDefinition asm;
                    try { asm = AssemblyDefinition.ReadAssembly(scanPath); }
                    catch (Exception ex) { Console.Error.WriteLine("READ ERROR " + scanPath + ": " + ex.Message); continue; }
                    foreach (var module in asm.Modules)
                    {
                        foreach (var type in module.GetTypes())
                        {
                            foreach (var method in type.Methods)
                            {
                                if (!method.HasBody) continue;
                                bool callsTr = false;
                                foreach (var ins in method.Body.Instructions)
                                {
                                    var mr0 = ins.Operand as MethodReference;
                                    if (mr0 == null) continue;
                                    if (mr0.Name == "TrTextContent" || mr0.Name == "set_tooltip"
                                        || (mr0.DeclaringType.FullName == "UnityEngine.GUIContent" && mr0.Name == ".ctor"))
                                    { callsTr = true; break; }
                                }
                                if (!callsTr) continue;
                                foreach (var ins in method.Body.Instructions)
                                {
                                    if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string s && s.Length > 0) set.Add(s);
                                }
                            }
                        }
                    }
                }
                foreach (var s in set) Console.WriteLine(s);
                return 0;
            }

            if (args.Length >= 1 && args[0] == "--tooltip-sources")
            {
                // 审计「可翻译但字典缺失」的候选：扫描 tooltip 字面量来源——
                //   set_tooltip(x)：赋值前最后一个 ldstr；
                //   GUIContent::.ctor(string,string)：最后一个 ldstr；(string,string,string)：倒数第二个 ldstr（启发式）；
                //   TrTextContent(*)：方法内全部 ldstr（过收集，由字典交集过滤）。
                // 范围：两个 UnityEditor 程序集 + Test 项目 Library/ScriptAssemblies（包编辑器程序集）。
                var set = new SortedSet<string>(StringComparer.Ordinal);
                var scanPaths = new List<string>();
                scanPaths.Add(@"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll");
                scanPaths.Add(@"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEditor.dll");
                var scriptAsm = @"D:\Work\Unity\Test\Library\ScriptAssemblies";
                if (Directory.Exists(scriptAsm))
                {
                    foreach (var d in Directory.GetFiles(scriptAsm, "*.dll")) scanPaths.Add(d);
                }
                foreach (var scanPath in scanPaths)
                {
                    AssemblyDefinition asm;
                    try { asm = AssemblyDefinition.ReadAssembly(scanPath); }
                    catch (Exception ex) { Console.Error.WriteLine("READ ERROR " + scanPath + ": " + ex.Message); continue; }
                    foreach (var module in asm.Modules)
                    {
                        foreach (var type in module.GetTypes())
                        {
                            foreach (var method in type.Methods)
                            {
                                if (!method.HasBody) continue;
                                string last = null, prev = null;
                                bool methodCallsTr = false;
                                var methodLits = new List<string>();
                                foreach (var ins in method.Body.Instructions)
                                {
                                    if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string s0)
                                    {
                                        prev = last;
                                        last = s0;
                                        methodLits.Add(s0);
                                        continue;
                                    }
                                    var mr = ins.Operand as MethodReference;
                                    if (mr == null) continue;
                                    if (mr.Name == "set_tooltip")
                                    {
                                        if (last != null) set.Add(last);
                                    }
                                    else if (ins.OpCode == OpCodes.Newobj && mr.DeclaringType.FullName == "UnityEngine.GUIContent" && mr.Name == ".ctor")
                                    {
                                        int n = mr.Parameters.Count;
                                        if (n == 2 && last != null) set.Add(last);
                                        else if (n == 3 && prev != null) set.Add(prev);
                                    }
                                    else if (mr.Name == "TrTextContent")
                                    {
                                        methodCallsTr = true;
                                    }
                                }
                                if (methodCallsTr)
                                {
                                    foreach (var s1 in methodLits) set.Add(s1);
                                }
                            }
                        }
                    }
                }
                foreach (var s in set) Console.WriteLine(s);
                return 0;
            }

            if (args.Length >= 2 && args[0] == "--find-literal")
            {
                // 全方法扫描含指定子串的 ldstr（不限 TrTextContent 调用者），并标注同方法内
                // 是否调用本地化入口（L10n::Tr / LocalizationDatabase::GetLocalizedString 等）
                var needle = args[1];
                var scanPaths = new List<string>();
                scanPaths.Add(@"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll");
                scanPaths.Add(@"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEditor.dll");
                var scriptAsm = @"D:\Work\Unity\Test\Library\ScriptAssemblies";
                if (Directory.Exists(scriptAsm))
                {
                    foreach (var d in Directory.GetFiles(scriptAsm, "*.dll")) scanPaths.Add(d);
                }
                foreach (var scanPath in scanPaths)
                {
                    AssemblyDefinition asm;
                    try { asm = AssemblyDefinition.ReadAssembly(scanPath); }
                    catch (Exception ex) { Console.Error.WriteLine("READ ERROR " + scanPath + ": " + ex.Message); continue; }
                    foreach (var module in asm.Modules)
                    {
                        foreach (var type in module.GetTypes())
                        {
                            foreach (var method in type.Methods)
                            {
                                if (!method.HasBody) continue;
                                bool hasLiteral = false;
                                var locCalls = new List<string>();
                                foreach (var ins in method.Body.Instructions)
                                {
                                    if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string s0 && s0.Contains(needle)) hasLiteral = true;
                                    var mr = ins.Operand as MethodReference;
                                    if (mr != null && (mr.Name == "Tr" || mr.Name == "GetLocalizedString" || mr.Name == "Translate"))
                                    {
                                        locCalls.Add(mr.DeclaringType.FullName + "::" + mr.Name);
                                    }
                                }
                                if (hasLiteral)
                                {
                                    Console.WriteLine(Path.GetFileName(scanPath) + " :: " + type.FullName + "::" + method.Name);
                                    Console.WriteLine("    literal-contains-needle: yes; localization-calls: " + (locCalls.Count == 0 ? "(none)" : string.Join(", ", locCalls.Distinct())));
                                }
                            }
                        }
                    }
                }
                return 0;
            }

            if (args.Length >= 3 && args[0] == "--method-sigs")
            {
                // 枚举指定程序集里指定类型的方法签名（核对 Harmony API）
                var dll = args[1];
                var typeName = args[2];
                var asm = AssemblyDefinition.ReadAssembly(dll);
                foreach (var module in asm.Modules)
                {
                    foreach (var type in module.GetTypes())
                    {
                        if (type.FullName != typeName) continue;
                        foreach (var m in type.Methods)
                        {
                            var ps = new List<string>();
                            foreach (var p in m.Parameters) ps.Add(p.ParameterType.FullName + " " + p.Name);
                            Console.WriteLine((m.IsStatic ? "static " : "") + m.ReturnType.FullName + " " + type.FullName + "::" + m.Name + "(" + string.Join(", ", ps) + ")");
                        }
                    }
                }
                return 0;
            }

            if (args.Length >= 2 && args[0] == "--dump-literals")
            {
                // 与 --tooltip-sources 同集合，但直接以 UTF-8 写文件（避开控制台代码页乱码）
                var set = new SortedSet<string>(StringComparer.Ordinal);
                var scanPaths = new List<string>();
                scanPaths.Add(@"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll");
                scanPaths.Add(@"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEditor.dll");
                var scriptAsm = @"D:\Work\Unity\Test\Library\ScriptAssemblies";
                if (Directory.Exists(scriptAsm))
                {
                    foreach (var d in Directory.GetFiles(scriptAsm, "*.dll")) scanPaths.Add(d);
                }
                foreach (var scanPath in scanPaths)
                {
                    AssemblyDefinition asm;
                    try { asm = AssemblyDefinition.ReadAssembly(scanPath); }
                    catch (Exception ex) { Console.Error.WriteLine("READ ERROR " + scanPath + ": " + ex.Message); continue; }
                    foreach (var module in asm.Modules)
                    {
                        foreach (var type in module.GetTypes())
                        {
                            foreach (var method in type.Methods)
                            {
                                if (!method.HasBody) continue;
                                bool callsTr = false;
                                foreach (var ins in method.Body.Instructions)
                                {
                                    if (ins.Operand is MethodReference mr && mr.Name == "TrTextContent") { callsTr = true; break; }
                                }
                                if (!callsTr) continue;
                                foreach (var ins in method.Body.Instructions)
                                {
                                    if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string s0 && s0.Length > 0) set.Add(s0);
                                }
                            }
                        }
                    }
                }
                File.WriteAllLines(args[1], set, new System.Text.UTF8Encoding(false));
                Console.WriteLine("dumped " + set.Count + " literals to " + args[1]);
                return 0;
            }

            if (args.Length >= 1 && args[0] == "--gui-ctors")
            {
                // 枚举 GUIContent 全部构造签名（核对补丁切点）
                var p = @"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEngine\UnityEngine.IMGUIModule.dll";
                var asm = AssemblyDefinition.ReadAssembly(p);
                foreach (var module in asm.Modules)
                {
                    foreach (var type in module.GetTypes())
                    {
                        if (type.FullName != "UnityEngine.GUIContent") continue;
                        foreach (var m in type.Methods)
                        {
                            if (m.Name != ".ctor") continue;
                            var ps = new List<string>();
                            foreach (var par in m.Parameters) ps.Add(par.ParameterType.FullName);
                            Console.WriteLine("ctor(" + string.Join(", ", ps) + ")");
                        }
                    }
                }
                return 0;
            }

            var paths = new List<string>(args);
            if (paths.Count == 0)
            {
                paths.Add(@"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll");
                paths.Add(@"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEditor.dll");
            }

            foreach (var path in paths)
            {
                Console.WriteLine("=== Assembly: " + path);
                AssemblyDefinition asm;
                try { asm = AssemblyDefinition.ReadAssembly(path); }
                catch (Exception ex) { Console.WriteLine("  READ ERROR: " + ex.Message); continue; }

                int typeCount = 0, methodCount = 0, hitCount = 0;
                foreach (var module in asm.Modules)
                {
                    foreach (var type in module.GetTypes())
                    {
                        typeCount++;
                        foreach (var method in type.Methods)
                        {
                            if (!method.HasBody) continue;
                            methodCount++;
                            foreach (var ins in method.Body.Instructions)
                            {
                                if (ins.OpCode != OpCodes.Ldstr) continue;
                                var s = ins.Operand as string;
                                if (s == null) continue;
                                if (Array.IndexOf(Literals, s) >= 0)
                                {
                                    hitCount++;
                                    Console.WriteLine("  HIT [" + hitCount + "]");
                                    Console.WriteLine("    type:     " + type.FullName);
                                    Console.WriteLine("    method:   " + method.FullName);
                                    Console.WriteLine("    signature: " + Describe(method));
                                    Console.WriteLine("    il offset: 0x" + ins.Offset.ToString("x4"));
                                    Console.WriteLine("    literal:  " + s);
                                }
                            }
                        }
                    }
                }
                Console.WriteLine("  scanned types=" + typeCount + " methods=" + methodCount + " hits=" + hitCount);
            }
            return 0;
        }

        private static void Disassemble(string typeName, string methodName)
        {
            var paths = new[]
            {
                @"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll",
                @"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Managed\UnityEditor.dll",
            };
            foreach (var path in paths)
            {
                AssemblyDefinition asm;
                try { asm = AssemblyDefinition.ReadAssembly(path); }
                catch (Exception ex) { Console.WriteLine("READ ERROR " + path + ": " + ex.Message); continue; }
                foreach (var module in asm.Modules)
                {
                    foreach (var type in module.GetTypes())
                    {
                        if (type.FullName != typeName) continue;
                        foreach (var method in type.Methods)
                        {
                            if (methodName != null && method.Name != methodName) continue;
                            if (!method.HasBody) { Console.WriteLine("== " + type.FullName + "::" + method.Name + " (no body)"); continue; }
                            Console.WriteLine("== " + Path2(type.FullName, method.Name) + "  SIG: " + Describe(method) + "  [" + Path.GetFileName(path) + "]");
                            foreach (var local in method.Body.Variables)
                                Console.WriteLine("  local: " + local.Index + " " + local.VariableType.FullName);
                            foreach (var ins in method.Body.Instructions)
                            {
                                string op = ins.OpCode.Name;
                                string operand = "";
                                if (ins.Operand is string s) operand = " \"" + s + "\"";
                                else if (ins.Operand is VariableDefinition v) operand = " local" + v.Index;
                                else if (ins.Operand is FieldDefinition f) operand = " field " + f.DeclaringType.FullName + "::" + f.Name;
                                else if (ins.Operand is PropertyDefinition p) operand = " prop " + p.DeclaringType.FullName + "::" + p.Name;
                                else if (ins.Operand is MethodReference m) operand = " call " + m.FullName;
                                else if (ins.Operand != null) operand = " " + ins.Operand;
                                Console.WriteLine("  " + ins.Offset.ToString("x4") + ": " + op + operand);
                            }
                            Console.WriteLine();
                        }
                    }
                }
            }
        }

        private static string Path2(string t, string m) => t + "::" + m;

        private static string Describe(MethodDefinition m)
        {
            var ps = new List<string>();
            foreach (var p in m.Parameters) ps.Add(p.Name + ": " + p.ParameterType.Name);
            var ret = m.ReturnType.FullName;
            return ret + " " + m.Name + "(" + string.Join(", ", ps) + ")";
        }
    }
}
