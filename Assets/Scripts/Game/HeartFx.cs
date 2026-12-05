using UnityEngine;

namespace LoversGame
{
    // A little heart that floats up, sways and fades.
    public class HeartFx : MonoBehaviour
    {
        float t;
        float life;
        float phase;
        float rise;
        Vector3 start;
        SpriteRenderer sr;

        public void Init(Vector3 pos, float lifeTime)
        {
            start = pos;
            life = lifeTime;
            phase = Random.value * 6f;
            rise = Random.Range(0.8f, 1.5f);
            sr = GetComponent<SpriteRenderer>();
            transform.position = pos;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / life;
            transform.position = start + new Vector3(Mathf.Sin(t * 4f + phase) * 0.18f, t * rise, 0f);
            float scale = Mathf.Min(1f, t * 6f);
            transform.localScale = new Vector3(scale, scale, 1f);
            if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - k * k);
            if (t >= life) Destroy(gameObject);
        }
    }
}
