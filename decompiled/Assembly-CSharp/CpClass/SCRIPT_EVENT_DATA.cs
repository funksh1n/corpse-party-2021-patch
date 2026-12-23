using System;
using UnityEngine;

namespace CpClass;

[Serializable]
public class SCRIPT_EVENT_DATA
{
    public int Alive;

    public int AnimeType;

    public int AnimeCount;

    [NonSerialized]
    public Vector3 NowPos;

    [NonSerialized]
    public Vector3 MovePower;

    public sbyte cWalkFlag;

    public sbyte cWalkWait;

    public sbyte cWalkEndFlag;

    public sbyte pad1;

    public C_GsCpLayoutFace Layout;

    public sbyte EffectNumber;

    public sbyte EffectAnimeCount;

    public sbyte EffectAnimeNumber;

    public sbyte pad2;

    public C_GsCpLayoutFace Effect_Layout;

    public SCRIPT_EVENT_DATA()
    {
        Alive = 0;
        AnimeType = 0;
        AnimeCount = 0;
        NowPos = Vector3.zero;
        Alive = 0;
        Alive = 0;
        Alive = 0;
    }
}
