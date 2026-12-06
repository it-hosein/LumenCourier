using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lumen
{
    public sealed class RunDirector : MonoBehaviour
    {
        private const float Ground = -3.2f;
        private const float RunnerX = -5.15f;
        private const float CleanupX = -11.2f;
        private const float SpawnX = 9.55f;
        private const float ChainWindow = 6.3f;
        private const int MaxCells = 3;
        private const float PulseSpeed = 17f;
        private const float PulseRadius = .11f;
        private const float DefeatPoseTime = .46f;

        [SerializeField] private Route route;
        [SerializeField] private Courier courierPrefab;
        [SerializeField] private GroundHazard groundHazardPrefab;
        [SerializeField] private AirHazard airHazardPrefab;
        [SerializeField] private Signal signalPrefab;
        [SerializeField] private HeartCell heartPrefab;
        private readonly List<Interactable> entities = new();
        private readonly List<Afterimage> afterimages = new();
        private readonly List<PulseBolt> pulses = new();
        private Courier courier;
        private CourierAudio audio;
        private RunInput input;
        private RunScenery scenery;
        private RunHud hud;
        private Camera view;
        private Sprite trail;
        private Sprite pulseSprite;
        private RunMode mode;
        private int cells = MaxCells;
        private int bonus;
        private int highScore;
        private int previousRecord;
        private int signals;
        private int chain;
        private int encounter;
        private float time;
        private float chainTime;
        private float travel;
        private float spawnAt = 3.2f;
        private float trailAfter;
        private float heartAt;
        private float healingFlash;
        private bool paused;
        private bool finished;
        private string pendingDefeatHeadline;
        private float defeatPoseTimeLeft;
        private Vector2Int resolution;

        private int Score => Mathf.FloorToInt(travel * 4f) + bonus;

        private void Start()
        {
            Time.timeScale = 1f;
            mode = Dispatch.Mode;
            previousRecord = highScore = Dispatch.Record(route, mode);
            audio = new CourierAudio(gameObject);
            view = Camera.main;
            view.backgroundColor = CourierUi.Night;
            ResizeView();
            input = new RunInput();
            scenery = new RunScenery(route, transform, Ground);
            courier = Instantiate(courierPrefab, transform);
            courier.Place(RunnerX, Ground);
            trail = Resources.Load<Sprite>("Lumen/Glow");
            pulseSprite = Resources.Load<Sprite>("Lumen/PulseBolt");
            heartAt = Random.Range(17f, 22f);
            hud = new RunHud(transform, route, mode, SetPaused, Restart, Leave);
            Spawn(signalPrefab, -0.5f, .52f);
            Spawn(signalPrefab, 1.0f, .52f);
            Spawn(signalPrefab, 2.5f, .52f);
            Spawn(groundHazardPrefab, 6.9f, .41f);
            UpdateHud();
        }

        private void Update()
        {
            if (resolution.x != Screen.width || resolution.y != Screen.height)
                ResizeView();
            if (!finished && input.Pause.WasPressedThisFrame())
            {
                SetPaused(!paused);
                return;
            }
            if (paused || finished)
                return;
            if (input.Jump.WasPressedThisFrame())
                courier.QueueJump();
            if (input.Dash.WasPressedThisFrame() && courier.Dash())
                audio.Dash();
        }

        private void FixedUpdate()
        {
            if (courier == null)
                return;
            var dt = Time.fixedDeltaTime;
            if (finished)
            {
                TickDefeat(dt);
                return;
            }
            time += dt;
            healingFlash = Mathf.Max(0f, healingFlash - dt);
            if (chainTime > 0f)
            {
                chainTime -= dt;
                if (chainTime <= 0f)
                    chain = 0;
            }
            var rate = route.startingSpeed + Mathf.Min(6.7f, time * route.acceleration);
            var distance = dt * (rate + (courier.IsDashing ? 1.65f : 0f));
            travel += distance;
            scenery.Scroll(distance);
            if (courier.Tick(dt, route.gravity, rate, input.Crouch.IsPressed()))
                audio.Jump();
            if (input.Fire.IsPressed() && courier.FirePulse())
                Fire();
            ScrollEntities(distance, dt);
            if (finished)
                return;
            TickAfterimages(dt, distance);
            highScore = Mathf.Max(highScore, Score);
            UpdateHud();
            if (mode == RunMode.TimeTrial && time >= Dispatch.TrialSeconds)
                Finish(true, "Time complete");
            if (mode == RunMode.SignalRelay && signals >= Dispatch.RelayTarget)
                Finish(true, "Delivery complete");
            if (time >= spawnAt && !finished)
            {
                if (time >= heartAt)
                {
                    Spawn(heartPrefab, SpawnX + 1.6f, .60f);
                    heartAt = time + Random.Range(24f, 34f);
                }
                else
                    SpawnEncounter();
                spawnAt = time + Random.Range(12.2f, 16.3f) / rate;
            }
        }

        private void ScrollEntities(float distance, float dt)
        {
            foreach (var item in entities)
                item.Scroll(distance, dt);
            Physics2D.SyncTransforms();
            TickPulses(dt);
            for (var i = 0; i < entities.Count && !finished; )
            {
                var item = entities[i];
                var offscreen = item.transform.position.x < CleanupX;
                if (!offscreen && !courier.Hitbox.Distance(item.Hitbox).isOverlapped)
                {
                    i++;
                    continue;
                }
                if (!offscreen)
                    item.Collect(this);
                entities.RemoveAt(i);
                Destroy(item.gameObject);
            }
        }

        private void SpawnEncounter()
        {
            var pattern = encounter < 6 ? encounter : Random.Range(0, 6);
            encounter++;
            switch (pattern)
            {
                case 0:
                    Spawn(signalPrefab, SpawnX, .50f);
                    Spawn(signalPrefab, SpawnX + 1.35f, .50f);
                    Spawn(airHazardPrefab, SpawnX + 3.0f, 1.85f);
                    Spawn(signalPrefab, SpawnX + 3.35f, .50f);
                    break;
                case 1:
                    Spawn(groundHazardPrefab, SpawnX + 2.20f, .41f);
                    Spawn(signalPrefab, SpawnX + .80f, 1.85f);
                    Spawn(signalPrefab, SpawnX + 2.20f, 2.25f);
                    Spawn(signalPrefab, SpawnX + 3.60f, 1.85f);
                    break;
                case 2:
                    Spawn(groundHazardPrefab, SpawnX + 1.9f, .41f);
                    Spawn(signalPrefab, SpawnX + 1.60f, 1.83f);
                    Spawn(airHazardPrefab, SpawnX + 7f, Random.Range(1.67f, 2.35f));
                    Spawn(signalPrefab, SpawnX + 7.30f, .49f);
                    break;
                case 3:
                    Spawn(airHazardPrefab, SpawnX + 3.6f, Random.Range(1.75f, 2.22f));
                    for (var i = 0; i < 5; i++)
                        Spawn(signalPrefab, SpawnX + i * 1.31f, .50f);
                    break;
                case 4:
                    Spawn(groundHazardPrefab, SpawnX + 1.7f, .41f);
                    Spawn(groundHazardPrefab, SpawnX + 3.2f, .41f);
                    Spawn(signalPrefab, SpawnX + 2.35f, 2.04f);
                    break;
                default:
                    Spawn(signalPrefab, SpawnX + .5f, .50f);
                    Spawn(airHazardPrefab, SpawnX + 2.7f, 1.14f);
                    Spawn(signalPrefab, SpawnX + 4.65f, .50f);
                    break;
            }
        }

        private void Spawn(Interactable prefab, float x, float height)
        {
            var instance = Instantiate(prefab, transform);
            instance.Place(x, Ground + height);
            entities.Add(instance);
        }

        public void TakeHit()
        {
            if (finished || courier.IsRecovering)
                return;
            cells--;
            chain = 0;
            chainTime = 0f;
            audio.Hit();
            if (cells <= 0)
                Finish(false, "Signal lost");
            else
                courier.Hit();
        }

        public void CollectSignal()
        {
            if (finished)
                return;
            signals++;
            chain++;
            chainTime = ChainWindow;
            bonus += 25 * Multiplier;
            courier.Recharge();
            audio.Signal();
        }

        public void CollectHeart()
        {
            if (finished || cells >= MaxCells)
                return;
            cells++;
            healingFlash = 1.1f;
            audio.Heal();
        }

        private void Fire()
        {
            var pulse = new GameObject("Lantern pulse").AddComponent<SpriteRenderer>();
            pulse.transform.SetParent(transform, false);
            pulse.transform.position = courier.PulseOrigin;
            pulse.sprite = pulseSprite;
            pulse.sortingOrder = 6;
            pulses.Add(new PulseBolt(pulse));
            audio.Pulse();
        }

        private void TickPulses(float dt)
        {
            for (var i = pulses.Count - 1; i >= 0; i--)
            {
                var pulse = pulses[i];
                var position = pulse.Renderer.transform.position;
                var nextX = position.x + PulseSpeed * dt;
                var hit = PulseTarget(position, nextX);
                if (hit != null)
                {
                    if (hit.HitByPulse())
                    {
                        entities.Remove(hit);
                        Destroy(hit.gameObject);
                        bonus += 30;
                    }
                    CreateImpact(hit.transform.position);
                    audio.Impact();
                }
                pulse.Life -= dt;
                if (hit != null || pulse.Life <= 0f || nextX > SpawnX + 1f)
                {
                    Destroy(pulse.Renderer.gameObject);
                    pulses.RemoveAt(i);
                }
                else
                    pulse.Renderer.transform.position = new Vector3(nextX, position.y, position.z);
            }
        }

        private Hazard PulseTarget(Vector3 start, float nextX)
        {
            Hazard nearest = null;
            var nearestX = float.PositiveInfinity;
            foreach (var entity in entities)
            {
                if (!(entity is Hazard hazard))
                    continue;
                var bounds = hazard.Hitbox.bounds;
                if (bounds.max.x < start.x - PulseRadius || bounds.min.x > nextX + PulseRadius ||
                    bounds.min.y > start.y + PulseRadius || bounds.max.y < start.y - PulseRadius ||
                    bounds.min.x >= nearestX)
                    continue;
                nearest = hazard;
                nearestX = bounds.min.x;
            }
            return nearest;
        }

        private void CreateImpact(Vector3 position)
        {
            var flash = new GameObject("Pulse impact").AddComponent<SpriteRenderer>();
            flash.transform.SetParent(transform, false);
            flash.transform.position = position;
            flash.transform.localScale = Vector3.one * 3.4f;
            flash.sprite = trail;
            flash.sortingOrder = 7;
            afterimages.Add(new Afterimage(flash, CourierUi.Mint, .16f));
        }

        private int Multiplier => Mathf.Min(4, 1 + chain / 3);

        private void UpdateHud()
        {
            var remaining = Mathf.Max(0, Dispatch.TrialSeconds - Mathf.FloorToInt(time));
            hud.Set(cells, Score, highScore, signals, Multiplier, Mathf.FloorToInt(travel),
                courier.Charge, remaining, healingFlash);
        }

        private void ResizeView()
        {
            resolution = new Vector2Int(Screen.width, Screen.height);
            CourierUi.FitCamera(view);
        }

        private void SetPaused(bool value)
        {
            if (finished || paused == value)
                return;
            paused = value;
            Time.timeScale = paused ? 0f : 1f;
            audio.Duck(paused);
            audio.Menu();
            hud.ShowPause(paused);
            if (paused)
                SaveBest();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && hud != null)
                SetPaused(true);
        }

        private void Finish(bool completed, string headline)
        {
            if (finished)
                return;
            finished = true;
            highScore = Mathf.Max(highScore, Score);
            audio.Duck(true);
            audio.Finish();
            SaveBest();
            UpdateHud();
            if (completed)
            {
                courier.HoldPose();
                ShowResult(headline, true);
                return;
            }

            courier.BeginDefeat();
            defeatPoseTimeLeft = DefeatPoseTime;
            pendingDefeatHeadline = headline;
        }

        private void TickDefeat(float dt)
        {
            if (pendingDefeatHeadline == null || !courier.TickDefeat(dt, route.gravity))
                return;
            defeatPoseTimeLeft -= dt;
            if (defeatPoseTimeLeft > 0f)
                return;
            ShowResult(pendingDefeatHeadline, false);
            pendingDefeatHeadline = null;
        }

        private void ShowResult(string headline, bool completed)
        {
            hud.ShowResult(headline, completed, Score, highScore > previousRecord, signals, Mathf.FloorToInt(travel));
        }

        private void SaveBest() => Dispatch.SaveRecord(route, mode, highScore);

        private void Leave()
        {
            SaveBest();
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        private void Restart()
        {
            SaveBest();
            Time.timeScale = 1f;
            SceneManager.LoadScene(route.sceneName);
        }

        private void OnApplicationQuit()
        {
            if (route != null)
                SaveBest();
        }

        private void OnDestroy()
        {
            input?.Dispose();
            Time.timeScale = 1f;
        }

        private void TickAfterimages(float dt, float distance)
        {
            trailAfter -= dt;
            if (courier.IsDashing && trailAfter <= 0f)
            {
                trailAfter = .035f;
                var echo = new GameObject("Dash spark").AddComponent<SpriteRenderer>();
                echo.transform.SetParent(transform, false);
                echo.transform.position = courier.transform.position + new Vector3(-.25f, .64f + Random.Range(-.15f, .14f));
                echo.transform.localScale = Vector3.one * Random.Range(1.3f, 2.2f);
                echo.sprite = trail;
                echo.sortingOrder = 1;
                afterimages.Add(new Afterimage(echo, route.accent, .27f));
            }
            for (var i = afterimages.Count - 1; i >= 0; i--)
            {
                var echo = afterimages[i];
                echo.Life -= dt;
                if (echo.Life <= 0f)
                {
                    Destroy(echo.Renderer.gameObject);
                    afterimages.RemoveAt(i);
                    continue;
                }
                echo.Renderer.transform.position -= Vector3.right * distance;
                var tint = echo.Tint;
                tint.a *= echo.Life / echo.Duration;
                echo.Renderer.color = tint;
            }
        }

        private sealed class Afterimage
        {
            public readonly SpriteRenderer Renderer;
            public readonly Color Tint;
            public readonly float Duration;
            public float Life;

            public Afterimage(SpriteRenderer renderer, Color tint, float duration)
            {
                Renderer = renderer;
                Tint = tint;
                Duration = Life = duration;
            }
        }

        private sealed class PulseBolt
        {
            public readonly SpriteRenderer Renderer;
            public float Life = .62f;
            public PulseBolt(SpriteRenderer renderer) => Renderer = renderer;
        }
    }
}
