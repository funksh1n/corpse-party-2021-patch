// Compile with the .NET Framework C# compiler and Mono.Cecil:
// csc /optimize+ /r:Mono.Cecil.dll Restore-WrongEndStrings.cs
// Run beside Mono.Cecil.dll with the Chapter 1 build as input:
// Restore-WrongEndStrings.exe Assembly-CSharp.dll Assembly-CSharp.patched.dll
using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class WrongEndStrings {
 // Called once when a WAIT begins. Match the exact SE126 / WAIT / stop /
 // WAIT / Wrong End 1 sequence in either localized Chapter 1 script.
 public static int[] ScissorsEndingCue(byte[] script,int pc,int[] wait){
  if(pc!=5385 && pc!=5387 && pc!=5390 && pc!=5392)return null;
  int first=pc<5390?5385:5390;
  int p=(first-1)*8;
  if(script.Length<p+40 || script[p]!=15 || script[p+1]!=126 || script[p+2]!=0 ||
     script[p+3]!=1 || script[p+8]!=37 || script[p+9]!=60 || script[p+10]!=0 ||
     script[p+16]!=15 || script[p+17]!=126 || script[p+18]!=0 || script[p+19]!=0 ||
     script[p+21]!=24 || script[p+24]!=37 || script[p+25]!=134 || script[p+26]!=1 ||
     script[p+32]!=51 || script[p+33]!=1)return null;
  // Reference: drops 8.174 s, strings 9.583 s, ending 18.615 s.
  // Include the dispatch ticks between successive non-chained commands.
  if(pc==first){wait[0]=82;return null;}
  wait[0]=541;
  int[] cue=new int[6];
  cue[0]=19;cue[1]=1;cue[4]=120;cue[5]=100;
  return cue;
 }

 static Instruction At(MethodDefinition m,int offset){
  return m.Body.Instructions.Single(i=>i.Offset==offset);
 }
 static void Main(string[] args){
  if(args.Length!=2 || File.Exists(args[1]))
   throw new ArgumentException("Provide an input DLL and a new output path.");
  using(var a=ModuleDefinition.ReadModule(args[0]))
  using(var src=ModuleDefinition.ReadModule(typeof(WrongEndStrings).Assembly.Location)){
   var map=a.GetType("MapControl");
   if(map.Methods.Any(m=>m.Name=="ScissorsEndingCue"))
    throw new InvalidOperationException("Already patched");
   var owner=src.GetType("WrongEndStrings");
   var helper=owner.Methods.Single(m=>m.Name=="ScissorsEndingCue");
   helper.ReturnType=a.ImportReference(helper.ReturnType);
   foreach(var p in helper.Parameters)p.ParameterType=a.ImportReference(p.ParameterType);
   foreach(var v in helper.Body.Variables)v.VariableType=a.ImportReference(v.VariableType);
   foreach(var i in helper.Body.Instructions)
    if(i.Operand is TypeReference)i.Operand=a.ImportReference((TypeReference)i.Operand);
   owner.Methods.Remove(helper);
   map.Methods.Add(helper);
   var events=a.GetType("CpEventControl");
   var execute=events.Methods.Single(m=>m.Name=="EventScript_Run");
   var beforeWait=At(execute,0xdab);
   var dispatch=(MethodReference)At(execute,0xdbc).Operand;
   if(dispatch.Name!="EventScript_SubCall" || beforeWait.OpCode!=OpCodes.Ldarg_0)
    throw new InvalidOperationException("Unexpected event dispatcher");
   var code=execute.Body.GetILProcessor();
   var cue=new VariableDefinition(new ArrayType(a.TypeSystem.Int32));
   execute.Body.Variables.Add(cue);
   // Widen short branches spanning the insertion before adding instructions.
   foreach(var i in execute.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget)){
    var dest=(Instruction)i.Operand;
    if((i.Offset<beforeWait.Offset)==(dest.Offset<beforeWait.Offset))continue;
    i.OpCode=(OpCode)typeof(OpCodes).GetField(i.OpCode.Code.ToString().Replace("_S","")).GetValue(null);
   }
   Action<Instruction> emit=i=>code.InsertBefore(beforeWait,i);
   emit(code.Create(OpCodes.Ldarg_0));
   emit(code.Create(OpCodes.Ldfld,events.Fields.Single(f=>f.Name=="ScriptDataArr")));
   emit(code.Create(OpCodes.Ldloc_1));
   emit(code.Create(OpCodes.Ldloc_0));
   emit(code.Create(OpCodes.Call,helper));
   emit(code.Create(OpCodes.Stloc,cue));
   emit(code.Create(OpCodes.Ldloc,cue));
   emit(code.Create(OpCodes.Brfalse,beforeWait));
   emit(code.Create(OpCodes.Ldarg_0));
   emit(code.Create(OpCodes.Ldfld,events.Fields.Single(f=>f.Name=="m_cpEventSubControl")));
   emit(code.Create(OpCodes.Ldc_I4,12));
   emit(code.Create(OpCodes.Ldloc,cue));
   emit(code.Create(OpCodes.Callvirt,dispatch));
   emit(code.Create(OpCodes.Pop));
   a.Write(args[1]);
  }
 }
}
