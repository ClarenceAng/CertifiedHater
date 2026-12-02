using System;
using UnityEngine;

namespace CertifiedHater
{
    public enum SfxId
    {
        None,
        UIClick,
        UIBack,
        Notification,
        ArgumentNotification,
        Keypress,
        Footstep,
        TrashPickup,
        TrashInBin,
        ItemImpact,
        Throw,
        BinMove,
        BinDump,
        Drink,
        Eat,
        ChairSit,
        ChairStand,
        ComputerOpen,
        ComputerClose,
        ReviewReady,
        ReviewSubmit,
        ForumSend,
        ForumReceive,
        Warning,
        Ban,
        ArgumentWin,
        ArgumentLose,
        Success,
        Fail,
        Error,
        DayStart,
        DayEndGood,
        DayEndBad,
        Pop,
        MomYell
    }

    /// <summary>Data-driven sound table: each SfxId maps to a set of clip variations.</summary>
    [CreateAssetMenu(menuName = "Certified Hater/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public SfxId id;
            public AudioClip[] clips = new AudioClip[0];
            [Range(0f, 1f)] public float volume = 1f;
            public Vector2 pitchRange = new Vector2(0.95f, 1.05f);
        }

        public Entry[] entries = new Entry[0];

        [Header("Music & Ambience")]
        public AudioClip gameMusic;
        public AudioClip menuMusic;
        [Range(0f, 1f)] public float musicBaseVolume = 0.45f;

        public Entry Find(SfxId id)
        {
            foreach (var e in entries)
                if (e.id == id) return e;
            return null;
        }
    }
}
