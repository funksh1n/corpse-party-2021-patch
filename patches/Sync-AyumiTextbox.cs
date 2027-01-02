// Compile with csc /optimize+ /r:netstandard.dll /r:Mono.Cecil.dll
// Apply after Restore-WrongEndStrings and Restore-AyumiScream. Use a new output DLL.
using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class BathroomTiming {
    static double ayumiDeadline;
    static double flashDeadline;
    static double Clock(){return 0;} // bound to AudioSettings.dspTime
    static int Skip(){return 0;} // bound to GlobalVariable.SkipMode

    static void MarkNaomi(string voice){
        // AYU_0150 starts at 2.432 s, audible at 2.495 s. Leave two frames
        // for the following movement command and drawing the text window.
        flashDeadline = 0;
        ayumiDeadline = voice=="NAO_0402" ? Clock()+2.46 : 0;
    }
    // Keep Naomi visible until shortly before the red flashes. The script
    // plays her voice separately, so the ordinary message has no voice wait.
    static int HoldNaomi(int original){
        if(ayumiDeadline==0) return original;
        if(Skip()!=0){ayumiDeadline=0;return original;}
        return Clock()<ayumiDeadline-0.12 ? 1 : original;
    }
    static void ArmAyumiWait(byte[] script,int pc){
        flashDeadline=0;
        if (ayumiDeadline==0 || (pc!=3321 && pc!=3323) ||
            (script.Length!=65952 && script.Length!=65984)) return;
        int start=3316*8;
        if(script[start]!=18 || script[start+1]!=178 || script[start+2]!=11 ||
           script[start+32]!=21 || script[start+40]!=37 || script[start+48]!=21 ||
           script[start+56]!=37 || script[start+57]!=10 || script[start+72]!=10 ||
           script[start+73]!=(script.Length==65984 ? 88 : 38) || script[start+74]!=2) return;
        if(Skip()!=0){ayumiDeadline=0;return;}
        // Preserve the two flash commands, absorbing frame-rate variation
        // in their waits rather than adding another fixed delay.
        flashDeadline=ayumiDeadline-(pc==3321 ? 0.04 : 0);
        if(pc==3323) ayumiDeadline=0;
    }
    static int TickAyumiWait(int count,int step){
        if(flashDeadline==0) return count-step;
        if(Skip()==0 && Clock()<flashDeadline) return 1;
        flashDeadline=0;
        return 0;
    }
    static void Main(string[] args){
        if(args.Length!=2 || System.IO.File.Exists(args[1])) throw new ArgumentException();
        var m=ModuleDefinition.ReadModule(args[0]);
        var map=m.GetType("MapControl");
        var src=ModuleDefinition.ReadModule(typeof(BathroomTiming).Assembly.Location).GetType("BathroomTiming");
        if(map.Methods.Any(x=>x.Name=="TickAyumiWait"))throw new InvalidOperationException();
        var clock=m.GetMemberReferences().First(x=>x.FullName=="System.Double UnityEngine.AudioSettings::get_dspTime()");
        var skip=m.GetType("GlobalVariable").Fields.Single(x=>x.Name=="SkipMode");
        // Never copy compiler-generated delegate caches from the patcher into the game.
        foreach(var f in src.Fields.Where(x=>x.Name=="ayumiDeadline" || x.Name=="flashDeadline"))
            map.Fields.Add(new FieldDefinition(f.Name,FieldAttributes.Private|FieldAttributes.Static,m.ImportReference(f.FieldType)));
        foreach(var h in src.Methods.Where(x=>x.Name=="HoldNaomi" || x.Name=="MarkNaomi" || x.Name=="ArmAyumiWait" || x.Name=="TickAyumiWait").ToArray()){
            h.Attributes=MethodAttributes.Assembly|MethodAttributes.Static;
            h.ReturnType=m.ImportReference(h.ReturnType);
            foreach(var p in h.Parameters)p.ParameterType=m.ImportReference(p.ParameterType);
            foreach(var v in h.Body.Variables)v.VariableType=m.ImportReference(v.VariableType);
            foreach(var i in h.Body.Instructions){
                var f=i.Operand as FieldReference;
                if(f!=null)i.Operand=map.Fields.Single(x=>x.Name==f.Name);
                var c=i.Operand as MethodReference;
                if(c==null)continue;
                if(c.Name=="Clock")i.Operand=clock;
                else if(c.Name=="Skip"){i.OpCode=OpCodes.Ldsfld;i.Operand=skip;}
                else i.Operand=m.ImportReference(c);
            }
            src.Methods.Remove(h);map.Methods.Add(h);
        }
        // Hide Naomi in the same frame that SCRIPT_FADE starts the first red flash.
        // The normal WAIT hide runs later, after the flash is already visible.
        var events=m.GetType("CpEventControl");
        var execute=events.Methods.Single(x=>x.Name=="EventScript_Run");
        var dispatch=execute.Body.Instructions.Single(i=>i.OpCode==OpCodes.Switch &&
            ((Instruction[])i.Operand).Length>50);
        var flash=((Instruction[])dispatch.Operand)[21-5];
        while(flash.OpCode!=OpCodes.Callvirt) flash=flash.Next;
        if(((MethodReference)flash.Operand).Name!="EventScript_SubCall" || flash.Next.OpCode!=OpCodes.Pop)
            throw new InvalidOperationException("Unexpected flash dispatcher");
        var resume=flash.Next.Next;
        foreach(var branch in execute.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget)){
            var dest=(Instruction)branch.Operand;
            if((branch.Offset<resume.Offset)==(dest.Offset<resume.Offset))continue;
            if(branch.OpCode==OpCodes.Brfalse_S)branch.OpCode=OpCodes.Brfalse;
            else if(branch.OpCode==OpCodes.Br_S)branch.OpCode=OpCodes.Br;
            else throw new InvalidOperationException("Unexpected short branch");
        }
        var paint=execute.Body.GetILProcessor();
        Action<Instruction> add=i=>paint.InsertBefore(resume,i);
        add(paint.Create(OpCodes.Ldloc_1));
        add(paint.Create(OpCodes.Ldc_I4,3320));
        add(paint.Create(OpCodes.Bne_Un,resume));
        var script=events.Fields.Single(f=>f.Name=="ScriptDataArr");
        foreach(int offset in new[]{3316*8,3316*8+1,3316*8+2,3320*8+3}){
            add(paint.Create(OpCodes.Ldarg_0));
            add(paint.Create(OpCodes.Ldfld,script));
            add(paint.Create(OpCodes.Ldc_I4,offset));
            add(paint.Create(OpCodes.Ldelem_U1));
            add(paint.Create(OpCodes.Ldc_I4,offset==3316*8?18:offset==3316*8+1?178:offset==3316*8+2?11:2));
            add(paint.Create(OpCodes.Bne_Un,resume));
        }
        add(paint.Create(OpCodes.Ldarg_0));
        add(paint.Create(OpCodes.Ldfld,events.Fields.Single(f=>f.Name=="m_cpEventSubControl")));
        add(paint.Create(OpCodes.Ldfld,m.GetType("CpEventSubControl").Fields.Single(f=>f.Name=="m_TalkWindowControl")));
        add(paint.Create(OpCodes.Callvirt,m.GetType("TalkWindowControl").Methods.Single(x=>x.Name=="HideMessageWindow")));
        var sub=m.GetType("CpEventSubControl").Methods.Single(x=>x.Name=="EventScript_SubCall");
        var voice=sub.Body.Instructions.Single(i=>i.OpCode==OpCodes.Callvirt &&
            ((MethodReference)i.Operand).FullName=="System.Void SoundPlayerCTRL::Audio_PlayVoice(System.String)");
        var il=sub.Body.GetILProcessor();
        il.InsertBefore(voice,il.Create(OpCodes.Dup));
        il.InsertBefore(voice,il.Create(OpCodes.Call,map.Methods.Single(x=>x.Name=="MarkNaomi")));
        // The existing WAIT hook receives both the script and the block index.
        var wait=map.Methods.Single(x=>x.Name=="ScissorsEndingCue");
        il=wait.Body.GetILProcessor();
        var first=wait.Body.Instructions.First();
        il.InsertBefore(first,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(first,il.Create(OpCodes.Ldarg_1));
        il.InsertBefore(first,il.Create(OpCodes.Call,map.Methods.Single(x=>x.Name=="ArmAyumiWait")));
        var run=map.Methods.Single(x=>x.Name=="EventRun");
        var extra=run.Body.Instructions.Single(i=>i.OpCode==OpCodes.Callvirt &&
            ((MethodReference)i.Operand).Name=="GetExtraVoiceWaitFlag");
        il=run.Body.GetILProcessor();
        il.InsertAfter(extra,il.Create(OpCodes.Call,map.Methods.Single(x=>x.Name=="HoldNaomi")));
        var dec=run.Body.Instructions.Single(i=>i.OpCode==OpCodes.Sub && i.Previous.OpCode==OpCodes.Ldc_I4_1 &&
            i.Next.OpCode==OpCodes.Stfld && ((FieldReference)i.Next.Operand).Name=="lWaitCount");
        dec.OpCode=OpCodes.Call;
        dec.Operand=map.Methods.Single(x=>x.Name=="TickAyumiWait");
        if(m.AssemblyReferences.Any(r=>r.Name=="Mono.Cecil" || r.Name==src.Module.Assembly.Name.Name))
            throw new InvalidOperationException("Patcher dependency leaked into game");
        m.Write(args[1]);
    }
}
