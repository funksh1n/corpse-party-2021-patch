// Compile with csc /optimize+ /r:netstandard.dll /r:Mono.Cecil.dll
// Pass the current Assembly-CSharp.dll and a separate output path.
using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Handoff {
 class CpEventList { public ushort CharaNo; }
 class SCRIPT_EVENT { public CpEventList[] List; }
 class CpEventSubControl {
  public SCRIPT_EVENT m_ScriptEvent;
  public int GetEventNumber(int i){return 0;}
  public int EventScript_SubCall(int op,int[] args){return 0;}
 }
 static int YoshikiHandoff(CpEventSubControl sub,int op,int[] args,byte[] script,int pc){
  if (op==33 && pc==(script.Length==65984?3945:3946) && (script.Length==65952 || script.Length==65984)
      && args[0]==0 && args[1]==48 && script[pc*8+8]==33 && script[pc*8+9]==42) {
   int id=sub.GetEventNumber(0);
   if(id>=0){
    var player=sub.m_ScriptEvent.List[id];
    // Make the normal graphics command reload and reactivate the player.
    if(player.CharaNo==48)player.CharaNo=0;
   }
  }
  return sub.EventScript_SubCall(op,args);
 }
 static void Main(string[] args){
  var m=ModuleDefinition.ReadModule(args[0]);
  var src=ModuleDefinition.ReadModule(typeof(Handoff).Assembly.Location).GetType("Handoff");
  var t=m.GetType("CpEventSubControl");
  var helper=src.Methods.Single(x=>x.Name=="YoshikiHandoff");
  Func<TypeReference,TypeReference> bind=x=>x.DeclaringType!=src?m.ImportReference(x):x.Name==t.Name?t:m.GetType("CpClass."+x.Name);
  helper.Attributes=MethodAttributes.Static|MethodAttributes.Assembly;
  helper.ReturnType=m.TypeSystem.Int32;
  foreach(var p in helper.Parameters)p.ParameterType=bind(p.ParameterType);
  foreach(var v in helper.Body.Variables)v.VariableType=bind(v.VariableType);
  foreach(var i in helper.Body.Instructions){
   var f=i.Operand as FieldReference;
   if(f!=null)i.Operand=bind(f.DeclaringType).Resolve().Fields.Single(y=>y.Name==f.Name);
   var c=i.Operand as MethodReference;
   if(c!=null)i.Operand=t.Methods.Single(y=>y.Name==c.Name);
  }
  src.Methods.Remove(helper);t.Methods.Add(helper);
  var run=m.GetType("CpEventControl").Methods.Single(x=>x.Name=="EventScript_Run");
  var sw=run.Body.Instructions.Single(x=>x.OpCode==OpCodes.Switch && ((Instruction[])x.Operand).Length>50);
  var call=((Instruction[])sw.Operand)[28];
  while(call.OpCode!=OpCodes.Callvirt)call=call.Next;
  if(((MethodReference)call.Operand).Name!="EventScript_SubCall")throw new Exception();
  var il=run.Body.GetILProcessor();
  il.InsertBefore(call,il.Create(OpCodes.Ldarg_0));
  il.InsertBefore(call,il.Create(OpCodes.Ldfld,run.DeclaringType.Fields.Single(x=>x.Name=="ScriptDataArr")));
  il.InsertBefore(call,il.Create(OpCodes.Ldloc_1));
  call.OpCode=OpCodes.Call;call.Operand=helper;
  m.Write(args[1]);
 }
}
