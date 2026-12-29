using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Mono.Cecil;

// Read-only metadata inventory. Never executes or rewrites the target assembly,
// and never emits method bodies or user-facing string literals.
internal static class Program
{
    private static string Clean(string value)
    {
        return (value ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
    }

    private static string Visibility(TypeDefinition type)
    {
        if (type.IsPublic || type.IsNestedPublic) return "public";
        if (type.IsNestedFamily) return "protected";
        if (type.IsNestedAssembly) return "internal";
        return "private";
    }

    private static string Kind(TypeDefinition type)
    {
        if (type.IsInterface) return "interface";
        if (type.IsEnum) return "enum";
        if (type.IsValueType) return "struct";
        string baseName = type.BaseType == null ? "" : type.BaseType.FullName;
        if (baseName == "System.MulticastDelegate" || baseName == "System.Delegate") return "delegate";
        return "class";
    }

    private static bool IsCompilerGenerated(TypeDefinition type)
    {
        return type.Name.StartsWith("<") ||
            type.CustomAttributes.Any(a => a.AttributeType.Name == "CompilerGeneratedAttribute");
    }

    private static IEnumerable<TypeDefinition> Flatten(IEnumerable<TypeDefinition> types)
    {
        foreach (TypeDefinition type in types)
        {
            yield return type;
            foreach (TypeDefinition nested in Flatten(type.NestedTypes)) yield return nested;
        }
    }

    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }

    public static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("usage: Map.exe <ManagedDir> <Output.tsv>");
            return 2;
        }
        string managed = Path.GetFullPath(args[0]);
        string target = Path.Combine(managed, "Assembly-CSharp.dll");
        string output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        using (var resolver = new DefaultAssemblyResolver())
        {
            resolver.AddSearchDirectory(managed);
            using (var module = ModuleDefinition.ReadModule(target, new ReaderParameters { AssemblyResolver = resolver }))
            {
                var types = Flatten(module.Types).ToList();
                var rows = new List<string>();
                rows.Add(string.Join("\t", new[] {
                    "record", "type", "member", "signature", "details"
                }));
                rows.Add(string.Join("\t", new[] {
                    "HEADER", "Assembly-CSharp.dll", "", "sha256=" + Hash(target),
                    "runtime=" + module.Runtime + "; assembly=" + module.Assembly.FullName + "; bytes=" + new FileInfo(target).Length
                }));
                int fields = 0, methods = 0, properties = 0, events = 0, bodies = 0;
                foreach (TypeDefinition type in types)
                {
                    string name = Clean(type.FullName);
                    bool generated = IsCompilerGenerated(type);
                    rows.Add(string.Join("\t", new[] {
                        "TYPE", name, "", "kind=" + Kind(type) + "; base=" +
                        Clean(type.BaseType == null ? "" : type.BaseType.FullName),
                        "namespace=" + Clean(type.Namespace) + "; visibility=" + Visibility(type) +
                        "; compilerGenerated=" + (generated ? "1" : "0") +
                        "; nestedIn=" + Clean(type.DeclaringType == null ? "" : type.DeclaringType.FullName)
                    }));
                    foreach (FieldDefinition field in type.Fields)
                    {
                        fields++;
                        string fieldDetails = field.IsStatic ? "static" : "instance";
                        if (field.HasConstant) fieldDetails += "; constant=" + Convert.ToString(field.Constant);
                        rows.Add(string.Join("\t", new[] {
                            "FIELD", name, Clean(field.Name), Clean(field.FieldType.FullName),
                            fieldDetails
                        }));
                    }
                    foreach (PropertyDefinition property in type.Properties)
                    {
                        properties++;
                        rows.Add(string.Join("\t", new[] {
                            "PROPERTY", name, Clean(property.Name), Clean(property.PropertyType.FullName),
                            "get=" + (property.GetMethod == null ? "0" : "1") + "; set=" + (property.SetMethod == null ? "0" : "1")
                        }));
                    }
                    foreach (EventDefinition item in type.Events)
                    {
                        events++;
                        rows.Add(string.Join("\t", new[] {
                            "EVENT", name, Clean(item.Name), Clean(item.EventType.FullName),
                            "add=" + (item.AddMethod == null ? "0" : "1") + "; remove=" + (item.RemoveMethod == null ? "0" : "1")
                        }));
                    }
                    foreach (MethodDefinition method in type.Methods)
                    {
                        methods++;
                        int instructionCount = method.HasBody ? method.Body.Instructions.Count : 0;
                        if (method.HasBody) bodies++;
                        rows.Add(string.Join("\t", new[] {
                            "METHOD", name, Clean(method.Name), Clean(method.FullName),
                            "attributes=" + method.Attributes + "; hasBody=" + (method.HasBody ? "1" : "0") +
                            "; instructions=" + instructionCount + "; genericParameters=" + method.GenericParameters.Count +
                            "; compilerControlled=" + (method.IsCompilerControlled ? "1" : "0")
                        }));
                    }
                }
                File.WriteAllLines(output, rows, new UTF8Encoding(false));
                Console.WriteLine("target: {0}", target);
                Console.WriteLine("sha256: {0}", Hash(target));
                Console.WriteLine("types: {0} ({1} top-level, {2} compiler-generated)", types.Count, module.Types.Count, types.Count(IsCompilerGenerated));
                Console.WriteLine("types in ngov3: {0}", types.Count(t => t.Namespace == "ngov3"));
                Console.WriteLine("fields: {0}; properties: {1}; events: {2}; methods: {3} (with body: {4})", fields, properties, events, methods, bodies);
                Console.WriteLine("wrote: {0} ({1} rows)", output, rows.Count);
                return 0;
            }
        }
    }
}
