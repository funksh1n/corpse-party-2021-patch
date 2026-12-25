using System;
using UnityEngine;

namespace GameCommon;

[Serializable]
public sealed class DevCheckpointMedia
{
    public int Shake, Track, MusicSample, IntroSample, LoopId, LoopSample, AmbientSample, PointSample;
    public float ShakeTime, ShakeScale, MusicLevel, AmbientLevel, LoopLevel;
    public bool Repeat;
    public int Fade, Reserved;
    public float FadeTime, FadeElapsed, FadeVolume;

    private static int Position(AudioSource source)
    {
        return source != null && source.isPlaying && source.clip != null ? source.timeSamples : -1;
    }

    public static DevCheckpointMedia Capture(MapControl map)
    {
        var fx = map.m_CpEffectControl;
        var sound = GlobalVariable.m_SoundPlayerCTRL;
        var a = sound.audioList;
        return new DevCheckpointMedia {
            Shake = fx.EarthquakeFlag, ShakeTime = fx.EarthquakeTime, ShakeScale = fx.EarthquakeScale,
            Track = sound.GetPlayBGMNumber(), Repeat = a.audioPlayer_BGM.loop,
            MusicSample = Position(a.audioPlayer_BGM), IntroSample = Position(a.audioPlayer_BGMIntro),
            MusicLevel = sound.m_VolumeData.BGMPercentage,
            AmbientLevel = sound.m_VolumeData.EnvironmentalSEPercentage,
            LoopLevel = sound.m_VolumeData.LoopSEPercentage,
            Fade = sound.fadeMode, Reserved = sound.fadeReservedBGM, FadeTime = sound.fadeTime,
            FadeElapsed = sound.fadeTimeCount, FadeVolume = sound.fadeVolume,
            LoopId = sound.LoopSeNo, LoopSample = Position(a.audioPlayer_LoopSE),
            AmbientSample = Position(a.audioPlayer_EnvironmentalSE), PointSample = Position(a.audioPlayer_POINT_BGM)
        };
    }

    private static void ReadyEffect(SoundPlayerCTRL sound, int id)
    {
        if (id <= 0 || id >= sound.se_flag.Length) return;
        sound.se_flag[id] = true;
        sound.se_timer[id] = 0f;
    }

    // Only for developer loads. Run before the base save starts its own audio.
    public static void Reset(MapControl map)
    {
        map.m_CpEffectControl.SetEarthquakeFlag(0);
        var sound = GlobalVariable.m_SoundPlayerCTRL;
        var a = sound.audioList;
        sound.Audio_StopBGM();
        sound.Audio_StopPointBGM();
        sound.Audio_StopVoice();
        if (a.audioPlayer_VOICEBATTLELEFT != null) a.audioPlayer_VOICEBATTLELEFT.Stop();
        if (a.audioPlayer_VOICEBATTLERIGHT != null) a.audioPlayer_VOICEBATTLERIGHT.Stop();
        if (a.audioPlayer_ECHO != null) a.audioPlayer_ECHO.Stop();
        sound.Audio_StopSE(0);
        for (int i = 2; i <= 5; i++) sound.Audio_StopSE(i);
        if (sound.fadeMode != 0)
        {
            a.audioPlayer_BGM.volume = sound.fadeVolume;
            a.audioPlayer_BGMIntro.volume = sound.fadeVolume;
            sound.fadeMode = 0;
        }
        sound.duckingFlagSE = 0;
        sound.Audio_VolumeBGM(sound.m_VolumeData.BGMLevel);
        sound.Audio_VolumeBGMPercentage(1f);
        ReadyEffect(sound, GlobalVariable.m_GameBackupData.cHAPTER_DATA.nSeNumber);
    }

    private static void Seek(AudioSource source, int sample)
    {
        if (sample >= 0 && source != null && source.clip != null && sample < source.clip.samples)
            source.timeSamples = sample;
    }

    public static void Restore(MapControl map, DevCheckpointMedia saved)
    {
        // Legacy checkpoints rely on the track IDs restored by _BACKUP_LOAD.
        if (saved == null) return;
        var fx = map.m_CpEffectControl;
        fx.SetEarthquakeFlag(saved.Shake);
        fx.EarthquakeTime = saved.ShakeTime;
        fx.EarthquakeScale = saved.ShakeScale;
        var sound = GlobalVariable.m_SoundPlayerCTRL;
        var a = sound.audioList;
        sound.Audio_VolumeBGMPercentage(saved.MusicLevel);
        if (saved.LoopId > 0 && saved.LoopId < sound.se_flag.Length && saved.LoopSample >= 0)
        {
            ReadyEffect(sound, saved.LoopId);
            sound.Audio_PlaySE(saved.LoopId, 0, 1);
            Seek(a.audioPlayer_LoopSE, saved.LoopSample);
            sound.Audio_VolumeLoopSePercentage(saved.LoopLevel);
        }
        if (saved.AmbientSample >= 0)
        {
            Seek(a.audioPlayer_EnvironmentalSE, saved.AmbientSample);
            sound.Audio_VolumeEnvironmentalSePercentage(saved.AmbientLevel);
        }
        Seek(a.audioPlayer_POINT_BGM, saved.PointSample);
        if (saved.Track < 0 || (saved.MusicSample < 0 && saved.IntroSample < 0))
        {
            sound.Audio_StopBGM();
            return;
        }
        if (saved.Track >= sound.bgmData.Length) return;
        // Use the game's loader to bind both clips, then replace its default intro schedule.
        if (sound.GetPlayBGMNumber() != saved.Track)
            sound.Audio_PlayBGM(saved.Track, 0f);
        var intro = a.audioPlayer_BGMIntro;
        var music = a.audioPlayer_BGM;
        intro.Stop();
        music.Stop();
        music.loop = saved.Repeat;
        double start = AudioSettings.dspTime + 0.05;
        if (saved.IntroSample >= 0 && intro.clip != null && saved.IntroSample < intro.clip.samples)
        {
            Seek(intro, saved.IntroSample);
            intro.PlayScheduled(start);
            start += (intro.clip.samples - saved.IntroSample) / (double)intro.clip.frequency;
        }
        Seek(music, saved.MusicSample);
        if (music.clip != null) music.PlayScheduled(start);
        if (saved.Fade != 0 && saved.FadeTime > 0f)
        {
            sound.fadeMode = saved.Fade;
            sound.fadeReservedBGM = saved.Reserved;
            sound.fadeTime = saved.FadeTime;
            sound.fadeTimeCount = saved.FadeElapsed;
            sound.fadeVolume = saved.FadeVolume;
        }
    }
}
