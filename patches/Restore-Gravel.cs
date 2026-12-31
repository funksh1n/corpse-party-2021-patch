// Compile with csc /optimize+ /r:Mono.Cecil.dll /r:netstandard.dll
// Arguments: existing Assembly-CSharp.dll and a separate output path.
using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Gravel {
    // Stand-ins for game types, rebound by the installer below.
    class AudioSource {
        public object clip {set{}}
        public int timeSamples {set{}}
        public void PlayScheduled(double t) {}
    }
    class AudioList { public AudioSource audioPlayer_SE02; }
    class SoundPlayerCTRL {
        public AudioList audioList;
        public object[] audioClip_SE;
        public void Audio_VolumeEnvironmentalSePercentage(float volume) {}
        public void CkLoadSe(int n) {}
        public void Audio_PlaySE(int n,int env,int loop) {}
    }
    static double gravelStart, gravelDue, gravelNext, gravelThird;
    static int gravelSeek, gravelNextSeek;

    // Seconds from voice onset, measured against the 3DS recording.
    // Short bursts start partway into SE062. Leave both script pours alone.
    static void StartGravel(SoundPlayerCTRL sound,int voice,double now) {
        gravelDue = 0;
        gravelNext = gravelThird = 0;
        gravelSeek = gravelNextSeek = 0;
        gravelStart = now;
        switch (voice) {
            case 5904: // Second, quieter spill under yamero
                sound.Audio_PlaySE(62,0,0);
                gravelDue = 3.36; gravelSeek = 1580; break;
            case 5907:
                sound.Audio_PlaySE(62,0,0);
                gravelDue = 2.80; gravelSeek = 1570; break;
            case 5903:
                sound.Audio_PlaySE(62,0,0); return;
            case 5905:
                sound.Audio_PlaySE(62,0,0);
                gravelDue = 3.76; gravelSeek = 1580; break;
            case 5906:
                gravelDue = 2.83; gravelSeek = 1340;
                gravelNext = 4.56; gravelNextSeek = 1440; break;
            case 5908:
                gravelDue = 2.39; gravelNext = 5.46; break;
            case 5910:
                gravelDue = 1.02; gravelNext = 4.51; break;
            case 5911:
                gravelDue = 0.13; break;
            case 5912:
                gravelDue = 0.13; gravelNext = 4.01; gravelThird = 8.07; break;
        }
    }

    static void TickGravel(SoundPlayerCTRL sound,double now) {
        if (gravelDue == 0 || now - gravelStart < gravelDue) return;
        if (now - gravelStart < gravelDue + 0.35) {
            if (gravelSeek == 0) sound.Audio_PlaySE(62,0,0);
            else {
                sound.CkLoadSe(62);
                var source = sound.audioList.audioPlayer_SE02;
                source.clip = sound.audioClip_SE[62];
                source.timeSamples = gravelSeek * 48;
                source.PlayScheduled(now);
            }
        }
        gravelDue = gravelNext;
        gravelNext = gravelThird;
        gravelThird = 0;
        gravelSeek = gravelNextSeek;
    }

    // Called after the script starts the environmental loop. Do not edit
    // the SE table or change any other scene using the same sample.
    static void BurialAmbience(SoundPlayerCTRL sound, byte[] script, int pc) {
        if (pc != 192 || (script.Length != 65952 && script.Length != 65984)) return;
        int pos = pc * 8;
        if (script[pos]==15 && script[pos+1]==61 && script[pos+2]==1 && script[pos+3]==1 &&
            script[pos+8]==37 && script[pos+9]==40)
            sound.Audio_VolumeEnvironmentalSePercentage(1f);
    }

    static void Main(string[] args) {
        var game = ModuleDefinition.ReadModule(args[0]);
        var src = ModuleDefinition.ReadModule(typeof(Gravel).Assembly.Location).GetType("Gravel");
        var audio = game.GetType("SoundPlayerCTRL");
        var talk = game.GetType("TalkWindowControl");
        if (audio.Fields.Any(f=>f.Name=="gravelDue")) throw new InvalidOperationException("Already installed");
        var refs = game.GetMemberReferences().OfType<MethodReference>().ToArray();
        var clock = refs.First(r=>r.FullName=="System.Double UnityEngine.AudioSettings::get_dspTime()");
        foreach(var f in src.Fields.Where(f=>f.Name.StartsWith("gravel")))
            audio.Fields.Add(new FieldDefinition(f.Name,FieldAttributes.Assembly|FieldAttributes.Static,game.ImportReference(f.FieldType)));
        var list = audio.NestedTypes.Single(t=>t.Name=="AudioList");
        foreach(var method in src.Methods.Where(x=>x.Name=="StartGravel" || x.Name=="TickGravel" || x.Name=="BurialAmbience").ToArray()) {
            method.Attributes = MethodAttributes.Assembly|MethodAttributes.Static|MethodAttributes.HideBySig;
            method.ReturnType = game.TypeSystem.Void;
            foreach(var p in method.Parameters)
                p.ParameterType = p.Index==0 ? audio : game.ImportReference(p.ParameterType);
            foreach(var v in method.Body.Variables)
                v.VariableType = v.VariableType.Name=="AudioSource" ? list.Fields.Single(f=>f.Name=="audioPlayer_SE02").FieldType : game.ImportReference(v.VariableType);
            foreach(var i in method.Body.Instructions) {
                var field = i.Operand as FieldReference;
                if(field!=null) i.Operand=(field.DeclaringType.Name=="AudioList"?list:audio).Fields.Single(f=>f.Name==field.Name);
                var call = i.Operand as MethodReference;
                if(call!=null) {
                    if(call.DeclaringType.Name=="AudioSource")
                        i.Operand=refs.First(r=>r.DeclaringType.FullName=="UnityEngine.AudioSource" && r.Name==call.Name);
                    else i.Operand=audio.Methods.Single(m=>m.Name==call.Name);
                }
            }
            src.Methods.Remove(method);
            audio.Methods.Add(method);
        }
        var play=talk.Methods.Single(m=>m.Name=="PlayMessageVoice");
        var il=play.Body.GetILProcessor();
        var end=play.Body.Instructions.Last();
        var start=il.Create(OpCodes.Ldsfld,game.GetType("GlobalVariable").Fields.Single(f=>f.Name=="m_SoundPlayerCTRL"));
        il.InsertBefore(end,start);
        il.InsertBefore(end,il.Create(OpCodes.Ldarg_1));
        il.InsertBefore(end,il.Create(OpCodes.Call,clock));
        il.InsertBefore(end,il.Create(OpCodes.Call,audio.Methods.Single(m=>m.Name=="StartGravel")));
        var update=audio.Methods.Single(m=>m.Name=="Update");
        il=update.Body.GetILProcessor();
        end=update.Body.Instructions.Last();
        var tick=il.Create(OpCodes.Ldarg_0);
        foreach(var i in update.Body.Instructions)
            if(i.Operand==end) i.Operand=tick;
        il.InsertBefore(end,tick);
        il.InsertBefore(end,il.Create(OpCodes.Call,clock));
        il.InsertBefore(end,il.Create(OpCodes.Call,audio.Methods.Single(m=>m.Name=="TickGravel")));
        foreach(var m in audio.Methods.Where(x=>x.Name=="Audio_StopVoice").Concat(talk.Methods.Where(x=>
            x.Name=="SetCpEventMessageData" || x.Name=="ReSetControlData" || x.Name=="Termination" ||
            x.Name=="DevRestoreCheckpointDisplay" || x.Name=="MessageEndFunc"))) {
            il=m.Body.GetILProcessor();
            var first=m.Body.Instructions.First();
            il.InsertBefore(first,il.Create(OpCodes.Ldc_R8,0.0));
            il.InsertBefore(first,il.Create(OpCodes.Stsfld,audio.Fields.Single(f=>f.Name=="gravelDue")));
        }
        var control=game.GetType("CpEventControl");
        var run=control.Methods.Single(m=>m.Name=="EventScript_Run");
        var dispatch=run.Body.Instructions.Single(i=>i.OpCode==OpCodes.Call &&
            ((MethodReference)i.Operand).Name=="DispatchHeavenlyPostAudio");
        if(dispatch.Next.OpCode!=OpCodes.Pop || dispatch.Previous.OpCode!=OpCodes.Ldloc_1)
            throw new InvalidOperationException("Unexpected event dispatcher");
        il=run.Body.GetILProcessor();
        var resume=dispatch.Next.Next;
        il.InsertBefore(resume,il.Create(OpCodes.Ldsfld,game.GetType("GlobalVariable").Fields.Single(f=>f.Name=="m_SoundPlayerCTRL")));
        il.InsertBefore(resume,il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(resume,il.Create(OpCodes.Ldfld,control.Fields.Single(f=>f.Name=="ScriptDataArr")));
        il.InsertBefore(resume,il.Create(OpCodes.Ldloc_1));
        il.InsertBefore(resume,il.Create(OpCodes.Call,audio.Methods.Single(m=>m.Name=="BurialAmbience")));
        game.Write(args[1]);
    }
}
