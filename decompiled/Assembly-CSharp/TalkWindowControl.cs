using System;
using TMPro;
using UnityEngine;

public class TalkWindowControl : MonoBehaviour
{
    [Serializable]
    public class Control
    {
        public bool paintOnFlag;

        public int NowCount;

        public int MaxCount;

        public int WaitCount;

        public int WaitMax;

        public int SelectOnCount;

        public int VoiceNumber;

        public int OriginalTiming;

        public int TimingCount;

        public string Name;

        public string Message;

        public string OriginalMessage;

        public char[] OriginalMessageArr;

        public string[] SelectMessage;

        public int m_WindowPaintFlag;

        public int m_SelectPaintFlag;

        public int m_SelectNumber;

        public int m_AutoNextWait;

        public int m_AutoNextPage;

        public int ExtraVoiceWaitFlag;

        public Control()
        {
            SelectMessage = new string[2];
        }
    }

    public GameObject m_TalkWindowObj;

    public Transform m_EndArrowTrs;

    public Transform m_MessageWindow;

    public Transform m_SelectWindow;

    public Transform m_SelectA;

    public Transform m_SelectB;

    public Animator m_SlectAnimeA;

    public Animator m_SlectAnimeB;

    public Transform m_TextProNameTrs;

    public TextMeshPro m_TextProName;

    public Transform m_TextProMessageTrs;

    public TextMeshPro m_TextProMessage;

    public Transform m_TextProSelectATrs;

    public TextMeshPro m_TextProSelectA;

    public Transform m_TextProSelectBTrs;

    public TextMeshPro m_TextProSelectB;

    public CpEventMessageData m_CpEventMessageData;

    public Control m_Control;

    public CommonStringList voicelist_txt;

    public int LanguageNumber;

    public TMP_FontAsset FontJp;

    public TMP_FontAsset FontEn;

    public void Initialization()
    {
        MyDebugLog.Log_ColorType("TalkWindowControl Initialization", 5);
        GameObject original = Resources.Load<GameObject>("UI/System/TalkWindow");
        m_TalkWindowObj = UnityEngine.Object.Instantiate(original);
        m_TalkWindowObj.transform.SetParent(base.transform);
        m_EndArrowTrs = m_TalkWindowObj.transform.Find("AnmRoot/Window/Arrow");
        m_MessageWindow = m_TalkWindowObj.transform.Find("AnmRoot/Window");
        m_SelectWindow = m_TalkWindowObj.transform.Find("AnmRoot/Dialogue_0");
        m_SelectA = m_TalkWindowObj.transform.Find("AnmRoot/Dialogue_0/objectlist_cursolitem_0");
        m_SelectB = m_TalkWindowObj.transform.Find("AnmRoot/Dialogue_0/objectlist_cursolitem_1");
        m_SlectAnimeA = m_SelectA.GetComponent<Animator>();
        m_SlectAnimeB = m_SelectB.GetComponent<Animator>();
        m_TextProNameTrs = m_TalkWindowObj.transform.Find("AnmRoot/Window/TMP_Name");
        m_TextProName = m_TextProNameTrs.GetComponent<TextMeshPro>();
        m_TextProMessageTrs = m_TalkWindowObj.transform.Find("AnmRoot/Window/TMP_Main");
        m_TextProMessage = m_TextProMessageTrs.GetComponent<TextMeshPro>();
        m_TextProSelectATrs = m_TalkWindowObj.transform.Find("AnmRoot/Dialogue_0/objectlist_cursolitem_0/cursollist_updown_x/fixedlist_fixedtext_xx");
        m_TextProSelectA = m_TextProSelectATrs.GetComponent<TextMeshPro>();
        m_TextProSelectBTrs = m_TalkWindowObj.transform.Find("AnmRoot/Dialogue_0/objectlist_cursolitem_1/cursollist_updown_x/fixedlist_fixedtext_xx");
        m_TextProSelectB = m_TextProSelectBTrs.GetComponent<TextMeshPro>();
        m_CpEventMessageData = new CpEventMessageData();
        m_CpEventMessageData.NameFlag = 0;
        ReSetControlData();
        HideMessageWindow();
        HideSelectWindow();
        LanguageNumber = 0;
    }

    public int MyUpdate()
    {
        IncrementMessage();
        SelectOnWaitFunc();
        return 0;
    }

    public void Termination()
    {
        UnityEngine.Object.Destroy(m_TalkWindowObj);
        m_TalkWindowObj = null;
    }

    public void SetVoiceList(CommonStringList data)
    {
        voicelist_txt = data;
    }

    private void PlayMessageVoice(int voiceNumber)
    {
        string voiceName = voicelist_txt.commonStringData[voiceNumber].Data;
        // The four girls gasp at the knock, but the dialogue only names Mayu's clip.
        if (voiceNumber == 2030 && GlobalVariable.CapterNumber == 0 && voiceName == "MAY_0003")
        {
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("MAY_0003");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("AYU_0023");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("SEI_0002");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("NAO_0004");
            return;
        }
        // The girls' blackout scream is stored as Naomi's voice alone.
        if (voiceNumber == 2596 && GlobalVariable.CapterNumber == 0 && voiceName == "NAO_0000")
        {
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("NAO_0000");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("AYU_0018");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("MAY_0000");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("SEI_0000");
            return;
        }
        // The floor-collapse scream shares Satoshi's cue with an extra chapter.
        if (voiceNumber == 3803 && GlobalVariable.CapterNumber == 0 && voiceName == "SAT_0041")
        {
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("SAT_0041");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("MOR_0008");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("NAO_0027");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("AYU_0070");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("MAY_0023");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("SEI_0018");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("YOS_0016");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("YUI_0024");
            return;
        }
        if (voiceNumber == 2615 && voiceName == "NAO_0022")
        {
            // Chapter 1's 一同「は〜い。」 cue is stored as Naomi's clip;
            // AYU_0066 is the confirmed matching Ayumi response.
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("NAO_0022");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("AYU_0066");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("MAY_0020");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("SAT_0034");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("SEI_0015");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("YOS_0013");
            GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice("YUK_0012");
            return;
        }
        GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice(voiceName);
    }

    public void SetCpEventMessageData(CpEventMessageData _data)
    {
        m_Control.m_WindowPaintFlag = 1;
        MessageWindowActiveFlag(flag: true);
        m_CpEventMessageData = _data;
        ReSetControlData();
        if (_data.TextSpeed == 0)
        {
            switch (GlobalVariable.m_SystemBackupData.config_MessageSpeed)
            {
                case 0:
                    m_Control.WaitCount = 8;
                    m_Control.WaitMax = 8;
                    break;
                case 1:
                    m_Control.WaitCount = 4;
                    m_Control.WaitMax = 4;
                    break;
                case 2:
                    m_Control.WaitCount = 2;
                    m_Control.WaitMax = 2;
                    break;
                case 3:
                    m_Control.WaitCount = 0;
                    m_Control.WaitMax = 0;
                    break;
            }
        }
        else
        {
            m_Control.WaitCount = 1;
            m_Control.WaitMax = 1;
        }
        int num = _data.VoiceNo_low + _data.VoiceNo_high * 256;
        m_Control.VoiceNumber = num;
        m_Control.TimingCount = 1;
        m_Control.OriginalTiming = _data.Timing;
        m_Control.m_AutoNextWait = 0;
        m_Control.m_AutoNextPage = 0;
        if (_data.AutoPage == byte.MaxValue)
        {
            m_Control.m_AutoNextWait = 1;
        }
        else
        {
            m_Control.m_AutoNextWait = _data.AutoPage * 10;
        }
        m_Control.ExtraVoiceWaitFlag = _data.ExtVoice;
        if (num > 0)
        {
            GlobalVariable.m_SoundPlayerCTRL.Audio_StopVoice();
            if (m_Control.OriginalTiming != 2 && m_Control.OriginalTiming != 3 && GlobalVariable.SkipMode == 0)
            {
                PlayMessageVoice(num);
            }
        }
        if (m_Control.WaitMax == 0)
        {
            AllPaintMessage();
        }
    }

    public void SetCpEventSelectData(CpEventMessageData _data)
    {
        m_Control.m_SelectPaintFlag = 1;
        m_SelectWindow.gameObject.SetActive(value: true);
        m_Control.SelectMessage[0] = _data.Message[0];
        m_Control.SelectMessage[1] = _data.Message[1];
        m_TextProSelectA.SetText(m_Control.SelectMessage[0]);
        m_TextProSelectB.SetText(m_Control.SelectMessage[1]);
        SelectAnimeChange(0, 1);
        int num = _data.VoiceNo_low + _data.VoiceNo_high * 256;
        m_Control.VoiceNumber = num;
        m_Control.TimingCount = 0;
        m_Control.OriginalTiming = _data.Timing;
        if (0 < num && num < 65535)
        {
            GlobalVariable.m_SoundPlayerCTRL.Audio_StopVoice();
            if (m_Control.OriginalTiming != 2 && m_Control.OriginalTiming != 3 && GlobalVariable.SkipMode == 0)
            {
                GlobalVariable.m_SoundPlayerCTRL.Audio_PlayVoice(voicelist_txt.commonStringData[num].Data);
            }
        }
    }

    public void HideMessageWindow()
    {
        m_Control.m_WindowPaintFlag = 0;
        MessageWindowActiveFlag(flag: false);
    }

    public void HideSelectWindow()
    {
        if (m_Control.m_SelectPaintFlag == 2)
        {
            m_Control.m_SelectPaintFlag = 3;
        }
        else
        {
            m_Control.m_SelectPaintFlag = 0;
        }
        m_SelectWindow.gameObject.SetActive(value: false);
    }

    public void SetSelectPaintFlagZero()
    {
        m_Control.m_SelectPaintFlag = 0;
    }

    public void MessageWindowActiveFlag(bool flag)
    {
        m_Control.paintOnFlag = flag;
        m_MessageWindow.gameObject.SetActive(flag);
    }

    public void SelectWindowActiveFlag(bool flag)
    {
        m_SelectWindow.gameObject.SetActive(flag);
    }

    public void ReSetControlData()
    {
        m_Control.NowCount = 0;
        m_Control.WaitCount = 2;
        m_Control.WaitMax = 2;
        m_Control.Name = "";
        m_Control.Message = "";
        if (m_CpEventMessageData.NameFlag != 0)
        {
            m_Control.Name = m_CpEventMessageData.Name;
        }
        m_Control.OriginalMessage = m_CpEventMessageData.Message[0] + "\n" + m_CpEventMessageData.Message[1] + "\n" + m_CpEventMessageData.Message[2];
        m_Control.OriginalMessageArr = m_Control.OriginalMessage.ToCharArray();
        m_Control.MaxCount = m_Control.OriginalMessage.Length;
        m_EndArrowTrs.gameObject.SetActive(value: false);
        SetMessage();
    }

    public void IncrementMessage()
    {
        if (!m_Control.paintOnFlag)
        {
            return;
        }
        if (m_Control.ExtraVoiceWaitFlag != 0 && !GlobalVariable.m_SoundPlayerCTRL.Audio_CheckVoicePlaying())
        {
            MyDebugLog.Log_ColorType("IncrementMessage  ExtraVoiceWaitFlag", 6);
            m_Control.ExtraVoiceWaitFlag = 0;
        }
        if (m_Control.m_AutoNextWait > 0)
        {
            m_Control.m_AutoNextWait--;
            if (m_Control.m_AutoNextWait == 0 && 0 < m_Control.VoiceNumber && m_Control.VoiceNumber < 65535 && GlobalVariable.m_SoundPlayerCTRL.Audio_CheckVoicePlaying())
            {
                MyDebugLog.Log_ColorType("IncrementMessage  m_AutoNextWait Audio_CheckVoicePlaying", 6);
                m_Control.m_AutoNextWait = 1;
            }
            if (m_Control.m_AutoNextWait == 0)
            {
                m_Control.m_AutoNextPage = 1;
            }
        }
        m_Control.WaitCount--;
        if (m_Control.WaitCount > 0)
        {
            return;
        }
        m_Control.WaitCount = m_Control.WaitMax;
        if (m_Control.NowCount < m_Control.MaxCount)
        {
            m_Control.NowCount++;
            int startIndex = m_Control.NowCount - 1;
            if (m_Control.OriginalMessage.Substring(startIndex, 1).Contains("\n"))
            {
                if (m_Control.NowCount < m_Control.MaxCount)
                {
                    m_Control.NowCount++;
                }
                m_Control.TimingCount++;
                if (m_Control.OriginalTiming == m_Control.TimingCount && 0 < m_Control.VoiceNumber && m_Control.VoiceNumber < 65535 && GlobalVariable.SkipMode == 0)
                {
                    PlayMessageVoice(m_Control.VoiceNumber);
                }
            }
            m_Control.Message = m_Control.OriginalMessage.Substring(0, m_Control.NowCount);
            SetMessage();
        }
        else
        {
            m_EndArrowTrs.gameObject.SetActive(value: true);
        }
    }

    public void SelectOnWaitFunc()
    {
        if (m_Control.m_SelectPaintFlag == 2)
        {
            m_Control.SelectOnCount--;
            if (m_Control.SelectOnCount <= 0)
            {
                HideSelectWindow();
            }
        }
    }

    public void AllPaintMessage()
    {
        m_Control.WaitCount = 0;
        m_Control.NowCount = m_Control.MaxCount;
        m_Control.Message = m_Control.OriginalMessage.Substring(0, m_Control.NowCount);
        SetMessage();
        m_EndArrowTrs.gameObject.SetActive(value: true);
        if (m_Control.OriginalTiming > m_Control.TimingCount && 0 < m_Control.VoiceNumber && m_Control.VoiceNumber < 65535 && GlobalVariable.SkipMode == 0)
        {
            PlayMessageVoice(m_Control.VoiceNumber);
        }
    }

    public void MessageEndFunc()
    {
        if (0 < m_Control.VoiceNumber && m_Control.VoiceNumber < 65535)
        {
            GlobalVariable.m_SoundPlayerCTRL.Audio_StopVoice();
        }
    }

    public void SetMessage()
    {
        m_Control.Name = m_Control.Name.Replace("・", "&");
        m_TextProName.SetText(m_Control.Name);
        m_Control.Message = m_Control.Message.Replace("㌔", "<sprite=\"Emoji0\" index=0>");
        m_Control.Message = m_Control.Message.Replace("㌘", "<sprite=\"Emoji0\" index=1>");
        m_TextProMessage.SetText(m_Control.Message + " ");
    }

    public void DevRestoreCheckpointDisplay()
    {
        MessageWindowActiveFlag(m_Control.paintOnFlag);
        SetMessage();
        m_EndArrowTrs.gameObject.SetActive(m_Control.NowCount >= m_Control.MaxCount && m_Control.m_WindowPaintFlag != 0);
        if (m_Control.m_SelectPaintFlag != 0)
        {
            m_SelectWindow.gameObject.SetActive(true);
            m_TextProSelectA.SetText(m_Control.SelectMessage[0]);
            m_TextProSelectB.SetText(m_Control.SelectMessage[1]);
        }
        else
        {
            m_SelectWindow.gameObject.SetActive(false);
        }
    }

    public bool IsMessageAllPaint()
    {
        if (m_Control.NowCount < m_Control.MaxCount)
        {
            return false;
        }
        return true;
    }

    public void ReSelectAnimeChange()
    {
        SelectAnimeChange(m_Control.m_SelectNumber, 1);
    }

    public void SelectAnimeChange(int select, int unconditional = 0)
    {
        if (m_Control.m_SelectNumber != select || unconditional != 0)
        {
            switch (select)
            {
                case 0:
                    m_SlectAnimeA.Play("Sel", 0, 0f);
                    m_SlectAnimeB.Play("Idle0", 0, 0f);
                    break;
                case 1:
                    m_SlectAnimeA.Play("Idle0", 0, 0f);
                    m_SlectAnimeB.Play("Sel", 0, 0f);
                    break;
            }
            if (unconditional == 0)
            {
                GlobalVariable.m_SoundPlayerCTRL.Audio_PlaySE(462);
            }
            m_Control.m_SelectNumber = select;
        }
    }

    public void SelectAnimeChangeOn()
    {
        m_Control.m_SelectPaintFlag = 2;
        m_Control.SelectOnCount = 60;
        switch (m_Control.m_SelectNumber)
        {
            case 0:
                m_SlectAnimeA.Play("On", 0, 0f);
                break;
            case 1:
                m_SlectAnimeB.Play("On", 0, 0f);
                break;
        }
    }

    public int GetSelectNumber()
    {
        return m_Control.m_SelectNumber;
    }

    public int GetMessageWindowPaintFlag()
    {
        return m_Control.m_WindowPaintFlag;
    }

    public int GetSelectWindowPaintFlag()
    {
        return m_Control.m_SelectPaintFlag;
    }

    public void SetLanguage(int language)
    {
        if (LanguageNumber != language)
        {
            LanguageNumber = language;
            switch (language)
            {
                case 0:
                    m_TextProName.font = GlobalVariable.m_FontJp;
                    m_TextProName.UpdateFontAsset();
                    m_TextProName.ForceMeshUpdate();
                    m_TextProMessage.font = GlobalVariable.m_FontJp;
                    m_TextProMessage.UpdateFontAsset();
                    m_TextProMessage.ForceMeshUpdate();
                    m_TextProSelectA.font = GlobalVariable.m_FontJp;
                    m_TextProSelectA.UpdateFontAsset();
                    m_TextProSelectA.ForceMeshUpdate();
                    m_TextProSelectB.font = GlobalVariable.m_FontJp;
                    m_TextProSelectB.UpdateFontAsset();
                    m_TextProSelectB.ForceMeshUpdate();
                    break;
                case 1:
                case 3:
                    m_TextProName.font = GlobalVariable.m_FontEn;
                    m_TextProName.UpdateFontAsset();
                    m_TextProName.ForceMeshUpdate();
                    m_TextProMessage.font = GlobalVariable.m_FontEn;
                    m_TextProMessage.UpdateFontAsset();
                    m_TextProMessage.ForceMeshUpdate();
                    m_TextProSelectA.font = GlobalVariable.m_FontEn;
                    m_TextProSelectA.UpdateFontAsset();
                    m_TextProSelectA.ForceMeshUpdate();
                    m_TextProSelectB.font = GlobalVariable.m_FontEn;
                    m_TextProSelectB.UpdateFontAsset();
                    m_TextProSelectB.ForceMeshUpdate();
                    break;
                case 2:
                    m_TextProName.font = GlobalVariable.m_FontKo;
                    m_TextProName.UpdateFontAsset();
                    m_TextProName.ForceMeshUpdate();
                    m_TextProMessage.font = GlobalVariable.m_FontKo;
                    m_TextProMessage.UpdateFontAsset();
                    m_TextProMessage.ForceMeshUpdate();
                    m_TextProSelectA.font = GlobalVariable.m_FontKo;
                    m_TextProSelectA.UpdateFontAsset();
                    m_TextProSelectA.ForceMeshUpdate();
                    m_TextProSelectB.font = GlobalVariable.m_FontKo;
                    m_TextProSelectB.UpdateFontAsset();
                    m_TextProSelectB.ForceMeshUpdate();
                    break;
            }
        }
    }

    public int GetAutoNextPage()
    {
        return m_Control.m_AutoNextPage;
    }

    public int GetExtraVoiceWaitFlag()
    {
        return m_Control.ExtraVoiceWaitFlag;
    }
}
