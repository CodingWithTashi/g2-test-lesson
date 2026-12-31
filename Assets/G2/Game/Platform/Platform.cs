using UnityEngine;

namespace G2.Game
{
    /// <summary>The only place with code for one operating system. Everything here does nothing where it is not supported.</summary>
    public static class Platform
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _tts; static bool _ready;
        sealed class Init : AndroidJavaProxy { public Init() : base("android.speech.tts.TextToSpeech$OnInitListener") { } public void onInit(int status) => _ready = status == 0; }
        static AndroidJavaObject Activity { get { using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) return p.GetStatic<AndroidJavaObject>("currentActivity"); } }
        /// <summary>Start the phone's own voice early, because it takes a second to load.</summary>
        public static void Prepare() { try { using (var a = Activity) _tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", a, new Init()); } catch (System.Exception e) { Debug.LogWarning("No voice: " + e.Message); } }
        public static void Say(string s) { if (!_ready || !Settings.Voice) return; try { _tts.Call<int>("speak", s, 0, null, "g2"); } catch (System.Exception e) { Debug.LogWarning("Voice failed: " + e.Message); } }
        public static void Hush() { if (_ready) _tts.Call<int>("stop"); }
        static void Feel(int kind)
        {
            // Uses the system's touch feedback, so no vibration permission is needed.
            var a = Activity; a.Call("runOnUiThread", new AndroidJavaRunnable(() => { using (a) using (var w = a.Call<AndroidJavaObject>("getWindow")) using (var v = w.Call<AndroidJavaObject>("getDecorView")) v.Call<bool>("performHapticFeedback", kind); }));
        }
        public static void Tap() => Feel(1);
        public static void Bump() => Feel(0);
#else
        public static void Prepare() { }
        public static void Say(string s) { }
        public static void Hush() { }
        public static void Tap() { }
        public static void Bump() { }
#endif
    }
}
