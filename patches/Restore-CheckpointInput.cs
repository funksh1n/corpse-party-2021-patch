// Compile with csc /optimize+ /r:netstandard.dll /r:Mono.Cecil.dll
// Usage: Restore-CheckpointInput.exe input.dll output.dll
using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class CheckpointInput {
    static void Main(string[] args){
        if(args.Length!=2 || System.IO.File.Exists(args[1]))throw new ArgumentException();
        var m=ModuleDefinition.ReadModule(args[0]);
        var map=m.GetType("MapControl");
        var restore=map.Methods.Single(x=>x.Name=="DevRestoreRuntimeCheckpoint");
        var run=map.Methods.Single(x=>x.Name=="EventRun");
        if(map.Fields.Any(x=>x.Name=="confirmAfterRestore"))throw new InvalidOperationException();
        var deadline=new FieldDefinition("confirmAfterRestore",FieldAttributes.Private,m.TypeSystem.Double);
        map.Fields.Add(deadline);
        var clock=m.GetMemberReferences().OfType<MethodReference>().First(x=>x.FullName=="System.Double UnityEngine.AudioSettings::get_dspTime()");
        var il=restore.Body.GetILProcessor();
        // Match the normal CG command when restoring an already visible illustration.
        var loaded=restore.Body.Instructions.Single(i=>i.OpCode==OpCodes.Callvirt && ((MethodReference)i.Operand).Name=="LoadEvent");
        var next=loaded.Next;
        il.InsertBefore(next,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(next,il.Create(OpCodes.Ldfld,map.Fields.Single(f=>f.Name=="m_CpEffectControl")));
        il.InsertBefore(next,il.Create(OpCodes.Ldc_I4_1));
        il.InsertBefore(next,il.Create(OpCodes.Callvirt,m.GetType("CpEffectControl").Methods.Single(x=>x.Name=="FunctionEventBgPaint")));
        // Arm only after successful restoration, so disk time cannot consume the guard.
        next=restore.Body.Instructions.Single(i=>i.OpCode==OpCodes.Call && ((MethodReference)i.Operand).DeclaringType.Name=="DevCheckpointMedia").Next;
        il.InsertBefore(next,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(next,il.Create(OpCodes.Call,clock));
        il.InsertBefore(next,il.Create(OpCodes.Ldc_R8,0.20));
        il.InsertBefore(next,il.Create(OpCodes.Add));
        il.InsertBefore(next,il.Create(OpCodes.Stfld,deadline));
        var filter=new MethodDefinition("FilterRestoredConfirm",MethodAttributes.Private|MethodAttributes.Static,m.TypeSystem.Int32);
        filter.Parameters.Add(new ParameterDefinition(m.TypeSystem.Int32));
        filter.Parameters.Add(new ParameterDefinition(map));
        map.Methods.Add(filter);
        il=filter.Body.GetILProcessor();
        var pass=il.Create(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);il.Emit(OpCodes.Ldfld,deadline);
        il.Emit(OpCodes.Ldc_R8,0.0);il.Emit(OpCodes.Beq,pass);
        il.Emit(OpCodes.Call,clock);il.Emit(OpCodes.Ldarg_1);il.Emit(OpCodes.Ldfld,deadline);
        var clear=il.Create(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Bge,clear);
        il.Emit(OpCodes.Ldc_I4_0);il.Emit(OpCodes.Ret);
        il.Append(clear);il.Emit(OpCodes.Ldc_R8,0.0);il.Emit(OpCodes.Stfld,deadline);
        il.Append(pass);il.Emit(OpCodes.Ret);
        // Only the dialogue confirmation check. Leave skip, selection and menus alone.
        var auto=run.Body.Instructions.Single(i=>i.OpCode==OpCodes.Callvirt && ((MethodReference)i.Operand).Name=="GetAutoNextPage");
        var input=run.Body.Instructions.Last(i=>i.Offset<auto.Offset && i.OpCode==OpCodes.Call && ((MethodReference)i.Operand).Name=="Get_Button");
        if(input.Previous.OpCode!=OpCodes.Ldc_I4_2 || input.Next.OpCode!=OpCodes.Ldc_I4_1)throw new InvalidOperationException();
        il=run.Body.GetILProcessor();
        next=input.Next;
        il.InsertBefore(next,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(next,il.Create(OpCodes.Call,filter));
        m.Write(args[1]);
    }
}
