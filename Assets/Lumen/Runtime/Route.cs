using UnityEngine;

namespace Lumen
{
    public enum RunMode { FreeRun, TimeTrial, SignalRelay }

    [CreateAssetMenu(menuName = "Lumen Courier/Route")]
    public sealed class Route : ScriptableObject
    {
        public string sceneName;
        public string displayName;
        public string description;
        public string terrainNote;
        public Sprite sky;
        public Sprite distantSkyline;
        public Sprite nearSkyline;
        public Sprite track;
        public Color accent = Color.cyan;
        public float startingSpeed = 7f;
        public float gravity = 22f;
        public float acceleration = .14f;

        public static Route[] LoadAll()
        {
            return new[]
            {
                Resources.Load<Route>("Lumen/Routes/Tidal"),
                Resources.Load<Route>("Lumen/Routes/Ember"),
                Resources.Load<Route>("Lumen/Routes/Frost")
            };
        }
    }

    public static class Dispatch
    {
        private const string SelectedRouteKey = "Lumen.Route";
        private const string SelectedModeKey = "Lumen.Mode";
        private const string MuteKey = "Lumen.Muted";
        public const int TrialSeconds = 45;
        public const int RelayTarget = 18;

        public static int RouteIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SelectedRouteKey), 0, 2);
            set => PlayerPrefs.SetInt(SelectedRouteKey, value);
        }

        public static RunMode Mode
        {
            get => (RunMode)Mathf.Clamp(PlayerPrefs.GetInt(SelectedModeKey), 0, 2);
            set => PlayerPrefs.SetInt(SelectedModeKey, (int)value);
        }

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(MuteKey) == 1;
            set
            {
                PlayerPrefs.SetInt(MuteKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static string ModeName(RunMode mode) => mode switch
        {
            RunMode.TimeTrial => "Time trial",
            RunMode.SignalRelay => "Signal relay",
            _ => "Free run"
        };

        public static string ModeDescription(RunMode mode) => mode switch
        {
            RunMode.TimeTrial => "Hold the route for 45 seconds. Points count until the clock runs out.",
            RunMode.SignalRelay => "Collect 18 signals to complete the delivery. Keep a chain to earn more points.",
            _ => "Run as far as your three power cells can take you. The route speeds up as you go."
        };

        public static int Record(Route route, RunMode mode)
            => PlayerPrefs.GetInt(RecordKey(route, mode));

        public static void SaveRecord(Route route, RunMode mode, int score)
        {
            if (score <= Record(route, mode))
                return;
            PlayerPrefs.SetInt(RecordKey(route, mode), score);
            PlayerPrefs.Save();
        }

        private static string RecordKey(Route route, RunMode mode) => $"Lumen.Record.{route.sceneName}.{(int)mode}";
    }
}
