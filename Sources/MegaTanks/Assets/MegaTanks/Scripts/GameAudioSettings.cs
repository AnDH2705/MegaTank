using System;
using UnityEngine;
namespace MegaTanks
{
    public enum GameAudioChannel { Sound, Music }
    // Add this to future audio sources to keep sound and music independently adjustable.
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameAudioSettings : MonoBehaviour
    {
        public GameAudioChannel channel;
        [Range(0, 1)] public float sourceVolume = 1;
        static event Action<GameAudioChannel, float> VolumeChanged;
        static bool pendingSave;
        AudioSource source;
        public static float Sound => PlayerPrefs.GetFloat("MegaTanks.Sound", .8f);
        public static float Music => PlayerPrefs.GetFloat("MegaTanks.Music", .6f);
        public static bool Vibration => PlayerPrefs.GetInt("MegaTanks.Vibration", 1) == 1;
        public static void Set(GameAudioChannel channel, float value)
        {
            Preview(channel,value);
            SaveAdjustments();
        }
        internal static void Preview(GameAudioChannel channel,float value)
        {
            value=Mathf.Clamp01(value);
            if(value==(channel==GameAudioChannel.Sound?Sound:Music))return;
            PlayerPrefs.SetFloat("MegaTanks."+channel,value);
            pendingSave=true;
            VolumeChanged?.Invoke(channel,value);
        }
        internal static void SaveAdjustments()
        {
            if(!pendingSave)return;
            PlayerPrefs.Save();
            pendingSave=false;
        }
        public static void SetVibration(bool value) { PlayerPrefs.SetInt("MegaTanks.Vibration", value ? 1 : 0); PlayerPrefs.Save(); }
        void Awake() => source=GetComponent<AudioSource>();
        void OnEnable()
        {
            VolumeChanged+=Apply;
            Apply(channel,channel==GameAudioChannel.Sound?Sound:Music);
        }
        void OnDisable() => VolumeChanged-=Apply;
        void Apply(GameAudioChannel changed,float value)
        {
            if(channel==changed)source.volume=sourceVolume*value;
        }
    }
}
