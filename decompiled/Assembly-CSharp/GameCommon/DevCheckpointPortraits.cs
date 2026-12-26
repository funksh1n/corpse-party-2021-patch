using System;

namespace GameCommon;

[Serializable]
public sealed class DevCheckpointPortraits
{
    public int Left, Right, Face, LeftFlip, RightFlip;

    // The player exposes SpriteRenderer.flipX only as a setter. Remember the
    // arguments when CpBustUpPaintControl.Set installs a new portrait.
    private static int leftFlip, rightFlip;

    public static void RecordFlip(int index, int flip)
    {
        if (index == 0) leftFlip = flip;
        if (index == 1) rightFlip = flip;
    }

    public static DevCheckpointPortraits Capture(MapControl map)
    {
        var result = new DevCheckpointPortraits();
        var events = map.m_cpEventSubControl;
        if (events == null) return result;
        var bust = map.m_CpBustUpPaintControl;
        if (bust != null && bust.gameObjects != null && events.m_BastoUp != null)
        {
            for (int i = 0; i < 2 && i < bust.gameObjects.Length && i < events.m_BastoUp.Length; i++)
            {
                if (bust.gameObjects[i] == null || bust.FadeOutFlag[i] != 0 || events.m_BastoUp[i] == null)
                    continue;
                if (i == 0) { result.Left = events.m_BastoUp[i].lNumber; result.LeftFlip = leftFlip; }
                else { result.Right = events.m_BastoUp[i].lNumber; result.RightFlip = rightFlip; }
            }
        }
        var face = map.m_CpFacePaintControl;
        if (face != null && face.FaseObj != null && face.FadeOutFlag == 0 && events.m_Face != null)
            result.Face = events.m_Face.lNumber;
        return result;
    }

    private static void ResetState(CpClass.FACE state, int number)
    {
        if (state == null) return;
        state.lNumber = number;
        state.lVectorCount = 0;
        state.bOldFlag = false;
    }

    public static void Restore(MapControl map, DevCheckpointPortraits saved)
    {
        // Old checkpoints have no portrait data. Clear the outgoing scene anyway.
        var events = map.m_cpEventSubControl;
        var bust = map.m_CpBustUpPaintControl;
        if (bust != null && bust.gameObjects != null)
        {
            for (int i = 0; i < 2 && i < bust.gameObjects.Length; i++)
            {
                if (bust.gameObjects[i] != null) bust.gameObjects[i].SetActive(false);
                bust.DestroyBustUp(i);
                bust.Animators[i] = null;
                int number = saved == null ? 0 : (i == 0 ? saved.Left : saved.Right);
                if (number > 0 && number < bust.bustshotlist_txt.commonStringData.Count)
                    bust.Set(i, number, i == 0 ? saved.LeftFlip : saved.RightFlip);
                if (events.m_BastoUp != null && i < events.m_BastoUp.Length)
                    ResetState(events.m_BastoUp[i], bust.gameObjects[i] != null ? number : 0);
            }
        }
        var face = map.m_CpFacePaintControl;
        if (face != null)
        {
            if (face.FaseObj != null) face.FaseObj.SetActive(false);
            face.DestroyFace();
            face.Animators = null;
            int number = saved == null ? 0 : saved.Face;
            if (number > 0 && number < face.facelist_txt.commonStringData.Count)
                face.Set(number);
            ResetState(events.m_Face, face.FaseObj != null ? number : 0);
        }
        var picture = map.m_CpEventPicturePaintControl;
        if (picture != null && picture.EventObj != null)
        {
            picture.EventObj.SetActive(false);
            picture.DestroyEvent();
        }
    }
}
