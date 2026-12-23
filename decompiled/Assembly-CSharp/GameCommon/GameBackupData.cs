using System;
using CpClass;

namespace GameCommon;

[Serializable]
public class GameBackupData
{
    public int flag;

    public int pad1;

    public int pad2;

    public int pad3;

    public int ChapterLength;

    public int Language;

    public int sysPAD1;

    public int sysPAD2;

    public int sysPAD3;

    public int sysPAD4;

    public int sysPAD5;

    public int sysPAD6;

    public GameSystemWork gameSystem;

    public CHAPTER_DATA cHAPTER_DATA;

    public byte[] Chapter;

    public DevRuntimeCheckpoint DevRuntime;

    public GameBackupData()
    {
        flag = 0;
        pad1 = 0;
        pad2 = 0;
        pad3 = 0;
        ChapterLength = 0;
        Language = 0;
        sysPAD1 = 0;
        sysPAD2 = 0;
        sysPAD3 = 0;
        sysPAD4 = 0;
        sysPAD5 = 0;
        sysPAD6 = 0;
        gameSystem = new GameSystemWork();
        cHAPTER_DATA = new CHAPTER_DATA();
        Chapter = new byte[327680];
    }
}
