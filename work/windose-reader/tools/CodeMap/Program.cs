using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Windose.Tools.CodeMap;

// Syntax-only map of ILSpy output. It never loads, executes or edits the target assembly.
internal static class Program
{
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

    private static string Clean(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return string.Join(" ", value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static int Line(SyntaxNode node)
    {
        return node.SyntaxTree.GetLineSpan(node.Span).StartLinePosition.Line + 1;
    }

    private static int EndLine(SyntaxNode node)
    {
        return node.SyntaxTree.GetLineSpan(node.Span).EndLinePosition.Line + 1;
    }

    private static string Modifiers(SyntaxTokenList tokens)
    {
        return Clean(string.Join(" ", tokens.Select(t => t.Text)));
    }

    private static string NamespaceOf(SyntaxNode node)
    {
        return string.Join(".", node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
            .Reverse().Select(n => n.Name.ToString()));
    }

    private static string TypeName(BaseTypeDeclarationSyntax type)
    {
        string ns = NamespaceOf(type);
        string local = string.Join("+", type.AncestorsAndSelf().OfType<BaseTypeDeclarationSyntax>()
            .Reverse().Select(t => t.Identifier.Text));
        return string.IsNullOrEmpty(ns) ? local : ns + "." + local;
    }

    private static string ContainingType(BaseTypeDeclarationSyntax type)
    {
        return type.Parent is BaseTypeDeclarationSyntax parent ? TypeName(parent) : "";
    }

    private static string BaseList(BaseTypeDeclarationSyntax type)
    {
        var bases = type.BaseList?.Types.Select(t => Clean(t.Type.ToString())).ToList();
        return bases == null || bases.Count == 0 ? "" : string.Join(",", bases);
    }

    private static string Parameters(BaseParameterListSyntax list)
    {
        if (list == null) return "";
        return "(" + string.Join(", ", list.Parameters.Select(p => Clean(p.ToString()))) + ")";
    }

    private static string ParameterTypes(BaseParameterListSyntax list)
    {
        if (list == null) return "()";
        return "(" + string.Join(",", list.Parameters.Select(p => Clean(p.Type?.ToString() ?? "?"))) + ")";
    }

    private static string TypeKind(BaseTypeDeclarationSyntax type)
    {
        return type switch
        {
            ClassDeclarationSyntax => "class",
            StructDeclarationSyntax => "struct",
            InterfaceDeclarationSyntax => "interface",
            EnumDeclarationSyntax => "enum",
            RecordDeclarationSyntax r => r.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "record struct" : "record",
            _ => type.Kind().ToString()
        };
    }

    private static string ShortMemberName(SyntaxNode node)
    {
        return node switch
        {
            MethodDeclarationSyntax m => m.Identifier.Text,
            ConstructorDeclarationSyntax c => ".ctor",
            DestructorDeclarationSyntax => ".dtor",
            PropertyDeclarationSyntax p => p.Identifier.Text,
            IndexerDeclarationSyntax => "this[]",
            EventDeclarationSyntax e => e.Identifier.Text,
            OperatorDeclarationSyntax o => "operator " + o.OperatorToken.Text,
            ConversionOperatorDeclarationSyntax c => "operator " + c.Type,
            _ => node switch
            {
                FieldDeclarationSyntax f => f.Declaration.Variables.FirstOrDefault()?.Identifier.Text ?? "",
                EventFieldDeclarationSyntax e => e.Declaration.Variables.FirstOrDefault()?.Identifier.Text ?? "",
                _ => ""
            }
        };
    }

    private static void WriteMap(string root, string output)
    {
        Directory.CreateDirectory(output);
        var typeWriter = new StreamWriter(Path.Combine(output, "types.tsv"), false, Utf8);
        var memberWriter = new StreamWriter(Path.Combine(output, "members.tsv"), false, Utf8);
        var callWriter = new StreamWriter(Path.Combine(output, "calls.tsv"), false, Utf8);
        var fileWriter = new StreamWriter(Path.Combine(output, "files.tsv"), false, Utf8);
        var diagnostics = new List<string>();
        try
        {
            typeWriter.WriteLine("fullName\tkind\tnamespace\tcontainingType\tbaseTypes\taccessibility\tfile\tstartLine\tendLine\tlines\tmemberCount");
            memberWriter.WriteLine("type\tkind\tname\tsignature\tmodifiers\tfile\tstartLine\tendLine\tlines");
            callWriter.WriteLine("callerType\tcallerMember\tcallerKind\tcallee\tcalleeName\tcallKind\tfile\tline");
            fileWriter.WriteLine("path\tbytes\tlines\tparseErrors");

            int fileCount = 0, typeCount = 0, memberCount = 0, callCount = 0, errorCount = 0;
            var types = new List<(string FullName, string Namespace, string Kind, string File, int Lines)>();
            foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
                         .OrderBy(p => p, StringComparer.Ordinal))
            {
                string text = File.ReadAllText(file);
                string rel = Path.GetRelativePath(root, file).Replace('\\', '/');
                var tree = CSharpSyntaxTree.ParseText(text,
                    new CSharpParseOptions(LanguageVersion.Preview), path: file);
                var cu = tree.GetCompilationUnitRoot();
                var errors = tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
                errorCount += errors.Count;
                foreach (var error in errors.Take(20))
                    diagnostics.Add(rel + ":" + error.Location.GetLineSpan().StartLinePosition.Line + ": " + error.GetMessage());
                int lineCount = tree.GetText().Lines.Count;
                fileWriter.WriteLine(string.Join("\t", rel, new FileInfo(file).Length, lineCount, errors.Count));
                fileCount++;

                foreach (var type in cu.DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
                {
                    string fullName = TypeName(type);
                    string kind = TypeKind(type);
                    string accessibility = type switch
                    {
                        BaseTypeDeclarationSyntax t => Modifiers(t.Modifiers),
                        _ => ""
                    };
                    int memberCountForType = 0;
                    var callRows = new List<(string Member, string Kind, string Callee, string CalleeName, string CallKind, int Line)>();

                    void AddCalls(SyntaxNode body, string callerMember, string callerKind)
                    {
                        if (body == null) return;
                        foreach (var invocation in body.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
                        {
                            string callee = Clean(invocation.Expression.ToString());
                            if (callee.Length > 240) callee = callee.Substring(0, 240);
                            string calleeName = invocation.Expression switch
                            {
                                MemberAccessExpressionSyntax m => m.Name.Identifier.Text,
                                MemberBindingExpressionSyntax mb => mb.Name.Identifier.Text,
                                IdentifierNameSyntax i => i.Identifier.Text,
                                GenericNameSyntax g => g.Identifier.Text,
                                _ => callee
                            };
                            callRows.Add((callerMember, callerKind, callee, calleeName, "invoke", Line(invocation)));
                        }
                        foreach (var creation in body.DescendantNodesAndSelf().OfType<ObjectCreationExpressionSyntax>())
                        {
                            string callee = Clean(creation.Type.ToString());
                            callRows.Add((callerMember, callerKind, callee, callee, "new", Line(creation)));
                        }
                    }

                    foreach (var member in type.ChildNodes().OfType<MemberDeclarationSyntax>())
                    {
                        if (member is BaseTypeDeclarationSyntax) continue;
                        var rows = new List<(string Name, string Signature, string Modifiers, string Kind)>();
                        switch (member)
                        {
                            case MethodDeclarationSyntax m:
                                rows.Add((m.Identifier.Text + ParameterTypes(m.ParameterList) + (m.TypeParameterList == null ? "" : Clean(m.TypeParameterList.ToString())),
                                    Clean(m.ReturnType + " " + m.Identifier + (m.TypeParameterList == null ? "" : m.TypeParameterList.ToString()) + Parameters(m.ParameterList)),
                                    Modifiers(m.Modifiers), "method"));
                                break;
                            case ConstructorDeclarationSyntax c:
                                rows.Add((".ctor" + ParameterTypes(c.ParameterList),
                                    Clean(c.Identifier + Parameters(c.ParameterList)), Modifiers(c.Modifiers), "constructor"));
                                break;
                            case DestructorDeclarationSyntax d:
                                rows.Add((".dtor()", Clean("~" + d.Identifier + "()"), Modifiers(d.Modifiers), "destructor"));
                                break;
                            case PropertyDeclarationSyntax p:
                                rows.Add((p.Identifier.Text, Clean(p.Type + " " + p.Identifier + " { " + (p.AccessorList == null ? "" : Clean(p.AccessorList.ToString())) + " }"),
                                    Modifiers(p.Modifiers), "property"));
                                break;
                            case IndexerDeclarationSyntax ix:
                                rows.Add(("this[]", Clean(ix.Type + " this[" + Parameters(ix.ParameterList) + "]"), Modifiers(ix.Modifiers), "indexer"));
                                break;
                            case EventDeclarationSyntax ev:
                                rows.Add((ev.Identifier.Text, Clean("event " + ev.Type + " " + ev.Identifier), Modifiers(ev.Modifiers), "event"));
                                break;
                            case OperatorDeclarationSyntax op:
                                rows.Add(("operator" + op.OperatorToken.Text + ParameterTypes(op.ParameterList), Clean(op.ReturnType + " operator " + op.OperatorToken.Text + Parameters(op.ParameterList)), Modifiers(op.Modifiers), "operator"));
                                break;
                            case ConversionOperatorDeclarationSyntax conv:
                                rows.Add(("operator" + Clean(conv.Type.ToString()) + ParameterTypes(conv.ParameterList), Clean("operator " + conv.Type + Parameters(conv.ParameterList)), Modifiers(conv.Modifiers), "operator"));
                                break;
                            case FieldDeclarationSyntax field:
                                foreach (var variable in field.Declaration.Variables)
                                    rows.Add((variable.Identifier.Text, Clean(field.Declaration.Type + " " + variable.Identifier + (variable.Initializer == null ? "" : " = " + variable.Initializer.Value.ToString())), Modifiers(field.Modifiers), "field"));
                                break;
                            case EventFieldDeclarationSyntax eventField:
                                foreach (var variable in eventField.Declaration.Variables)
                                    rows.Add((variable.Identifier.Text, Clean("event " + eventField.Declaration.Type + " " + variable.Identifier), Modifiers(eventField.Modifiers), "event"));
                                break;
                            case EnumMemberDeclarationSyntax enumMember:
                                rows.Add((enumMember.Identifier.Text, Clean(enumMember.Identifier + (enumMember.EqualsValue == null ? "" : " = " + enumMember.EqualsValue.Value.ToString())), "", "enumMember"));
                                break;
                        }

                        foreach (var row in rows)
                        {
                            memberCountForType++;
                            memberCount++;
                            string signature = row.Signature;
                            if (signature.Length > 700) signature = signature.Substring(0, 700) + "…";
                            int start = Line(member), end = EndLine(member);
                            memberWriter.WriteLine(string.Join("\t", fullName, row.Kind,
                                row.Name, signature, row.Modifiers, rel, start, end, end - start + 1));
                            if (member is BaseMethodDeclarationSyntax bm)
                                AddCalls((SyntaxNode)bm.Body ?? bm.ExpressionBody, row.Name, (row.Modifiers.Contains("static") ? "static " : "") + row.Kind);
                            else if (member is PropertyDeclarationSyntax prop)
                                AddCalls((SyntaxNode)prop.ExpressionBody ?? (SyntaxNode)prop.AccessorList ?? prop.Initializer?.Value, row.Name, "property");
                            else if (member is FieldDeclarationSyntax fieldDecl)
                                AddCalls(fieldDecl.Declaration.Variables.FirstOrDefault()?.Initializer?.Value, row.Name, "field");
                            else if (member is EventFieldDeclarationSyntax eventDecl)
                                AddCalls(eventDecl.Declaration.Variables.FirstOrDefault()?.Initializer?.Value, row.Name, "event");
                            else if (member is IndexerDeclarationSyntax idx)
                                AddCalls((SyntaxNode)idx.ExpressionBody ?? idx.AccessorList, "this[]", "indexer");
                        }
                    }
                    typeCount++;
                    types.Add((fullName, NamespaceOf(type), kind, rel, EndLine(type) - Line(type) + 1));
                    typeWriter.WriteLine(string.Join("\t", fullName, kind, NamespaceOf(type), ContainingType(type), BaseList(type), accessibility, rel, Line(type), EndLine(type), EndLine(type) - Line(type) + 1, memberCountForType));
                    foreach (var c in callRows)
                    {
                        callWriter.WriteLine(string.Join("\t", fullName, c.Member, c.Kind, c.Callee, c.CalleeName, c.CallKind, rel, c.Line));
                        callCount++;
                    }
                }
            }
            var summary = new
            {
                generator = "Windose.Tools.CodeMap (Roslyn syntax only)",
                generatedUtc = DateTime.UtcNow.ToString("O"),
                sourceRoot = Path.GetFullPath(root),
                files = fileCount,
                parseErrors = errorCount,
                types = typeCount,
                members = memberCount,
                callSites = callCount,
                namespaces = types.GroupBy(t => t.Namespace).OrderByDescending(g => g.Count()).Take(30).ToDictionary(g => g.Key, g => g.Count())
            };
            File.WriteAllText(Path.Combine(output, "summary.json"), JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }), Utf8);
            File.WriteAllLines(Path.Combine(output, "parse-diagnostics.txt"), diagnostics, Utf8);
            Console.WriteLine(JsonSerializer.Serialize(summary));
        }
        finally
        {
            typeWriter.Dispose();
            memberWriter.Dispose();
            callWriter.Dispose();
            fileWriter.Dispose();
        }
    }

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Utf8;
        if (args.Length != 2)
        {
            Console.Error.WriteLine("usage: CodeMap <decompiled-source-root> <output-dir>");
            return 2;
        }
        WriteMap(args[0], args[1]);
        return 0;
    }
}
