using System;
using UnityEngine;
using UnityEngine.UI;
using static Lumen.CourierUi;

namespace Lumen
{
    internal sealed class RunHud
    {
        private readonly Image[] power = new Image[3];
        private readonly Text score;
        private readonly Text record;
        private readonly Text tracker;
        private readonly Text chain;
        private readonly Text dash;
        private readonly Image dashFill;
        private readonly RectTransform pauseLayer;
        private readonly RectTransform resultLayer;
        private readonly Text resultHeadline;
        private readonly Text resultSummary;
        private readonly Text resultRecord;
        private readonly Button resume;
        private readonly Button retry;
        private readonly Button pause;
        private readonly Color accent;
        private readonly RunMode mode;
        private readonly MenuFocus focus;
        private static readonly Color HeartPink = Rgb(0xff9fbb);

        public RunHud(Transform host, Route route, RunMode mode, Action<bool> toggle, Action restart, Action mainMenu)
        {
            this.mode = mode;
            accent = route.accent;
            var root = Create(host);
            focus = root.GetComponent<MenuFocus>();
            var top = Box(root, 28, 22, 1224, 82, Night, "Telemetry").transform;
            Box(top, 0, 0, 1224, 2, accent);
            Text(top, "POWER CELLS", 19, 9, 152, 25, 13, Soft, true);
            for (var i = 0; i < power.Length; i++)
                power[i] = Box(top, 20 + i * 36, 44, 30, 11, accent, "Power cell");

            Box(top, 164, 16, 1, 49, Line);
            Text(top, "SCORE", 184, 9, 125, 23, 13, Soft, true);
            score = Text(top, "", 183, 33, 161, 41, 28, Cream, true);
            Box(top, 353, 16, 1, 49, Line);
            Text(top, "BEST", 373, 9, 125, 23, 13, Soft, true);
            record = Text(top, "", 372, 33, 166, 41, 28, Gold, true);

            Text(top, route.displayName, 527, 6, 285, 35, 22, Cream, true, TextAnchor.MiddleCenter);
            Text(top, Dispatch.ModeName(mode), 527, 41, 285, 30, 16, accent, true, TextAnchor.MiddleCenter);

            Box(top, 824, 16, 1, 49, Line);
            var label = mode switch { RunMode.TimeTrial => "TIME LEFT", RunMode.SignalRelay => "SIGNALS", _ => "DISTANCE" };
            Text(top, label, 848, 9, 130, 23, 13, Soft, true);
            tracker = Text(top, "", 846, 33, 178, 41, 27, Cream, true);
            pause = Button(top, "Pause", 1071, 20, 131, 43, false, () => toggle(true));

            var bottom = Box(root, 28, 646, 1224, 51, Night, "Courier status").transform;
            Text(bottom, "D / RIGHT / SHIFT", 18, 7, 145, 36, 14, accent, true);
            dash = Text(bottom, "", 172, 7, 110, 36, 16, Cream, true);
            Box(bottom, 285, 23, 154, 5, Panel);
            dashFill = Box(bottom, 285, 23, 154, 5, accent);
            chain = Text(bottom, "", 461, 5, 278, 40, 19, Gold, true, TextAnchor.MiddleCenter);
            Text(bottom, "W / UP / SPACE  Jump    S / DOWN  Crouch    F  Fire    ESC  Pause",
                735, 5, 466, 40, 14, Soft, true, TextAnchor.MiddleRight);

            pauseLayer = Sheet(root, "Paused");
            Text(pauseLayer, "MISSION PAUSED", 30, 29, 480, 31, 16, accent, true, TextAnchor.MiddleCenter);
            Text(pauseLayer, route.displayName, 33, 68, 474, 72, 43, Cream, true, TextAnchor.MiddleCenter);
            resume = Button(pauseLayer, "Resume run", 98, 148, 344, 54, true, () => toggle(false));
            var restartButton = Button(pauseLayer, "Restart mission", 98, 212, 344, 48, false, () => restart());
            var leavePause = Button(pauseLayer, "Main menu", 98, 270, 344, 48, false, () => mainMenu());
            WireColumn(resume, restartButton, leavePause);

            resultLayer = Sheet(root, "Result");
            resultRecord = Text(resultLayer, "", 30, 25, 480, 35, 16, accent, true, TextAnchor.MiddleCenter);
            resultHeadline = Text(resultLayer, "", 26, 63, 488, 65, 44, Cream, true, TextAnchor.MiddleCenter);
            resultSummary = Text(resultLayer, "", 31, 138, 478, 87, 21, Soft, true, TextAnchor.MiddleCenter);
            retry = Button(resultLayer, "Run again", 34, 262, 227, 54, true, () => restart());
            var leaveResult = Button(resultLayer, "Main menu", 279, 262, 227, 54, false, () => mainMenu());
            Wire(retry, right: leaveResult);
            Wire(leaveResult, left: retry);
            pauseLayer.parent.gameObject.SetActive(false);
            resultLayer.parent.gameObject.SetActive(false);
        }

        private RectTransform Sheet(Transform root, string name)
        {
            var overlay = Box(root, 0, 0, Width, Height, new Color(.028f, .046f, .085f, .73f), name);
            overlay.raycastTarget = true;
            var panel = Box(overlay.transform, 370, 185, 540, 350, Dark, "Dialog").rectTransform;
            Box(panel, 0, 0, 540, 3, accent);
            return panel;
        }

        public void Set(int cells, int points, int best, int signals, int multiplier, int meters, float charge,
            int seconds, float healingFlash)
        {
            for (var i = 0; i < power.Length; i++)
                power[i].color = i < cells ? accent : Line;
            if (healingFlash > 0f && cells > 0)
                power[cells - 1].color = Color.Lerp(accent, HeartPink, Mathf.Clamp01(healingFlash * 2f));
            score.text = points.ToString("N0");
            record.text = best.ToString("N0");
            tracker.text = mode switch
            {
                RunMode.TimeTrial => $"00:{seconds:00}",
                RunMode.SignalRelay => $"{signals:00} / {Dispatch.RelayTarget}",
                _ => $"{meters:N0} m"
            };
            if (mode == RunMode.TimeTrial)
                tracker.color = seconds <= 10 ? Alert : Cream;
            chain.color = healingFlash > 0f ? HeartPink : Gold;
            chain.text = healingFlash > 0f ? "Power cell restored" :
                multiplier > 1 ? $"Signal chain  x{multiplier}" : $"Signals recovered  {signals:00}";
            dash.text = charge >= 1f ? "Dash ready" : "Recharging";
            dashFill.rectTransform.sizeDelta = new Vector2(154f * charge, 5f);
        }

        public void ShowPause(bool value)
        {
            pauseLayer.parent.gameObject.SetActive(value);
            pause.interactable = !value;
            focus.Use(value ? pauseLayer : null, value ? resume : null);
        }

        public void ShowResult(string headline, bool completed, int points, bool newRecord, int signals, int distance)
        {
            resultRecord.text = newRecord ? "NEW ROUTE RECORD" : completed ? "MISSION COMPLETE" : "END OF RUN";
            resultRecord.color = completed || newRecord ? accent : Alert;
            resultHeadline.text = headline;
            resultSummary.text = $"{points:N0} points\n{signals} signals recovered   /   {distance:N0} m";
            pause.interactable = false;
            resultLayer.parent.gameObject.SetActive(true);
            focus.Use(resultLayer, retry);
        }
    }
}
