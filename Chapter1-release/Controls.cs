using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Controls {
 static Instruction At(MethodDefinition m,int offset){return m.Body.Instructions.Single(i=>i.Offset==offset);}
 static void Main(){
 using(var a=ModuleDefinition.ReadModule("build/baseline.dll")){
 var map=a.GetType("MapControl");
 Func<string,MethodDefinition> method=name=>map.Methods.Single(m=>m.Name==name);
 Func<string,FieldDefinition> field=name=>map.Fields.Single(f=>f.Name==name);
 Func<string,FieldDefinition> flag=name=>{
 var f=new FieldDefinition(name,FieldAttributes.Private|FieldAttributes.Static,a.TypeSystem.Boolean);
 map.Fields.Add(f);return f;};
 Func<string,MethodDefinition> add=name=>{
 var m=new MethodDefinition(name,MethodAttributes.Private|MethodAttributes.HideBySig,a.TypeSystem.Void);
 map.Methods.Add(m);return m;};
 var classic=flag("showClassicFrame");
 var held=flag("frameKeyHeld");
 var init=method("Initialization");
 var run=method("EventRun");
 var hot=method("DevSaveHotkeys");
 var overlay=method("DevUpdateSaveOverlay");
 var frame=field("m_MapFrame");
 var enabled=field("devShowSaveControls");
 At(method(".cctor"),0).OpCode=OpCodes.Ldc_I4_0;
 At(overlay,0x13).OpCode=OpCodes.Ldc_I4_0;
 foreach(var i in overlay.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr))
 i.Operand=((string)i.Operand).Replace("F9 hide/show and disable","F9 disable tools   |   F2 toggle frame + HUD");
 // Reuse Unity references and the GameObject local from the talk window setup.
 var il=init.Body.GetILProcessor();
 var anchor=At(init,0x82);
 foreach(var i in init.Body.Instructions.Where(i=>i.Offset>=0x37&&i.Offset<=0x5f).ToArray()){
 var copy=Instruction.Create(OpCodes.Nop);
 copy.OpCode=i.OpCode;copy.Operand=i.Operand;
 if(i.Offset==0x37)copy.Operand="UI/Common/MapFrame";
 if(i.Offset==0x49||i.Offset==0x4f)copy.Operand=frame;
 il.InsertBefore(anchor,copy);
 }
 var update=add("ApplyFrameVisibility");
 var u=update.Body.GetILProcessor();
 u.Emit(OpCodes.Ldarg_0);u.Emit(OpCodes.Ldfld,frame);u.Emit(OpCodes.Ldsfld,classic);
 u.Emit(OpCodes.Callvirt,(MethodReference)At(init,0x45a).Operand);u.Emit(OpCodes.Ret);
 il.InsertBefore(anchor,il.Create(OpCodes.Ldarg_0));il.InsertBefore(anchor,il.Create(OpCodes.Call,update));
 // Restore both HUD elements on pause exit and after an event only in classic mode.
 var hud=add("ApplyGameplayHud");
 var h=hud.Body.GetILProcessor();
 foreach(var i in run.Body.Instructions.Where(i=>i.Offset>=0x2bd5&&i.Offset<=0x2bf4).ToArray()){
 if(i.Offset==0x2bdb||i.Offset==0x2bf3){i.OpCode=OpCodes.Ldsfld;i.Operand=classic;}
 var copy=Instruction.Create(OpCodes.Nop);copy.OpCode=i.OpCode;copy.Operand=i.Operand;h.Append(copy);
 }
 h.Emit(OpCodes.Ret);
 var end=method("EventEndFunction");
 var e=end.Body.GetILProcessor();
 e.InsertBefore(At(end,0x32),e.Create(OpCodes.Ldarg_0));
 e.InsertBefore(At(end,0x32),e.Create(OpCodes.Call,hud));
 var toggle=add("PollFrameToggle");
 var t=toggle.Body.GetILProcessor();
 var ret=t.Create(OpCodes.Ret);
 t.Emit(OpCodes.Ldc_I4,283); // Unity KeyCode.F2
 t.Emit(OpCodes.Ldsflda,held);t.Emit(OpCodes.Call,method("DevKeyPressed"));
 t.Emit(OpCodes.Brfalse,ret);
 t.Emit(OpCodes.Ldarg_0);t.Emit(OpCodes.Ldfld,frame);t.Emit(OpCodes.Ldnull);
 t.Emit(OpCodes.Call,(MethodReference)At(overlay,0x1c).Operand);t.Emit(OpCodes.Brtrue,ret);
 t.Emit(OpCodes.Ldsfld,classic);t.Emit(OpCodes.Ldc_I4_0);t.Emit(OpCodes.Ceq);t.Emit(OpCodes.Stsfld,classic);
 t.Emit(OpCodes.Ldarg_0);t.Emit(OpCodes.Call,update);
 t.Emit(OpCodes.Ldarg_0);t.Emit(OpCodes.Ldfld,field("m_lEventRunFlag"));t.Emit(OpCodes.Brtrue,ret);
 t.Emit(OpCodes.Ldarg_0);t.Emit(OpCodes.Ldfld,field("NowMyPhase"));t.Emit(OpCodes.Ldc_I4,13);t.Emit(OpCodes.Bge,ret);
 t.Emit(OpCodes.Ldarg_0);t.Emit(OpCodes.Call,hud);t.Append(ret);
 var keys=hot.Body.GetILProcessor();
 var start=At(hot,0);
 keys.InsertBefore(start,keys.Create(OpCodes.Ldarg_0));keys.InsertBefore(start,keys.Create(OpCodes.Call,toggle));
 // Defer loading checkpoints until tools are enabled, except for explicit quick start.
 var load=add("LoadEnabledCheckpoints");
 var l=load.Body.GetILProcessor();
 var go=l.Create(OpCodes.Ldarg_0);
 l.Emit(OpCodes.Ldsfld,enabled);l.Emit(OpCodes.Brtrue,go);
 l.Emit(OpCodes.Ldsfld,field("DevQuickStartRequested"));l.Emit(OpCodes.Brtrue,go);
 l.Emit(OpCodes.Ret);l.Append(go);l.Emit(OpCodes.Call,method("DevLoadPersistentSaves"));l.Emit(OpCodes.Ret);
 At(init,0x54a).Operand=load;
 keys.InsertBefore(At(hot,0x22),keys.Create(OpCodes.Ldarg_0));
 keys.InsertBefore(At(hot,0x22),keys.Create(OpCodes.Call,load));
 // Merge the small view helper into the game assembly, without adding runtime dependencies.
 using(var src=ModuleDefinition.ReadModule("build/View.dll")){
 var view=src.GetType("View");
 foreach(var f in view.Fields.Where(f=>!f.IsLiteral).ToArray()){
  f.FieldType=a.ImportReference(f.FieldType);
  view.Fields.Remove(f);map.Fields.Add(f);
 }
 foreach(var m in view.Methods.ToArray()){
  m.ReturnType=a.ImportReference(m.ReturnType);
  foreach(var p in m.Parameters)p.ParameterType=a.ImportReference(p.ParameterType);
  foreach(var v in m.Body.Variables)v.VariableType=a.ImportReference(v.VariableType);
  foreach(var handler in m.Body.ExceptionHandlers)if(handler.CatchType!=null)handler.CatchType=a.ImportReference(handler.CatchType);
  view.Methods.Remove(m);map.Methods.Add(m);
  foreach(var i in m.Body.Instructions){
   var f=i.Operand as FieldReference;
   var call=i.Operand as MethodReference;
   if(f!=null)i.Operand=f.DeclaringType.Name=="Links"?field(f.Name):a.ImportReference(f);
   if(call!=null){
    if(call.DeclaringType.Name=="Links")i.Operand=method(call.Name);
    else if(call.DeclaringType!=map && call.DeclaringType!=view)i.Operand=a.ImportReference(call);
   }
   if(i.Operand is TypeReference)i.Operand=a.ImportReference((TypeReference)i.Operand);
  }
 }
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
 emit(code.Create(OpCodes.Call,method("ScissorsEndingCue")));
 emit(code.Create(OpCodes.Stloc,cue));
 emit(code.Create(OpCodes.Ldloc,cue));
 emit(code.Create(OpCodes.Brfalse,beforeWait));
 emit(code.Create(OpCodes.Ldarg_0));
 emit(code.Create(OpCodes.Ldfld,events.Fields.Single(f=>f.Name=="m_cpEventSubControl")));
 emit(code.Create(OpCodes.Ldc_I4,12));
 emit(code.Create(OpCodes.Ldloc,cue));
 emit(code.Create(OpCodes.Callvirt,dispatch));
 emit(code.Create(OpCodes.Pop));
 var late=new MethodDefinition("LateUpdate",MethodAttributes.Private|MethodAttributes.HideBySig,a.TypeSystem.Void);
 a.GetType("GameMain").Methods.Add(late);
 var post=late.Body.GetILProcessor();
 post.Emit(OpCodes.Call,method("FitGameView"));post.Emit(OpCodes.Ret);
 il.InsertBefore(init.Body.Instructions.First(),il.Create(OpCodes.Call,method("ReadOptions")));
 keys.InsertBefore(hot.Body.Instructions[0],keys.Create(OpCodes.Call,method("ReadOptions")));
 var write=method("WriteOptions");
 keys.InsertAfter(At(hot,0x1d),keys.Create(OpCodes.Call,write));
 t.InsertBefore(toggle.Body.Instructions.Single(i=>i.Operand==update),t.Create(OpCodes.Call,write));
 var last=update.Body.Instructions.Last();
 u.InsertBefore(last,u.Create(OpCodes.Ldarg_0));u.InsertBefore(last,u.Create(OpCodes.Ldfld,frame));
 u.InsertBefore(last,u.Create(OpCodes.Call,method("TrackMapFrame")));
 var term=method("Termination").Body.GetILProcessor();
 var begin=term.Body.Instructions.First();
 term.InsertBefore(begin,term.Create(OpCodes.Ldnull));
 term.InsertBefore(begin,term.Create(OpCodes.Call,method("TrackMapFrame")));
 term.InsertBefore(begin,term.Create(OpCodes.Call,method("FitGameView")));
 var order=At(overlay,0x55);order.OpCode=OpCodes.Nop;order.Operand=null;
 order=At(overlay,0x5a);order.OpCode=OpCodes.Call;order.Operand=method("RaisePanel");
 a.Write("build/Controls.dll");
 }
 }
 }
}
