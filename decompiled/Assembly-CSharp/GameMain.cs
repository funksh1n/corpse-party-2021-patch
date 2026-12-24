using System;
using System.Collections;
using GameCommon;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMain : MonoBehaviour
{
    public enum PHASE
    {
        _INIT = 0,
        _INIT_LOAD = 1000,
        _DEBUG_BOOT_MENU = 99000,
        _DEBUG_MENU = 89000,
        _DEBUG_INPUT_TEST = 87000,
        _DEBUG_SOUND_TEST = 86000,
        _DEBUG_SAVE_TEST = 85000,
        _DEBUG_MAP_PAINT_TEST = 84000,
        _DEBUG_EVENT_MESSAGE_TEST = 83000,
        _DEBUG_EVENT_MESSAGE = 82000,
        _DEBUG_2DCHARACTER = 81000,
        _DEBUG_BACKUP_EXTRA_SELECT = 80000,
        _DEBUG_BMP_PAINT = 79000,
        _STAGE_LOGO = 10000,
        _STAGE_TITLE = 11000,
        _STAGE_MAP = 12000,
        _MOVIE_PLAY = 13000,
        _STAFF_ROLL = 39000,
        _BACKUP_CONTROL_LOAD = 40000,
        _BACKUP_CONTROL_SAVE = 41000,
        _BACKUP_CONTROL_CONTINUE_SAVE = 42000,
        _BACKUP_CONTROL_CONTINUE_LOAD = 43000,
        _BACKUP_CONTROL_CONTINUE__SELECT_LOAD = 44000,
        _BACKUP_CONTROL_EXTRA_LOAD = 45000,
        _DEBUG_BACKUP_CONTROL = 49000
    }

    [Serializable]
    public class InstantiateObjectS
    {
        public GameObject MainObj;

        public GameObject SubObj;

        public DebugBootMenu m_DebugBootMenu;

        public DebugMenu m_DebugMenu;

        public DebugInputDataPaint m_DebugInputDataPaint;

        public DebugSoundMenu m_DebugSoundMenu;

        public DebugSaveMenu m_DebugSaveMenu;

        public DebugEventMessage m_DebugEventMessage;

        public DebugEventMessageTest m_DebugEventMessageTest;

        public DebugMapPaint m_DebugMapPaint;

        public LogoControl m_LogoControl;

        public TitleControl m_TitleControl;

        public MapControl m_MapControl;

        public BackUpWindowControl m_BackUpWindowControl;

        public StaffRollControl m_StaffRollControl;

        public Debug2DCharacterTest m_Debug2DCharacterTest;

        public DebugEventBmpPaint m_DebugEventBmpPaint;

        public DebugStockBackUpLoad m_DebugStockBackUpLoad;

        public DebugBackUpWindowControl m_DebugBackUpWindowControl;
    }

    public TextMeshPro m_TextPro;

    public GameObject m_TextProObj;

    public int m_NowPhase;

    public int m_NextNumber;

    public int m_BackUpPhase;

    public PHASE m_OldPhase;

    public PHASE ReturnPhase;

    public bool resetflag;

    public InstantiateObjectS m_InstantiateObjectS;

    public PadInputCTRL.InputJoystick myInputJoystick;

    public BackUpDataFunction backUpDataFunction;

    public SystemBackupData m_SystemBackupData;

    public GameBackupData m_GameBackupData;

    public GameObject m_InfomationWindowControlObj;

    public InfomationWindowControl m_InfomationWindowControl;

    public MovieCTRL m_MovieCTRL;

    public SoundPlayerCTRL m_SoundPlayerCTRL;

    public LineRendererCTRL m_LineRendererCTRL;

    public ScreenshotCTRL m_ScreenshotCTRL;

    public BackUpDataStock m_BackUpDataStock;

    public SystemWindowControl m_SystemWindowControl;

    public BackLogControl m_BackLogControl;

    public CharacterListPaintControl m_CharacterListPaintControl;

    public ConfigControl m_ConfigControl;

    public EndingPaintControl m_EndingPaintControl;

    public FontTranslation m_FontTranslation;

    public CpDataControl m_CpDataControl;

    public TransitionCTRL m_TransitionCTRL;

    public TMP_FontAsset FontJp;

    public TMP_FontAsset FontEn;

    public TMP_FontAsset FontKo;

    public Material m_Material_jp;

    public Material m_Material_en;

    public Material m_Material_ko;

    public Material m_Material_jp_Nomal;

    public Material m_Material_en_Nomal;

    public Material m_Material_ko_Nomal;

    private int init_flag;

    private bool devQuickStart;

    public bool fresh_frame = true;

    private IEnumerator Inisialize_Coroutine()
    {
        GlobalVariable.m_AssetCTRL = null;
        GlobalVariable.Language = 3;
        MyDebugLog.Log_ColorType("Initializing game.", 0);
        OnScreenLog.Initialize(this);
        MyDateTime.Initialization();
        MyDebugLog.SetPaintSpeaker(0);
        GlobalVariable.padinput = new PadInputCTRL();
        MyDebugLog.Log_ColorType("Initializing input.", 0);
        GlobalVariable.padinput.Initialize(1);
        GlobalVariable.m_AssetCTRLTrans = base.transform.Find("Common/AssetCTRL");
        GlobalVariable.m_AssetCTRL = GlobalVariable.m_AssetCTRLTrans.GetComponent<AssetCTRL>();
        MyDebugLog.Log_ColorType("Initializing game data files.", 0);
        GlobalVariable.m_AssetCTRL.Initialize();
        GlobalVariable.m_FontJp = FontJp;
        GlobalVariable.m_FontEn = FontEn;
        GlobalVariable.m_FontKo = FontKo;
        GlobalVariable.m_Material_jp = m_Material_jp;
        GlobalVariable.m_Material_en = m_Material_en;
        GlobalVariable.m_Material_ko = m_Material_ko;
        GlobalVariable.m_Material_jp_Nomal = m_Material_jp_Nomal;
        GlobalVariable.m_Material_en_Nomal = m_Material_en_Nomal;
        GlobalVariable.m_Material_ko_Nomal = m_Material_ko_Nomal;
        MyDebugLog.Log_ColorType("Initializing save files.", 0);
        backUpDataFunction.Initialization();
        while (backUpDataFunction.IsLoading())
        {
            backUpDataFunction.Updata();
            yield return null;
        }
        m_SystemBackupData = new SystemBackupData();
        m_SystemBackupData.flag = 748;
        m_SystemBackupData.config_LanguageType = -1;
        CpCommonFunction.InitializationOption(ref m_SystemBackupData);
        m_SystemBackupData.ChapterOpenFlag[0] = 1;
        m_SystemBackupData.ChapterOpenFlag[20] = 1;
        m_SystemBackupData.ChapterOpenFlag[21] = 1;
        m_SystemBackupData.NewFlag[0] = 1;
        m_SystemBackupData.NewFlag[20] = 1;
        m_SystemBackupData.NewFlag[21] = 1;
        m_GameBackupData = new GameBackupData();
        m_GameBackupData.flag = 748;
        if (backUpDataFunction.Check_System(GameData.savedataFileName[0]) != 2)
        {
            Debug.Log("No system data found.");
            backUpDataFunction.Input_SystemData(m_SystemBackupData);
            backUpDataFunction.Save_SystemData(GameData.savedataFileName[0]);
        }
        else
        {
            Debug.Log("System data seems fine.");
            backUpDataFunction.Load_SystemData(GameData.savedataFileName[0]);
            while (backUpDataFunction.IsLoading())
            {
                backUpDataFunction.Updata();
                yield return null;
            }
            if (!backUpDataFunction.IsLoad_Err())
            {
                backUpDataFunction.Output_SystemData(ref m_SystemBackupData);
            }
            else
            {
                Debug.Log("System data load error.");
                backUpDataFunction.Input_SystemData(m_SystemBackupData);
                backUpDataFunction.Save_SystemData(GameData.savedataFileName[0]);
            }
        }
        backUpDataFunction.Input_GameData(m_GameBackupData);
        GlobalVariable.m_SystemBackupData = m_SystemBackupData;
        GlobalVariable.m_GameBackupData = m_GameBackupData;
        GlobalVariable.backUpDataFunction = backUpDataFunction;
        backUpDataFunction.INIDefaults();
        GlobalVariable.Language = GlobalVariable.m_SystemBackupData.config_LanguageType;
        if (m_SystemBackupData.config_LanguageType == -1)
        {
            GlobalVariable.Language = LanguageSupport.LanguageInspect();
        }
        new SaraSteamGOG().ApplyScreenSettings();
        m_LineRendererCTRL.Initialization();
        GlobalVariable.m_ScreenshotCTRL = m_ScreenshotCTRL;
        GlobalVariable.m_ScreenshotCTRL.Initialization();
        m_SoundPlayerCTRL.Initialize();
        m_SoundPlayerCTRL.Audio_VolumeBGM(m_SystemBackupData.config_BGMVolume);
        m_SoundPlayerCTRL.Audio_VolumeSE(m_SystemBackupData.config_SEVolume);
        m_SoundPlayerCTRL.Audio_VolumeVOICE(m_SystemBackupData.config_VoiceVolume);
        m_SoundPlayerCTRL.Audio_PlayBGM(1, 0);
        GlobalVariable.m_SoundPlayerCTRL = m_SoundPlayerCTRL;
        GameObject original = Resources.Load<GameObject>("Prefab/Sub/InfomationWindowControl");
        m_InfomationWindowControlObj = UnityEngine.Object.Instantiate(original);
        m_InfomationWindowControlObj.transform.SetParent(base.transform);
        m_InfomationWindowControl = m_InfomationWindowControlObj.GetComponent<InfomationWindowControl>();
        m_InfomationWindowControl.Initialization(base.transform);
        GlobalVariable.m_InfomationWindowControl = m_InfomationWindowControl;
        GlobalVariable.m_BackUpDataStock = m_BackUpDataStock;
        GlobalVariable.m_BackUpDataStock.Initialization();
        GlobalVariable.m_SystemWindowControl = m_SystemWindowControl;
        GlobalVariable.m_SystemWindowControl.Initialization();
        GlobalVariable.m_BackLogControl = m_BackLogControl;
        GlobalVariable.m_BackLogControl.Initialization();
        GlobalVariable.m_CharacterListPaintControl = m_CharacterListPaintControl;
        GlobalVariable.m_CharacterListPaintControl.Initialization();
        GlobalVariable.m_ConfigControl = m_ConfigControl;
        GlobalVariable.m_ConfigControl.Initialization();
        GlobalVariable.m_EndingPaintControl = m_EndingPaintControl;
        GlobalVariable.m_EndingPaintControl.Initialization();
        GlobalVariable.m_FontTranslation = m_FontTranslation;
        GlobalVariable.m_FontTranslation.Initialization();
        GlobalVariable.m_CpDataControl = m_CpDataControl;
        GlobalVariable.m_CpDataControl.Initialization();
        GlobalVariable.m_TransitionCTRL = m_TransitionCTRL;
        GlobalVariable.m_TransitionCTRL.Initialization();
        GlobalVariable.m_TransitionCTRL.FadeIdringBlack();
        GlobalVariable.CIRCLE_ENTER = false;
        myInputJoystick = PadInputCTRL.inputJoystick[0];
        devQuickStart = TryLoadDevCheckpointAtStartup();
        m_NowPhase = 0;
        m_OldPhase = devQuickStart ? PHASE._STAGE_MAP : PHASE._INIT;
        ReturnPhase = devQuickStart ? PHASE._STAGE_TITLE : PHASE._DEBUG_BOOT_MENU;
        m_TextProObj.SetActive(value: false);
        init_flag = 1;
        MyDebugLog.Log_ColorType("GameMain\u3000end ", 0);
    }

    private bool TryLoadDevCheckpointAtStartup()
    {
        bool quickStartRequested = false;
        string[] arguments = Environment.GetCommandLineArgs();
        for (int i = 0; i < arguments.Length; i++)
        {
            if (string.Equals(arguments[i], "-devquickstart", StringComparison.OrdinalIgnoreCase))
            {
                quickStartRequested = true;
                break;
            }
        }
        if (!quickStartRequested || backUpDataFunction.Check_Game("CPDEV_CURRENT") != 2)
        {
            return false;
        }
        backUpDataFunction.Load_GameData("CPDEV_CURRENT");
        backUpDataFunction.Output_GameData(ref m_GameBackupData);
        if (m_GameBackupData == null || m_GameBackupData.flag != 748)
        {
            return false;
        }
        GlobalVariable.m_GameBackupData = m_GameBackupData;
        GlobalVariable.CapterNumber = m_GameBackupData.cHAPTER_DATA.lCapNumber;
        GlobalVariable.m_backUpDataLoadFlag = 1;
        GlobalVariable.m_ScreenshotCTRL.SetTextureData(m_GameBackupData.Chapter, m_GameBackupData.ChapterLength);
        GlobalVariable.m_ScreenshotCTRL.SetTexture();
        MapControl.DevQuickStartRequested = true;
        return true;
    }

    private void Start()
    {
        Application.targetFrameRate = 60;
        MyDebugLog.SetPaintLevel(0);
        init_flag = 0;
        StartCoroutine(Inisialize_Coroutine());
    }

    private void OnDestroy()
    {
        if (GlobalVariable.m_AssetCTRL != null)
        {
            GlobalVariable.m_AssetCTRL.MyOnDestroy();
        }
    }

    private void Update()
    {
        int flag = 1;
        if (init_flag != 0)
        {
            GlobalVariable.padinput.Call_JoystickUpdate(flag, fresh_frame);
            fresh_frame = false;
            if (m_InstantiateObjectS != null && m_InstantiateObjectS.m_MapControl != null)
            {
                m_InstantiateObjectS.m_MapControl.DevUpdateTools(m_TextPro, m_TextProObj);
            }
        }
    }

    private void FixedUpdate()
    {
        int flag = 1;
        int num = 0;
        if (init_flag == 0)
        {
            _ = SaraCompileStrings.BuildDesc;
            _ = SaraCompileStrings.BuildString;
            return;
        }
        if (resetflag)
        {
            SceneManager.LoadScene("GameMain");
        }
        GlobalVariable.padinput.Call_JoystickUpdate(flag, fresh_frame);
        fresh_frame = true;
        backUpDataFunction.Updata();
        m_InfomationWindowControl.MyUpdate();
        if (m_SystemWindowControl.MyUpdate() != 0)
        {
            return;
        }
        m_TransitionCTRL.MyUpdate();
        if (m_BackLogControl.MyUpdate() != 0 || m_CharacterListPaintControl.MyUpdate() != 0 || m_ConfigControl.MyUpdate() != 0 || m_EndingPaintControl.MyUpdate() != 0 || m_FontTranslation.MyUpdate() != 0)
        {
            return;
        }
        switch (m_NowPhase)
        {
            case 0:
                m_TextPro.SetText("PHASE._INIT");
                m_NowPhase = 1100;
                m_NextNumber = 0;
                break;
            case 1100:
                m_TextPro.SetText("PHASE._INIT_LOAD +100 BGM AB");
                GlobalVariable.m_AssetCTRL.LoadAssetBundle("BGM/bgmdata", 1);
                m_NowPhase = 1200;
                break;
            case 1200:
                m_TextPro.SetText("PHASE._INIT_LOAD +200 BGM AB");
                if (GlobalVariable.m_AssetCTRL.GetLoadFlag() == 0)
                {
                    m_SoundPlayerCTRL.Audio_BGM_Load();
                    m_NowPhase = 1300;
                }
                break;
            case 1300:
                m_TextPro.SetText("PHASE._INIT_LOAD +300 SE AB");
                GlobalVariable.m_AssetCTRL.LoadAssetBundle("SE/sedata", 1);
                m_NowPhase = 1310;
                break;
            case 1310:
                m_TextPro.SetText("PHASE._INIT_LOAD +310 SE AB");
                if (GlobalVariable.m_AssetCTRL.GetLoadFlag() == 0)
                {
                    m_SoundPlayerCTRL.Audio_SE_Load();
                    m_NowPhase = 1320;
                }
                break;
            case 1320:
                m_TextPro.SetText("PHASE._INIT_LOAD +320 SYSTEMSE AB");
                GlobalVariable.m_AssetCTRL.LoadAssetBundle("SYSSE/syssedata", 1);
                m_NowPhase = 1400;
                break;
            case 1400:
                m_TextPro.SetText("PHASE._INIT_LOAD +400 SYSTEMSE AB");
                if (GlobalVariable.m_AssetCTRL.GetLoadFlag() == 0)
                {
                    m_SoundPlayerCTRL.Audio_SE_Load();
                    m_NowPhase = 1500;
                }
                break;
            case 1500:
                m_TextPro.SetText("PHASE._INIT_LOAD +500");
                if (GlobalVariable.m_AssetCTRL.GetLoadFlag() == 0)
                {
                    GlobalVariable.m_AssetCTRL.LoadAssetBundle("Bustup/bustupdata", 1);
                    m_NowPhase = 1600;
                }
                break;
            case 1600:
                m_TextPro.SetText("PHASE._INIT_LOAD +600 bustupdata AB");
                if (GlobalVariable.m_AssetCTRL.GetLoadFlag() == 0)
                {
                    GlobalVariable.m_AssetCTRL.LoadAssetBundle("Face/facedata", 1);
                    m_NowPhase = 1700;
                }
                break;
            case 1700:
                m_TextPro.SetText("PHASE._INIT_LOAD +700 facedata AB");
                if (GlobalVariable.m_AssetCTRL.GetLoadFlag() == 0)
                {
                    m_NowPhase = 1900;
                }
                break;
            case 1900:
                m_TextPro.SetText("PHASE._INIT_LOAD +900");
                m_NowPhase = 99100;
                GlobalVariable.m_TransitionCTRL.LoadAnimeActive(flag: false);
                m_NowPhase = devQuickStart ? 12100 : 10100;
                break;
            case 10100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Stage/LogoControl");
                m_InstantiateObjectS.MainObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.MainObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_LogoControl = m_InstantiateObjectS.MainObj.GetComponent<LogoControl>();
                m_InstantiateObjectS.m_LogoControl.Initialization();
                GlobalVariable.m_TransitionCTRL.FadeIn();
                m_NowPhase = 10200;
                break;
            }
            case 10200:
                num = m_InstantiateObjectS.m_LogoControl.MyUpdate();
                if (num != 0)
                {
                    m_NowPhase = 10900;
                    GlobalVariable.m_TransitionCTRL.FadeOut();
                    m_NextNumber = num;
                }
                break;
            case 10900:
                if (!GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    m_InstantiateObjectS.m_LogoControl.Termination();
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                    m_NowPhase = 11100;
                    m_OldPhase = PHASE._STAGE_LOGO;
                }
                break;
            case 11100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Stage/TitleControl");
                m_InstantiateObjectS.MainObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.MainObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_TitleControl = m_InstantiateObjectS.MainObj.GetComponent<TitleControl>();
                m_InstantiateObjectS.m_TitleControl.Initialization();
                ReturnPhase = PHASE._STAGE_TITLE;
                GlobalVariable.m_TransitionCTRL.FadeIn();
                m_NowPhase = 11200;
                break;
            }
            case 11200:
                num = m_InstantiateObjectS.m_TitleControl.MyUpdate();
                switch (num)
                {
                    case 1:
                        m_BackUpPhase = m_NowPhase;
                        m_NowPhase = 40100;
                        break;
                    case 2:
                        m_BackUpPhase = m_NowPhase;
                        m_NowPhase = 44100;
                        break;
                    case -1:
                        m_NowPhase = 11900;
                        m_NextNumber = num;
                        GlobalVariable.m_TransitionCTRL.FadeOut();
                        break;
                    default:
                        m_NowPhase = 11900;
                        m_NextNumber = num;
                        GlobalVariable.m_TransitionCTRL.FadeOut();
                        break;
                    case 0:
                        break;
                }
                break;
            case 11900:
                if (!GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    m_InstantiateObjectS.m_TitleControl.Termination();
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                    switch (m_NextNumber)
                    {
                        case -2:
                            m_NowPhase = 13100;
                            break;
                        default:
                            m_NowPhase = 99100;
                            break;
                        case 1:
                            break;
                    }
                    m_OldPhase = PHASE._STAGE_TITLE;
                }
                break;
            case 12100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Stage/MapControl");
                m_InstantiateObjectS.MainObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.MainObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_MapControl = m_InstantiateObjectS.MainObj.GetComponent<MapControl>();
                m_InstantiateObjectS.m_MapControl.Initialization();
                m_NowPhase = 12200;
                break;
            }
            case 12200:
                num = m_InstantiateObjectS.m_MapControl.MyUpdate();
                if (!m_InstantiateObjectS.m_MapControl.IsInit())
                {
                    m_NowPhase = 12300;
                    GlobalVariable.m_TransitionCTRL.FadeIn();
                }
                break;
            case 12300:
                num = m_InstantiateObjectS.m_MapControl.MyUpdate();
                switch (num)
                {
                    case -100:
                        m_BackUpPhase = m_NowPhase;
                        m_NowPhase = 42100;
                        break;
                    case -101:
                        m_BackUpPhase = m_NowPhase;
                        m_NowPhase = 41100;
                        break;
                    case -200:
                        m_BackUpPhase = m_NowPhase;
                        m_NowPhase = 39100;
                        break;
                    default:
                        m_NowPhase = 12900;
                        GlobalVariable.m_TransitionCTRL.FadeOut();
                        m_NextNumber = num;
                        break;
                    case 0:
                        break;
                }
                break;
            case 12900:
                if (!GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    m_InstantiateObjectS.m_MapControl.Termination();
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                    Resources.UnloadUnusedAssets();
                    GC.Collect();
                    m_NowPhase = 99100;
                    m_NowPhase = (int)(ReturnPhase + 100);
                    m_OldPhase = PHASE._STAGE_MAP;
                }
                break;
            case 13100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Stage/MovieCTRL");
                m_InstantiateObjectS.MainObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.MainObj.transform.SetParent(base.transform);
                m_MovieCTRL = m_InstantiateObjectS.MainObj.GetComponent<MovieCTRL>();
                m_MovieCTRL.Initialization();
                GlobalVariable.m_TransitionCTRL.FadeIn();
                m_NowPhase = 13200;
                break;
            }
            case 13200:
                num = m_MovieCTRL.MyUpdate();
                if (num != 0)
                {
                    m_NowPhase = 13900;
                    GlobalVariable.m_TransitionCTRL.FadeOut();
                    m_NextNumber = num;
                }
                break;
            case 13900:
                if (!GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    m_MovieCTRL.Termination();
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                    Resources.UnloadUnusedAssets();
                    GC.Collect();
                    m_NowPhase = 11100;
                    m_OldPhase = PHASE._MOVIE_PLAY;
                }
                break;
            case 39100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Sub/StaffRollControl");
                m_InstantiateObjectS.SubObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.SubObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_StaffRollControl = m_InstantiateObjectS.SubObj.GetComponent<StaffRollControl>();
                m_InstantiateObjectS.m_StaffRollControl.Initialization();
                m_NowPhase = 39200;
                break;
            }
            case 39200:
                if (m_InstantiateObjectS.m_StaffRollControl.MyUpdate() != 0)
                {
                    m_NowPhase = 39900;
                }
                break;
            case 39900:
                m_InstantiateObjectS.m_StaffRollControl.Termination();
                UnityEngine.Object.Destroy(m_InstantiateObjectS.SubObj);
                m_NowPhase = 12300;
                m_OldPhase = PHASE._STAFF_ROLL;
                break;
            case 40100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Sub/BackUpWindowControl");
                m_InstantiateObjectS.SubObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.SubObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_BackUpWindowControl = m_InstantiateObjectS.SubObj.GetComponent<BackUpWindowControl>();
                m_InstantiateObjectS.m_BackUpWindowControl.Initialization();
                m_InstantiateObjectS.m_BackUpWindowControl.SetBackUpMode(1);
                m_NowPhase = 40200;
                break;
            }
            case 40200:
                num = m_InstantiateObjectS.m_BackUpWindowControl.MyUpdate();
                switch (num)
                {
                    case -1:
                        m_NowPhase = 40900;
                        m_NextNumber = num;
                        break;
                    default:
                        m_NowPhase = 40900;
                        m_NextNumber = num;
                        GlobalVariable.m_TransitionCTRL.FadeOut();
                        break;
                    case 0:
                        break;
                }
                break;
            case 40900:
                if (GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    break;
                }
                m_InstantiateObjectS.m_BackUpWindowControl.Termination();
                UnityEngine.Object.Destroy(m_InstantiateObjectS.SubObj);
                m_NowPhase = m_BackUpPhase;
                switch (m_NextNumber)
                {
                    case -1:
                        if (m_NowPhase == 99200)
                        {
                            m_TextProObj.SetActive(value: true);
                        }
                        break;
                    case 1:
                        UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                        m_NowPhase = 12100;
                        m_TextProObj.SetActive(value: false);
                        break;
                    case 2:
                        UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                        m_NowPhase = 12100;
                        m_TextProObj.SetActive(value: false);
                        break;
                }
                m_OldPhase = PHASE._BACKUP_CONTROL_LOAD;
                break;
            case 41100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Sub/BackUpWindowControl");
                m_InstantiateObjectS.SubObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.SubObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_BackUpWindowControl = m_InstantiateObjectS.SubObj.GetComponent<BackUpWindowControl>();
                m_InstantiateObjectS.m_BackUpWindowControl.Initialization();
                m_InstantiateObjectS.m_BackUpWindowControl.SetBackUpMode(2);
                m_NowPhase = 41200;
                break;
            }
            case 41200:
                num = m_InstantiateObjectS.m_BackUpWindowControl.MyUpdate();
                if (num != 0)
                {
                    m_NowPhase = 41900;
                    m_NextNumber = num;
                }
                break;
            case 41900:
                m_InstantiateObjectS.m_BackUpWindowControl.Termination();
                UnityEngine.Object.Destroy(m_InstantiateObjectS.SubObj);
                m_NowPhase = m_BackUpPhase;
                m_OldPhase = PHASE._BACKUP_CONTROL_LOAD;
                break;
            case 42100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Sub/BackUpWindowControl");
                m_InstantiateObjectS.SubObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.SubObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_BackUpWindowControl = m_InstantiateObjectS.SubObj.GetComponent<BackUpWindowControl>();
                m_InstantiateObjectS.m_BackUpWindowControl.Initialization();
                m_InstantiateObjectS.m_BackUpWindowControl.SetBackUpMode(100);
                m_NowPhase = 42200;
                break;
            }
            case 42200:
                num = m_InstantiateObjectS.m_BackUpWindowControl.MyUpdate();
                if (num != 0)
                {
                    m_NowPhase = 42900;
                    m_NextNumber = num;
                }
                break;
            case 42900:
                m_InstantiateObjectS.m_BackUpWindowControl.Termination();
                UnityEngine.Object.Destroy(m_InstantiateObjectS.SubObj);
                m_NowPhase = m_BackUpPhase;
                m_OldPhase = PHASE._BACKUP_CONTROL_CONTINUE_SAVE;
                break;
            case 43100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Sub/BackUpWindowControl");
                m_InstantiateObjectS.SubObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.SubObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_BackUpWindowControl = m_InstantiateObjectS.SubObj.GetComponent<BackUpWindowControl>();
                m_InstantiateObjectS.m_BackUpWindowControl.Initialization();
                m_InstantiateObjectS.m_BackUpWindowControl.SetBackUpMode(101);
                m_NowPhase = 43200;
                break;
            }
            case 43200:
                num = m_InstantiateObjectS.m_BackUpWindowControl.MyUpdate();
                if (num != 0)
                {
                    m_NowPhase = 43900;
                    GlobalVariable.m_TransitionCTRL.FadeOut();
                    m_NextNumber = num;
                }
                break;
            case 43900:
                if (!GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    m_InstantiateObjectS.m_BackUpWindowControl.Termination();
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.SubObj);
                    m_NowPhase = m_BackUpPhase;
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                    m_NowPhase = 12100;
                    m_OldPhase = PHASE._BACKUP_CONTROL_CONTINUE_LOAD;
                }
                break;
            case 44100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Sub/BackUpWindowControl");
                m_InstantiateObjectS.SubObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.SubObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_BackUpWindowControl = m_InstantiateObjectS.SubObj.GetComponent<BackUpWindowControl>();
                m_InstantiateObjectS.m_BackUpWindowControl.Initialization();
                m_InstantiateObjectS.m_BackUpWindowControl.SetBackUpMode(200);
                m_NowPhase = 44200;
                break;
            }
            case 44200:
                num = m_InstantiateObjectS.m_BackUpWindowControl.MyUpdate();
                switch (num)
                {
                    case -1:
                        m_NowPhase = 44900;
                        m_NextNumber = num;
                        break;
                    default:
                        m_NowPhase = 44900;
                        m_NextNumber = num;
                        GlobalVariable.m_TransitionCTRL.FadeOut();
                        break;
                    case 0:
                        break;
                }
                break;
            case 44900:
                if (!GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    m_InstantiateObjectS.m_BackUpWindowControl.Termination();
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.SubObj);
                    m_NowPhase = m_BackUpPhase;
                    switch (m_NextNumber)
                    {
                        case 1:
                            UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                            m_NowPhase = 12100;
                            m_TextProObj.SetActive(value: false);
                            break;
                        case 2:
                            UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                            m_NowPhase = 12100;
                            m_TextProObj.SetActive(value: false);
                            break;
                    }
                    m_OldPhase = PHASE._BACKUP_CONTROL_CONTINUE__SELECT_LOAD;
                }
                break;
            case 45100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Sub/BackUpWindowControl");
                m_InstantiateObjectS.SubObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.SubObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_BackUpWindowControl = m_InstantiateObjectS.SubObj.GetComponent<BackUpWindowControl>();
                m_InstantiateObjectS.m_BackUpWindowControl.Initialization();
                m_InstantiateObjectS.m_BackUpWindowControl.SetBackUpMode(999);
                m_NowPhase = 45200;
                break;
            }
            case 45200:
                num = m_InstantiateObjectS.m_BackUpWindowControl.MyUpdate();
                if (num != 0)
                {
                    m_NowPhase = 45900;
                    GlobalVariable.m_TransitionCTRL.FadeOut();
                    m_NextNumber = num;
                }
                break;
            case 45900:
                if (!GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    m_InstantiateObjectS.m_BackUpWindowControl.Termination();
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.SubObj);
                    m_NowPhase = m_BackUpPhase;
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                    m_NowPhase = 12100;
                    m_OldPhase = PHASE._BACKUP_CONTROL_EXTRA_LOAD;
                }
                break;
            case 49100:
            {
                GameObject original = Resources.Load<GameObject>("Prefab/Sub/DebugBackUpWindowControl");
                m_InstantiateObjectS.SubObj = UnityEngine.Object.Instantiate(original);
                m_InstantiateObjectS.SubObj.transform.SetParent(base.transform);
                m_InstantiateObjectS.m_DebugBackUpWindowControl = m_InstantiateObjectS.SubObj.GetComponent<DebugBackUpWindowControl>();
                m_InstantiateObjectS.m_DebugBackUpWindowControl.Initialization();
                m_InstantiateObjectS.m_DebugBackUpWindowControl.SetBackUpMode(1);
                m_NowPhase = 49200;
                break;
            }
            case 49200:
                num = m_InstantiateObjectS.m_DebugBackUpWindowControl.MyUpdate();
                if (num != 0)
                {
                    m_NowPhase = 49900;
                    m_NextNumber = num;
                    if (m_NextNumber == -2)
                    {
                        GlobalVariable.m_TransitionCTRL.FadeOut();
                    }
                }
                break;
            case 49900:
                if (!GlobalVariable.m_TransitionCTRL.CkFadeRun())
                {
                    m_InstantiateObjectS.m_DebugBackUpWindowControl.Termination();
                    UnityEngine.Object.Destroy(m_InstantiateObjectS.SubObj);
                    m_NowPhase = m_BackUpPhase;
                    switch (m_NextNumber)
                    {
                        case -1:
                            m_TextProObj.SetActive(value: true);
                            break;
                        case -2:
                            UnityEngine.Object.Destroy(m_InstantiateObjectS.MainObj);
                            m_NowPhase = 12100;
                            m_TextProObj.SetActive(value: false);
                            m_NowPhase = m_BackUpPhase;
                            break;
                    }
                    m_OldPhase = PHASE._DEBUG_BACKUP_CONTROL;
                }
                break;
        }
    }
}
