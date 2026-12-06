using UnityEngine;

namespace Lumen
{
    public sealed class RunScenery
    {
        private readonly Strip far;
        private readonly Strip near;
        private readonly Strip track;

        public RunScenery(Route route, Transform parent, float ground)
        {
            Put("Sky", route.sky, parent, 17.79f, 10f, 0f, 0f, -30);
            far = new Strip("Distant skyline", route.distantSkyline, parent, 17.78f, 6.66f, ground + 2.85f, -20);
            near = new Strip("Near skyline", route.nearSkyline, parent, 17.78f, 6.66f, ground + 2.15f, -10);
            track = new Strip("Track", route.track, parent, 8.56f, 2.14f, ground - 1.07f, -2);
        }

        public void Scroll(float distance)
        {
            far.Scroll(distance * .18f);
            near.Scroll(distance * .46f);
            track.Scroll(distance);
        }

        private sealed class Strip
        {
            private readonly Transform[] tiles = new Transform[5];
            private readonly float tileWidth;
            private float offset;

            public Strip(string name, Sprite sprite, Transform parent, float width, float height, float y, int order)
            {
                tileWidth = width;
                for (var i = 0; i < tiles.Length; i++)
                    tiles[i] = Put(name, sprite, parent, width + .018f, height, (i - 2) * width, y, order);
            }

            public void Scroll(float distance)
            {
                offset = Mathf.Repeat(offset + distance, tileWidth);
                for (var i = 0; i < tiles.Length; i++)
                {
                    var position = tiles[i].localPosition;
                    position.x = (i - 2) * tileWidth - offset;
                    tiles[i].localPosition = position;
                }
            }
        }

        private static Transform Put(string name, Sprite sprite, Transform parent, float width, float height,
            float x, float y, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            var item = renderer.transform;
            item.SetParent(parent, false);
            item.localPosition = new Vector3(x, y, 0f);
            item.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1f);
            return item;
        }
    }

    public sealed class CourierAudio
    {
        private readonly AudioSource music;
        private readonly AudioSource effects;
        private readonly AudioClip jump;
        private readonly AudioClip dash;
        private readonly AudioClip signal;
        private readonly AudioClip hit;
        private readonly AudioClip finish;
        private readonly AudioClip menu;
        private readonly AudioClip heal;
        private readonly AudioClip pulse;
        private readonly AudioClip impact;

        public CourierAudio(GameObject host)
        {
            effects = host.AddComponent<AudioSource>();
            music = host.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.clip = Load("NightCircuit");
            music.volume = .35f;
            jump = Load("JumpSfx");
            dash = Load("DashSfx");
            signal = Load("SignalSfx");
            hit = Load("HitSfx");
            finish = Load("EndSfx");
            menu = Load("MenuSfx");
            heal = Load("HealSfx");
            pulse = Load("PulseSfx");
            impact = Load("ImpactSfx");
            ApplySettings();
            music.Play();
        }

        public void ApplySettings() => music.mute = effects.mute = Dispatch.Muted;
        public void Jump() => effects.PlayOneShot(jump);
        public void Dash() => effects.PlayOneShot(dash);
        public void Signal() => effects.PlayOneShot(signal);
        public void Hit() => effects.PlayOneShot(hit);
        public void Finish() => effects.PlayOneShot(finish);
        public void Menu() => effects.PlayOneShot(menu);
        public void Heal() => effects.PlayOneShot(heal);
        public void Pulse() => effects.PlayOneShot(pulse, .76f);
        public void Impact() => effects.PlayOneShot(impact, .72f);
        public void Duck(bool ducked) => music.volume = ducked ? .15f : .35f;
        private static AudioClip Load(string name) => Resources.Load<AudioClip>("Lumen/" + name);
    }
}
