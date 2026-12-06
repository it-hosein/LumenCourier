using UnityEngine;

namespace Lumen
{
    public abstract class Hazard : Interactable
    {
        private SpriteRenderer sprite;
        private int pulseHits;
        private float flashTime;

        protected abstract int PulseDurability { get; }

        protected override void Awake()
        {
            base.Awake();
            sprite = GetComponent<SpriteRenderer>();
        }

        public sealed override void Collect(RunDirector director) => director.TakeHit();

        public bool HitByPulse()
        {
            pulseHits++;
            flashTime = .12f;
            sprite.color = new Color(.56f, 1f, .92f);
            return pulseHits >= PulseDurability;
        }

        public override void Scroll(float distance, float dt)
        {
            base.Scroll(distance, dt);
            if (flashTime <= 0f)
                return;
            flashTime -= dt;
            if (flashTime <= 0f)
                sprite.color = Color.white;
        }
    }
}
