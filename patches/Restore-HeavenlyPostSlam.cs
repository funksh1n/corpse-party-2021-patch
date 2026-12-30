// Compile with csc /optimize+ /r:Mono.Cecil.dll Restore-HeavenlyPostSlam.cs
// Run with the unmodified input path and a separate output DLL path.
using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class RestoreHeavenlyPostSlam {
    // Bind these signatures to the game's definitions when injecting Dispatch.
    class SEData { public float volume; }
    class SoundPlayerCTRL { public SEData[] seData; }
    class GlobalVariable { public static SoundPlayerCTRL m_SoundPlayerCTRL; }
    class CpEventSubControl { public int EventScript_SubCall(int op,int[] args){throw new NotImplementedException();} }

    static int Dispatch(CpEventSubControl sub, int op, int[] args, byte[] script, int pc) {
        // Both ghost attack routes slide two door panels before SE322.
        // The earlier newspaper event uses the same SE302 but different panels.
        if (args[1] != 1 || (script.Length != 65952 && script.Length != 65984))
            return sub.EventScript_SubCall(op,args);
        int pos = pc * 8;
        int slam = pos + (pc == 1524 ? 6 : 7) * 8;
        bool slide = op == 14 && args[0] == 302 &&
            (pc == 1524 || pc == (script.Length == 65984 ? 8193 : 8189)) &&
            script[pos+8] == 33 && script[pos+9] == 11 && script[pos+10] == 134 &&
            script[pos+16] == 33 && script[pos+17] == 12 && script[pos+18] == 134 &&
            script[slam] == 14 && script[slam+1] == 66 && script[slam+2] == 1;
        // Yui's quake starts immediately after vibration and ends before it stops.
        int stop = pos + (pc == 1568 ? 18 : 14) * 8;
        bool quake = op == 15 && args[0] == 307 &&
            (pc == 1568 || pc == (script.Length == 65984 ? 8228 : 8224)) &&
            script[pos-8] == 39 && script[pos-7] == 1 &&
            script[stop] == 15 && script[stop+1] == 51 && script[stop+2] == 1 &&
            script[stop+3] == 0 && script[stop+8] == 39 && script[stop+9] == 0;
        if (!slide && !quake)
            return sub.EventScript_SubCall(op,args);

        // Both PlayOneShot and the environmental mixer read the scale at start.
        // Restore the original value even if the event is skipped or fails.
        var clip = GlobalVariable.m_SoundPlayerCTRL.seData[args[0]];
        float previous = clip.volume;
        try {
            clip.volume = 0.75f;
            return sub.EventScript_SubCall(op,args);
        } finally {
            clip.volume = previous;
        }
    }

    static void Main(string[] args) {
        if (args.Length!=2 || File.Exists(args[1])) throw new ArgumentException("Expected input and new output paths");
        using(var game=ModuleDefinition.ReadModule(args[0]))
        using(var src=ModuleDefinition.ReadModule(typeof(RestoreHeavenlyPostSlam).Assembly.Location)) {
            var owner=game.GetType("CpEventControl");
            var run=owner.Methods.Single(m=>m.Name=="EventScript_Run");
            var call=run.Body.Instructions.Single(i=>i.Offset==0x569);
            var original=call.Operand as MethodReference;
            if(call.OpCode!=OpCodes.Callvirt || original.Name!="EventScript_SubCall" ||
               call.Previous.OpCode!=OpCodes.Ldloc_0 || run.Body.Variables[1].VariableType.FullName!="System.Int32")
                throw new InvalidOperationException("Unexpected or already patched event dispatcher");
            var type=src.GetType("RestoreHeavenlyPostSlam");
            var method=type.Methods.Single(m=>m.Name=="Dispatch");
            method.Name="DispatchHeavenlyPostAudio";
            Func<TypeReference,TypeReference> bind=t=>t.DeclaringType==type
                ? game.GetType(t.Name=="SEData" ? "SoundDataDefine.SEData" : t.Name) : game.ImportReference(t);
            method.ReturnType=bind(method.ReturnType);
            foreach(var p in method.Parameters)p.ParameterType=bind(p.ParameterType);
            foreach(var v in method.Body.Variables)v.VariableType=bind(v.VariableType);
            foreach(var i in method.Body.Instructions){
                var f=i.Operand as FieldReference;
                if(f!=null)i.Operand=((TypeDefinition)bind(f.DeclaringType)).Fields.Single(g=>g.Name==f.Name);
                if(i.Operand is MethodReference){
                    if(((MethodReference)i.Operand).Name!="EventScript_SubCall")throw new InvalidOperationException();
                    i.Operand=original;
                }
            }
            type.Methods.Remove(method);
            owner.Methods.Add(method);
            var il=run.Body.GetILProcessor();
            il.InsertBefore(call,il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(call,il.Create(OpCodes.Ldfld,owner.Fields.Single(f=>f.Name=="ScriptDataArr")));
            il.InsertBefore(call,il.Create(OpCodes.Ldloc_1));
            call.OpCode=OpCodes.Call;
            call.Operand=method;
            game.Write(args[1]);
        }
    }
}
