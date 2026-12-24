using System;
using CpClass;

namespace GameCommon;

[Serializable]
public sealed class DevRuntimeCheckpoint
{
    public CpEventSubControl.LocalData LocalData;
    public SCRIPT_EVENT ScriptEvent;
    public DevScriptEventDataCheckpoint[] ScriptData;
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

[Serializable]
public sealed class DevScriptEventDataCheckpoint
{
    public int Alive;
    public int AnimeType;
    public int AnimeCount;
    public float NowX;
    public float NowY;
    public float NowZ;
    public float MoveX;
    public float MoveY;
    public float MoveZ;
    public sbyte WalkFlag;
    public sbyte WalkWait;
    public sbyte WalkEndFlag;
    public sbyte Pad1;
    public C_GsCpLayoutFace Layout;
    public sbyte EffectNumber;
    public sbyte EffectAnimeCount;
    public sbyte EffectAnimeNumber;
    public sbyte Pad2;
    public C_GsCpLayoutFace EffectLayout;
}
