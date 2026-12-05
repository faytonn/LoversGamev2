using UnityEngine;

namespace LoversGame
{
    // Wanders inside the round pen, runs from the player, gets caught on contact.
    public class Chicken : MonoBehaviour
    {
        public Vector2 Center;
        public float Radius;

        SpriteRenderer sr;
        Vector2 dir = Vector2.right;
        float speed;
        float timer;
        float animT;
        Vector2 pos;

        public void Init(Vector2 center, float radius)
        {
            Center = center;
            Radius = radius;
            sr = GetComponent<SpriteRenderer>();
            animT = Random.value * 3f;
            pos = transform.position;
        }

        public void Place(Vector2 p)
        {
            pos = p;
            transform.position = p;
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || g.Player == null || sr == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 p = pos;
            Vector2 pp = g.Player.transform.position;
            float d = Vector2.Distance(p, pp);

            if (d < Tuning.ChickenCatchRadius && g.State == GameState.Playing && !g.Busy)
            {
                if (g.FarmHired) { g.CatchChicken(this); return; }
                g.ChickenTouched(this);
            }

            timer -= dt;
            if (d < Tuning.ChickenDetectRadius)
            {
                Vector2 away = (p - pp).sqrMagnitude > 0.0001f ? (p - pp).normalized : Random.insideUnitCircle.normalized;
                dir = Vector2.Lerp(dir, away, 1f - Mathf.Exp(-6f * dt)).normalized;
                speed = Tuning.ChickenFleeSpeed;
                timer = 0.4f;
            }
            else if (timer <= 0f)
            {
                timer = Random.Range(0.8f, 2.2f);
                if (Random.value < 0.35f) speed = 0f;
                else { dir = Random.insideUnitCircle.normalized; speed = Tuning.ChickenWanderSpeed; }
            }

            Vector2 np = p + dir * speed * dt;
            float limit = Radius - 0.7f;
            Vector2 off = np - Center;
            if (off.magnitude > limit)
            {
                Vector2 n = off.normalized;
                np = Center + n * limit;
                float outward = Vector2.Dot(dir, n);
                if (outward > 0f)
                {
                    dir -= n * outward; // slide along the fence instead of sticking to it
                    if (dir.sqrMagnitude < 0.01f) dir = new Vector2(-n.y, n.x);
                    dir.Normalize();
                }
            }
            pos = np;
            transform.position = CharacterAnim.Snap(np);

            animT += dt;
            bool moving = speed > 0.01f;
            sr.sprite = moving ? Art.ChickenWalk[(int)(animT * 10f) % 4] : Art.ChickenIdle[(int)(animT * 2f) % 2];
            if (moving && Mathf.Abs(dir.x) > 0.05f) sr.flipX = dir.x < 0f; // sheet faces right
            sr.sortingOrder = Sort.Order(np.y);
        }
    }
}
