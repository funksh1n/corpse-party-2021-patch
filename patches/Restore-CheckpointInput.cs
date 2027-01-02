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
        if(map.Fields.Any(x=>x.Name=="confirmAfterRestore"))
            throw new InvalidOperationException("Apply to the DLL before the input timer patch.");
        var il=restore.Body.GetILProcessor();
        // Match the normal CG command when restoring an already visible illustration.
        var loaded=restore.Body.Instructions.Single(i=>i.OpCode==OpCodes.Callvirt && ((MethodReference)i.Operand).Name=="LoadEvent");
        var next=loaded.Next;
        il.InsertBefore(next,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(next,il.Create(OpCodes.Ldfld,map.Fields.Single(f=>f.Name=="m_CpEffectControl")));
        il.InsertBefore(next,il.Create(OpCodes.Ldc_I4_1));
        il.InsertBefore(next,il.Create(OpCodes.Callvirt,m.GetType("CpEffectControl").Methods.Single(x=>x.Name=="FunctionEventBgPaint")));
        // AssetCTRL starts an asynchronous preload of the three event banks
        // and character sprites. Keep the coroutine handle instead of dropping it.
        var assets=m.GetType("AssetCTRL");
        if(assets.Fields.Any(x=>x.Name=="checkpointPreload"))throw new InvalidOperationException();
        var init=assets.Methods.Single(x=>x.Name=="Initialize");
        var start=init.Body.Instructions.Single(i=>i.OpCode==OpCodes.Call &&
            ((MethodReference)i.Operand).Name=="StartCoroutine");
        if(start.Next.OpCode!=OpCodes.Pop || start.Previous.Previous.Previous.OpCode!=OpCodes.Ldarg_0)
            throw new InvalidOperationException("Unexpected asset initialization");
        var preload=new FieldDefinition("checkpointPreload",FieldAttributes.Assembly,
            ((MethodReference)start.Operand).ReturnType);
        assets.Fields.Add(preload);
        il=init.Body.GetILProcessor();
        il.InsertBefore(start.Previous.Previous.Previous,il.Create(OpCodes.Ldarg_0));
        start.Next.OpCode=OpCodes.Stfld;
        start.Next.Operand=preload;

        // Yield the existing coroutine only for a successful quick-start.
        // Resume before phase selection, without repeating the checkpoint read.
        var game=m.GetType("GameMain");
        var iterator=game.NestedTypes.Single(x=>x.Name.StartsWith("<Inisialize_Coroutine>"));
        var move=iterator.Methods.Single(x=>x.Name=="MoveNext");
        var sw=move.Body.Instructions.Single(i=>i.OpCode==OpCodes.Switch);
        var states=(Instruction[])sw.Operand;
        var quick=game.Fields.Single(x=>x.Name=="devQuickStart");
        var global=m.GetType("GlobalVariable").Fields.Single(x=>x.Name=="m_AssetCTRL");
        var state=iterator.Fields.Single(x=>x.Name=="<>1__state");
        var current=iterator.Fields.Single(x=>x.Name=="<>2__current");
        var owner=iterator.Fields.Single(x=>x.Name=="<>4__this");
        next=move.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && i.Operand==quick).Next;
        il=move.Body.GetILProcessor();
        Action<Instruction> add=i=>il.InsertBefore(next,i);
        add(il.Create(OpCodes.Ldarg_0));
        add(il.Create(OpCodes.Ldfld,owner));
        add(il.Create(OpCodes.Ldfld,quick));
        add(il.Create(OpCodes.Brfalse,next));
        add(il.Create(OpCodes.Ldsfld,global));
        add(il.Create(OpCodes.Callvirt,assets.Methods.Single(x=>x.Name=="GetFastLoadEndFlag")));
        add(il.Create(OpCodes.Brtrue,next));
        add(il.Create(OpCodes.Ldarg_0));
        add(il.Create(OpCodes.Ldsfld,global));
        add(il.Create(OpCodes.Ldfld,preload));
        add(il.Create(OpCodes.Stfld,current));
        add(il.Create(OpCodes.Ldarg_0));
        add(il.Create(OpCodes.Ldc_I4,states.Length));
        add(il.Create(OpCodes.Stfld,state));
        add(il.Create(OpCodes.Ldc_I4_1));
        add(il.Create(OpCodes.Ret));
        var resume=il.Create(OpCodes.Ldarg_0);
        add(resume);
        add(il.Create(OpCodes.Ldc_I4_M1));
        add(il.Create(OpCodes.Stfld,state));
        sw.Operand=states.Concat(new[]{resume}).ToArray();
        m.Write(args[1]);
    }
}
