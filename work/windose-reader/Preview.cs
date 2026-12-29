using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;

// Offline only. Never load or execute game code, and never write to Managed.
internal sealed class Preview
{
    private readonly ModuleDefinition game;
    private readonly MethodReference readText, cell, dialog, close, ready;
    private const string Marker = "windoseReaderPending";

    private Preview(ModuleDefinition game, ModuleDefinition bridge)
    {
        this.game = game;
        var speech = bridge.GetType("WindoseReader.Speech");
        ready = game.ImportReference(speech.Methods.Single(m => m.Name == "Ready"));
        cell = game.ImportReference(speech.Methods.Single(m => m.Name == "Cell"));
        dialog = game.ImportReference(speech.Methods.Single(m => m.Name == "Dialog"));
        close = game.ImportReference(speech.Methods.Single(m => m.Name == "Close"));
        readText = (MethodReference)game.GetMemberReferences().Single(m =>
            m.FullName == "System.String TMPro.TMP_Text::get_text()");
    }

    private static Instruction[] Calls(MethodDefinition method, string signature)
    {
        return method.Body.Instructions.Where(i => (i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt)
            && ((MethodReference)i.Operand).FullName == signature).ToArray();
    }

    private static void After(ILProcessor il, Instruction anchor, params Instruction[] added)
    {
        foreach (var op in added) { il.InsertAfter(anchor, op); anchor = op; }
    }

    // Read only the heading, not the two following assignments for button labels.
    private void Dialog(string typeName)
    {
        var type = game.GetType(typeName);
        var method = type.Methods.Single(m => m.Name == "OnLanguageChanged" && !m.HasParameters);
        var text = type.Fields.Single(f => f.Name == "_notionText" && f.FieldType.FullName == "TMPro.TMP_Text");
        method.Body.SimplifyMacros();
        var setters = Calls(method, "System.Void TMPro.TMP_Text::set_text(System.String)");
        if (setters.Length != 3 || !method.Body.Instructions.TakeWhile(i => i != setters[0]).Any(i => i.Operand == text))
            throw new InvalidDataException("Unexpected dialog layout: " + typeName);
        var il = method.Body.GetILProcessor();
        After(il, setters[0], il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, text),
            il.Create(OpCodes.Callvirt, readText), il.Create(OpCodes.Call, dialog));
    }

    // Mark the specific cell before setData, not the entire thread: an async
    // continuation can run after other messages, history or choices have loaded.
    private static void Mark(MethodDefinition method, FieldDefinition marker, FieldDefinition isNew, int choiceKind)
    {
        method.Body.SimplifyMacros();
        var sites = Calls(method, "Cysharp.Threading.Tasks.UniTask " + marker.DeclaringType.FullName +
            "::setData(ngov3.JineDrawable,System.Int32)");
        if (sites.Length != (isNew == null ? 1 : 3)) throw new InvalidDataException("Unexpected setData sites");
        var il = method.Body.GetILProcessor();
        var delay = new VariableDefinition(method.Module.TypeSystem.Int32);
        var data = new VariableDefinition(method.Module.GetType("ngov3.JineDrawable"));
        method.Body.Variables.Add(delay);
        method.Body.Variables.Add(data);
        foreach (var site in sites)
        {
            // Preserve the original receiver, value-type drawable and delay.
            if (method.Body.Instructions.Any(i => i.Operand == site ||
                (i.Operand is Instruction[] && ((Instruction[])i.Operand).Contains(site))))
                throw new InvalidDataException("Branch directly to setData");
            il.InsertBefore(site, il.Create(OpCodes.Stloc, delay));
            il.InsertBefore(site, il.Create(OpCodes.Stloc, data));
            il.InsertBefore(site, il.Create(OpCodes.Dup));
            if (isNew != null)
            {
                il.InsertBefore(site, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(site, il.Create(OpCodes.Ldfld, isNew)); // false = history, true = new
            }
            else il.InsertBefore(site, il.Create(OpCodes.Ldc_I4, choiceKind));
            il.InsertBefore(site, il.Create(OpCodes.Stfld, marker));
            il.InsertBefore(site, il.Create(OpCodes.Ldloc, data));
            il.InsertBefore(site, il.Create(OpCodes.Ldloc, delay));
        }
    }

    private void Startup(string name)
    {
        var awake = game.GetType(name).Methods.Single(m => m.Name == "Awake" && !m.HasParameters);
        var il = awake.Body.GetILProcessor();
        il.InsertBefore(awake.Body.Instructions.First(), il.Create(OpCodes.Call, ready));
    }

    private void Jine(string suffix, int choiceKind)
    {
        var view = game.GetType("ngov3.JineView" + suffix);
        var bubble = game.GetType("ngov3.JineCell" + suffix);
        var text = bubble.Fields.Single(f => f.Name == "honbun" && f.FieldType.FullName == "TMPro.TMP_Text");
        var sender = game.GetType("ngov3.JineDrawable").Fields.Single(f => f.Name == "JineUserType");
        var marker = new FieldDefinition(Marker, FieldAttributes.Assembly | FieldAttributes.NotSerialized, game.TypeSystem.Int32);
        bubble.Fields.Add(marker);
        var incoming = view.NestedTypes.Single(t => t.Name.StartsWith("<makeJine>d__"));
        Mark(incoming.Methods.Single(m => m.Name == "MoveNext"), marker,
            incoming.Fields.Single(f => f.Name == "isNew" && f.FieldType.FullName == "System.Boolean"), choiceKind);

        // In the 2D view both AddOptions overloads are async; in the other they are synchronous.
        var options = suffix == "2D"
            ? view.NestedTypes.Where(t => t.Name.StartsWith("<AddOptions>d__")).Select(t => t.Methods.Single(m => m.Name == "MoveNext"))
            : view.Methods.Where(m => m.Name == "AddOptions");
        if (options.Count() != 2) throw new InvalidDataException("Expected two option overloads");
        foreach (var method in options) Mark(method, marker, null, choiceKind);
        var clear = view.Methods.Single(m => m.Name == "clearOptions" && !m.HasParameters);
        var reset = clear.Body.GetILProcessor();
        var start = clear.Body.Instructions.First();
        reset.InsertBefore(start, reset.Create(OpCodes.Ldc_I4, choiceKind));
        reset.InsertBefore(start, reset.Create(OpCodes.Call, close));

        var body = bubble.Methods.Single(m => m.Name == "SetBody" && m.Parameters.Count == 1 &&
            m.Parameters[0].ParameterType.FullName == "ngov3.JineDrawable");
        body.Body.SimplifyMacros();
        var writes = Calls(body, "System.Void TMPro.TMP_Text::set_text(System.String)");
        if (writes.Length != (suffix == "2D" ? 1 : 11)) throw new InvalidDataException("Unexpected SetBody layout");
        var il = body.Body.GetILProcessor();
        foreach (var write in writes)
        {
            // Match the final localized display, not a guessed language or a master table.
            After(il, write, il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, marker), il.Create(OpCodes.Brfalse, write.Next),
                il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, text), il.Create(OpCodes.Callvirt, readText),
                il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldflda, marker), il.Create(OpCodes.Ldarga, body.Parameters[0]),
                il.Create(OpCodes.Ldfld, sender), il.Create(OpCodes.Call, cell));
        }
    }

    private static void ValidateBridge(ModuleDefinition bridge, string managed)
    {
        if (bridge.ModuleReferences.Count != 1 || bridge.ModuleReferences[0].Name != "prism.dll")
            throw new InvalidDataException("Expected only prism.dll");
        Console.WriteLine("PASS: Prism only, no other native imports");
        // Compile with desktop reference metadata but resolve every used API
        // against the game's stripped assemblies, never the desktop fallback.
        foreach (var reference in bridge.AssemblyReferences)
        {
            if (!new[] { "UnityEngine.CoreModule", "UnityEngine.IMGUIModule", "UnityEngine.InputLegacyModule", "UnityEngine.UI", "UnityEngine.UIModule", "UnityEngine.TextRenderingModule", "Unity.TextMeshPro", "mscorlib" }.Contains(reference.Name))
                throw new InvalidDataException("Unexpected dependency: " + reference.Name);
            var resolved = bridge.AssemblyResolver.Resolve(reference);
            if (!String.Equals(Path.GetDirectoryName(resolved.MainModule.FileName), managed, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Not resolved from Managed: " + reference.Name);
        }
        foreach (var type in bridge.GetTypeReferences())
            if (type.Resolve() == null) throw new MissingMemberException(type.FullName);
        foreach (var member in bridge.GetMemberReferences())
            if (member.Resolve() == null) throw new MissingMemberException(member.FullName);
        Console.WriteLine("PASS: {0} reader member references resolved against game libraries", bridge.GetMemberReferences().Count());
    }

    private static void ValidateSurface(ModuleDefinition original, ModuleDefinition image)
    {
        // Cecil FullName alone collides for some generic overloads in this build.
        Func<MethodDefinition, string> key = m => m.FullName + "#" + m.GenericParameters.Count;
        Func<MethodDefinition, int> size = m => m.HasBody ? m.Body.Instructions.Count : -1;
        var before = original.GetTypes().SelectMany(t => t.Methods).ToDictionary(key, size);
        var after = image.GetTypes().SelectMany(t => t.Methods).ToDictionary(key, size);
        var added = image.AssemblyReferences.Select(r => r.Name).Except(original.AssemblyReferences.Select(r => r.Name));
        if (added.Single() != "WindoseReader" || before.Count != after.Count || before.Keys.Except(after.Keys).Any())
            throw new InvalidDataException("Unexpected assembly or method surface");
        var changed = before.Keys.Where(k => before[k] != after[k]).ToArray();
        if (changed.Length != 18 || changed.Any(k => k.Contains("::LoadJine(")))
            throw new InvalidDataException("Unexpected method count or history edit");
        Console.WriteLine("PASS: no missing methods, 18 instruction-count changes, no LoadJine change");
    }

    private static void ValidateImage(ModuleDefinition image)
    {

        var code = image.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody)
            .SelectMany(m => m.Body.Instructions).ToArray();
        var calls = code.Where(i => i.OpCode == OpCodes.Call).Select(i => (MethodReference)i.Operand)
            .Where(m => m.DeclaringType.FullName == "WindoseReader.Speech").ToArray();
        int marks = code.Count(i => i.OpCode == OpCodes.Stfld && ((FieldReference)i.Operand).Name == Marker);
        if (calls.Count(c => c.Name == "Ready") != 2 || calls.Count(c => c.Name == "Dialog") != 6 || calls.Count(c => c.Name == "Cell") != 12 ||
            calls.Count(c => c.Name == "Close") != 2 || calls.Any(c => c.Name == "Page" || c.Name == "Control") ||
            marks != 10 || calls.Any(c => c.Resolve() == null))
            throw new InvalidDataException("Reader call site validation failed");
        Console.WriteLine("PASS: re-read 2 startup sites, 6 dialogs, no menu setter speech, 12 localized text paths, 10 cell markers, 2 option resets");
    }

    private static void ValidateNavigation(ModuleDefinition game, ModuleDefinition bridge)
    {
        var navigation = bridge.GetType("WindoseReader.Navigator");
        var ready = bridge.GetType("WindoseReader.Speech").Methods.Single(m => m.Name == "Ready");
        if (!navigation.Methods.Any(m => m.Name == "LateUpdate") ||
            Calls(ready, "System.Void WindoseReader.Navigator::Install()").Length != 1)
            throw new InvalidDataException("Missing keyboard navigation");
        foreach (var name in new[] { "Boot", "Settings" })
            if (Calls(game.GetType("ngov3." + name).Methods.Single(m => m.Name == "Awake"),
                "System.Void WindoseReader.Speech::Ready()").Length != 1)
                throw new InvalidDataException("Missing startup hook");
        foreach (var entry in new[] {
            "Boot Caution Ok Cancel ChooseDay ChooseUser days Data1 Data2 Data3 StartButton Back NewAccount openControlPanel",
            "StartMenuView _newGameButton _loadGameButton _controllPanelButton _rebootButton _shutDownButton",
            "ControllPanelView _seValueSlider _bgmValueSlider _dismissButton _submitButton",
            "App_LoadDataComponent _NewGame", "DataPrefab _button _label", "JineView _piOptionContent", "JineView2D _piOptionContent"
        })
        {
            var parts = entry.Split(' ');
            var type = game.GetType("ngov3." + parts[0]);
            if (type == null || parts.Skip(1).Any(f => !type.Fields.Any(x => x.Name == f)))
                throw new InvalidDataException("Missing active view binding: " + parts[0]);
        }
        Console.WriteLine("PASS: keyboard navigation installed from both startup sites; game view bindings present");
    }

    public static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception ex) { Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message); return 1; }
    }

    private static int Run(string[] args)
    {
        string managed = Path.GetFullPath(args[0]);
        string output = AppDomain.CurrentDomain.BaseDirectory;
        string[] dialogs = args.Skip(1).Distinct().ToArray();
        if (dialogs.Length != 6 || !File.Exists(Path.Combine(output, "WindoseReader.dll")))
            throw new InvalidDataException("Expected reader and six dialog targets");
        using (var resolver = new DefaultAssemblyResolver())
        {
            resolver.AddSearchDirectory(managed);
            resolver.AddSearchDirectory(output);
            var parameters = new ReaderParameters { AssemblyResolver = resolver };
            using (var bridge = ModuleDefinition.ReadModule(Path.Combine(output, "WindoseReader.dll"), parameters))
            using (var game = ModuleDefinition.ReadModule(Path.Combine(managed, "Assembly-CSharp.dll"), parameters))
            using (var buffer = new MemoryStream())
            {
                if (game.Assembly.Name.HasPublicKey || game.AssemblyReferences.Any(a => a.Name == "WindoseReader"))
                    throw new InvalidDataException("Not a supported clean input");
                ValidateBridge(bridge, managed);
                var preview = new Preview(game, bridge);
                foreach (var target in dialogs) preview.Dialog(target);
                preview.Startup("ngov3.Boot");
                preview.Startup("ngov3.Settings");
                preview.Jine("", 2);
                preview.Jine("2D", 3);
                game.Write(buffer);
                buffer.Position = 0;
                using (var check = ModuleDefinition.ReadModule(buffer, parameters))
                using (var original = ModuleDefinition.ReadModule(Path.Combine(managed, "Assembly-CSharp.dll"), parameters))
                {
                    ValidateNavigation(check, bridge);
                    ValidateImage(check);
                    ValidateSurface(original, check);
                }
                // Intentionally not a loadable filename or a game installation path.
                File.WriteAllBytes(Path.Combine(output, "Assembly-CSharp.dll.preview"), buffer.ToArray());
            }
        }
        return 0;
    }
}
