using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CertifiedHater
{
    /// <summary>Scene names and a fade-out/load helper. The clock never runs while loading.</summary>
    public static class SceneLoader
    {
        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "Bedroom";

        static bool loading;
        static LoaderRunner runner;

        /// <summary>
        /// Survives scene loads so the load coroutine is never killed half-way.
        /// (Running it on the scene's ScreenFader used to destroy it before 'loading' was reset,
        /// which silently blocked every later load: Next Day, Main Menu, Restart.)
        /// </summary>
        sealed class LoaderRunner : MonoBehaviour { }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loading = false;
            runner = null;
        }

        static LoaderRunner Runner
        {
            get
            {
                if (runner == null)
                {
                    var go = new GameObject("[SceneLoader]") { hideFlags = HideFlags.HideInHierarchy };
                    Object.DontDestroyOnLoad(go);
                    runner = go.AddComponent<LoaderRunner>();
                }
                return runner;
            }
        }

        public static void Load(string sceneName)
        {
            if (loading) return;
            loading = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Runner.StartCoroutine(LoadRoutine(sceneName));
        }

        static IEnumerator LoadRoutine(string sceneName)
        {
            try
            {
                var fader = ScreenFader.Instance;
                if (fader != null) yield return fader.FadeOut(0.35f);
                var op = SceneManager.LoadSceneAsync(sceneName);
                while (op != null && !op.isDone) yield return null;
            }
            finally
            {
                loading = false;
            }
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
