using UnityEngine;

namespace Lumen
{
    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] private float driftFrequency;
        [SerializeField] private float driftHeight;

        public Collider2D Hitbox { get; private set; }
        private Vector2 origin;
        private float time;

        protected virtual void Awake() => Hitbox = GetComponent<Collider2D>();

        public void Place(float x, float y)
        {
            origin = new Vector2(x, y);
            time = 0f;
            transform.position = origin;
        }

        public virtual void Scroll(float distance, float dt)
        {
            origin.x -= distance;
            time += dt;
            transform.position = origin + Vector2.up * (Mathf.Sin(time * driftFrequency) * driftHeight);
        }

        public abstract void Collect(RunDirector director);
    }
}
