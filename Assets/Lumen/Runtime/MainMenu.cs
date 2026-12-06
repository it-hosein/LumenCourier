using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Lumen.CourierUi;

namespace Lumen
{
    public sealed class MainMenu : MonoBehaviour
    {
        private readonly Image[] routeMarks = new Image[3];
        private readonly Image[] modeMarks = new Image[3];
        private readonly Button[] routeButtons = new Button[3];
        private readonly Button[] modeButtons = new Button[3];
        private Route[] routes;
        private RectTransform root;
        private RectTransform home;
        private RectTransform dispatch;
        private RectTransform guide;
        private Button homeButton;
        private Button start;
        private Button guideBack;
        private Text briefing;
        private Text audioLabel;
        private CourierAudio audio;
        private MenuFocus focus;
        private InputAction back;

        private void Start()
        {
            Time.timeScale = 1f;
            routes = Route.LoadAll();
            audio = new CourierAudio(gameObject);
            root = Create(transform);
            focus = root.GetComponent<MenuFocus>();
            back = new InputAction("Menu back", InputActionType.Button);
            back.AddBinding("<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
            BuildHome();
            BuildDispatch();
            BuildGuide();
            dispatch.gameObject.SetActive(false);
            guide.gameObject.SetActive(false);
            focus.Use(home, homeButton);
        }

        private void Update()
        {
            if (!back.WasPressedThisFrame())
                return;
            if (guide.gameObject.activeSelf || dispatch.gameObject.activeSelf)
                GoHome();
        }

        private void OnDestroy() => back?.Dispose();

        private void BuildHome()
        {
            home = Rect(root, "Main menu", 0, 0, Width, Height);
            Box(home, 0, 0, Width, Height, Night);
            Texture(home, Resources.Load<Texture2D>("Lumen/Cover"), 0, -57, 1280, 853);
            Texture(home, Resources.Load<Texture2D>("Lumen/MenuShade"), 0, 0, Width, Height);

            Box(home, 62, 63, 26, 3, Mint);
            Text(home, "COURIER SERVICE", 100, 48, 395, 35, 18, Mint, true);
            Text(home, "LUMEN", 55, 125, 550, 126, 108, Cream, true);
            Text(home, "COURIER", 55, 219, 620, 126, 108, Mint, true);
            Box(home, 63, 360, 342, 1, Color.Lerp(Line, Mint, .28f));
            Text(home, "Carry the light through a city after dark.", 64, 382, 420, 52, 23, Cream);
            homeButton = Button(home, "Choose a route  >", 64, 478, 238, 56, true, OpenDispatch);
            var fieldGuide = Button(home, "Field guide", 312, 478, 160, 56, false, OpenGuide);
            var quit = Button(home, "Quit", 64, 550, 111, 44, false, Quit);
            var mute = Clickable(home, "Audio", 184, 550, 136, 44, Panel, ToggleAudio);
            audioLabel = Text(mute.transform, "", 0, 0, 136, 44, 16, Soft, true, TextAnchor.MiddleCenter);
            SetAudioText();
            Text(home, "ARROWS / TAB  Navigate     ENTER  Select", 64, 621, 510, 34, 15, Soft, true);
            Wire(homeButton, down: quit, right: fieldGuide);
            Wire(fieldGuide, down: mute, left: homeButton);
            Wire(quit, up: homeButton, right: mute);
            Wire(mute, up: fieldGuide, left: quit);
        }

        private void BuildDispatch()
        {
            dispatch = Rect(root, "Dispatch menu", 0, 0, Width, Height);
            Box(dispatch, 0, 0, Width, Height, Night);
            Box(dispatch, 0, 0, Width, 6, Mint);
            Text(dispatch, "Plan your run", 54, 28, 730, 64, 51, Cream, true);
            var dispatchBack = Button(dispatch, "<  Main menu", 1051, 38, 174, 45, false, GoHome);
            Text(dispatch, "ROUTE", 54, 112, 550, 25, 16, Mint, true);
            for (var i = 0; i < routes.Length; i++)
            {
                var index = i;
                var route = routes[i];
                var x = 54 + 395 * i;
                var routeButton = Clickable(dispatch, route.displayName, x, 146, 378, 211, Panel, () => SelectRoute(index));
                routeButtons[i] = routeButton;
                Texture(routeButton.transform, Resources.Load<Texture2D>("Lumen/" + route.sceneName + "Brief"), 2, 2, 374, 116);
                routeMarks[i] = Box(routeButton.transform, 2, 116, 374, 4, route.accent);
                Text(routeButton.transform, route.displayName, 15, 126, 337, 33, 25, Cream, true);
                Text(routeButton.transform, route.terrainNote, 16, 164, 341, 29, 16, Soft);
            }

            Text(dispatch, "MISSION", 54, 382, 500, 25, 16, Mint, true);
            for (var i = 0; i < 3; i++)
            {
                var mode = (RunMode)i;
                var x = 54 + 395 * i;
                var name = Dispatch.ModeName(mode);
                var modeButton = Clickable(dispatch, name, x, 415, 378, 64, Panel, () => SelectMode(mode));
                modeButtons[i] = modeButton;
                modeMarks[i] = Box(modeButton.transform, 0, 0, 4, 64, Mint);
                var hint = mode switch { RunMode.TimeTrial => "45 seconds", RunMode.SignalRelay => "18 signals", _ => "Endless" };
                Text(modeButton.transform, name, 16, 0, 190, 64, 21, Cream, true);
                Text(modeButton.transform, hint, 203, 0, 158, 64, 15, Soft, false, TextAnchor.MiddleRight);
            }
            briefing = Text(dispatch, "", 54, 499, 1130, 48, 19, Cream);
            Box(dispatch, 54, 574, 1168, 1, Line);
            Text(dispatch, "W / UP / SPACE  Jump    S / DOWN  Crouch    D / RIGHT / SHIFT  Dash    F  Fire    ESC  Pause",
                54, 610, 860, 48, 16, Soft, true);
            start = Button(dispatch, "Launch run  >", 980, 607, 242, 55, true, Launch);
            for (var i = 0; i < routeButtons.Length; i++)
            {
                var previous = (i + 2) % 3;
                var next = (i + 1) % 3;
                Wire(routeButtons[i], dispatchBack, modeButtons[i], routeButtons[previous], routeButtons[next]);
                Wire(modeButtons[i], routeButtons[i], start, modeButtons[previous], modeButtons[next]);
            }
            Wire(dispatchBack, down: routeButtons[2]);
            Wire(start, up: modeButtons[2]);
            RefreshSelection();
        }

        private void BuildGuide()
        {
            guide = Rect(root, "Field guide", 0, 0, Width, Height);
            Box(guide, 0, 0, Width, Height, Night);
            Box(guide, 0, 0, Width, 6, Mint);
            Text(guide, "Field guide", 64, 37, 720, 72, 54, Cream, true);
            guideBack = Button(guide, "<  Main menu", 1051, 49, 174, 45, false, GoHome);
            GuideRow(134, "W / UP / SPACE", "Jump", "Clear ground hazards and reach the higher signals.");
            GuideRow(211, "D / RIGHT / SHIFT", "Dash", "Surge forward and hang in the air briefly. Collect signals to recharge sooner.");
            GuideRow(288, "S / DOWN", "Crouch", "Hold to slide below low drones. Release to stand up.");
            GuideRow(365, "F", "Fire a lantern pulse", "Hold for repeated shots. Drones take one pulse and ground hazards take two.");
            GuideRow(442, "HEART", "Restore one power cell", "Collect the rare pink heart when you're missing a cell.");
            GuideRow(519, "SIGNALS", "Build a chain", "Pick up signals before the chain expires. Taking a hit breaks the chain.");
            GuideRow(596, "ESC", "Pause", "Resume, restart this mission or return to the main menu.");
        }

        private void GuideRow(int y, string key, string title, string body)
        {
            Box(guide, 65, y, 1158, 68, Dark);
            Box(guide, 74, y + 11, 181, 45, Panel);
            Text(guide, key, 74, y + 11, 181, 45, 16, Mint, true, TextAnchor.MiddleCenter);
            Text(guide, title, 275, y + 5, 900, 30, 21, Cream, true);
            Text(guide, body, 275, y + 36, 900, 24, 16, Soft);
        }

        private void OpenDispatch()
        {
            audio.Menu();
            home.gameObject.SetActive(false);
            dispatch.gameObject.SetActive(true);
            focus.Use(dispatch, routeButtons[Dispatch.RouteIndex]);
        }

        private void OpenGuide()
        {
            audio.Menu();
            home.gameObject.SetActive(false);
            guide.gameObject.SetActive(true);
            focus.Use(guide, guideBack);
        }

        private void GoHome()
        {
            audio.Menu();
            guide.gameObject.SetActive(false);
            dispatch.gameObject.SetActive(false);
            home.gameObject.SetActive(true);
            focus.Use(home, homeButton);
        }

        private void SelectRoute(int route)
        {
            audio.Menu();
            Dispatch.RouteIndex = route;
            RefreshSelection();
        }

        private void SelectMode(RunMode mode)
        {
            audio.Menu();
            Dispatch.Mode = mode;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            for (var i = 0; i < 3; i++)
            {
                routeMarks[i].gameObject.SetActive(i == Dispatch.RouteIndex);
                modeMarks[i].gameObject.SetActive(i == (int)Dispatch.Mode);
            }
            var selected = routes[Dispatch.RouteIndex];
            briefing.text = Dispatch.ModeDescription(Dispatch.Mode) + "     //     Best " + Dispatch.Record(selected, Dispatch.Mode).ToString("N0");
        }

        private void ToggleAudio()
        {
            Dispatch.Muted = !Dispatch.Muted;
            audio.ApplySettings();
            audio.Menu();
            SetAudioText();
        }

        private void SetAudioText() => audioLabel.text = Dispatch.Muted ? "Sound off" : "Sound on";

        private void Launch()
        {
            PlayerPrefs.Save();
            SceneManager.LoadScene(routes[Dispatch.RouteIndex].sceneName);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
