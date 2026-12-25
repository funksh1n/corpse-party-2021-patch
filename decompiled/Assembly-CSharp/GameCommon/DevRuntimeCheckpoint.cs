using System;
using CpClass;

namespace GameCommon;

[Serializable]
public sealed class DevRuntimeCheckpoint
{
    [System.Runtime.Serialization.OptionalField]
    public DevCheckpointMedia Media;
    [System.Runtime.Serialization.OptionalField]
    public DevCheckpointPortraits Portraits;
    public CpEventSubControl.LocalData LocalData;
    public DevScriptEventCheckpoint ScriptEvent;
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
public sealed class DevScriptEventCheckpoint
{
    public int lMax, lIndex, lReturnStok;
    public bool bPlayCharacterPaintFlag;
    public int lLightNumber;
    public CpEventList[] List, StockList;
    public int[] StockListCharaNo;
    public int lMaxOld, lIndexOld, lReturnStokOld;
    public CpEventList[] ListOld;
    public DevScriptEventDataCheckpoint[] Data;
    public PtMenber_DATA PtMenber;
    public CHASER_DATA Chaser;
    public int lWaitCount;
    public bool bOldFlag;
    public bool bMoveRunFlag, bEventChainFlag, bDeadNamePaint;
    public int lDeadNameFadeCount;
    public bool bToMovei;
    public DevEffectCheckpoint Effect;
    public int lSelectNumber;
    public INIT_EFFECT_DATA InitEffect;
    public EVENT_BMP_PAINT EventBmp;
    public ITEM_DATA[] Item;
    public ITEM_BMP_PAINT ItemPaint;
    public bool bObjOffFlag;
    public LIMIT_TIME_CK LimitTime;
    public int lToTitleEndCount, lToTitleSubEndCount;
    public bool bToTitle, bClear, bButtonWait, bStaff;
    public C_GsCpLayoutFace Staff_Layout, Next_Layout;
}

[Serializable]
public sealed class DevEffectCheckpoint
{
    public bool BrightnessUsed;
    public float BrightnessNowLevel, BrightnessNextLevel, BrightnessChangeOne;
    public int BrightnessChangeCount;
    public bool FadeUsed;
    public int FadeInOut, FadeCount, FadeType;
    public float FadeOneNumber, FadeTotalNumber;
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
