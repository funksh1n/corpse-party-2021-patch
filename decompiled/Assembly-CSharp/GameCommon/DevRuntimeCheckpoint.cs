using System;
using CpClass;

namespace GameCommon;

[Serializable]
public sealed class DevRuntimeCheckpoint
{
    public CpEventSubControl.LocalData LocalData;
    public SCRIPT_EVENT ScriptEvent;
    public float[] ScriptNowPos;
    public float[] ScriptMovePower;
    public TalkWindowControl.Control TalkControl;
    public CpEventMessageData MessageData;
    public int EventCounter;
    public int OldEventCounter;
    public int Phase;
    public int NextPhase;
    public int PhaseCount;
    public int EventPictureIndex = -1;
    public int MessageWindowPaintFlag;
}
