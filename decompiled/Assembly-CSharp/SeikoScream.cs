using UnityEngine;

// Called at the three resource lookup paths in SoundPlayerCTRL.Audio_PlayVoice(string).
public static class SeikoScream
{
    private static AudioSource scream;

    public static AudioSource Select(AudioSource dialogue, string name, int chapter)
    {
        if (chapter != 0 || (name != "SEI_0005" && name != "SEI_0077")) return dialogue;

        // VOICE_SEND contains just a Transform and AudioSource. Clone its mixer
        // routing so the scripted voice stop can leave either clip playing.
        if (scream == null)
        {
            scream = Object.Instantiate<AudioSource>(dialogue);
            scream.transform.SetParent(dialogue.transform, false);
            scream.playOnAwake = false;
            scream.loop = false;
        }
        scream.Stop();
        return scream;
    }

    public static void Stop()
    {
        if (scream != null) scream.Stop();
    }
}
