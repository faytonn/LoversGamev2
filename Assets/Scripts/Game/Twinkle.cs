using UnityEngine;

namespace LoversGame
{
    // Gentle bob + blink, used for the sparkle over the special flowers.
    public class Twinkle : MonoBehaviour
    {
        public float Speed = 3f;
        SpriteRenderer sr;
        Vector3 basePos;
        float phase;

        void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            basePos = transform.localPosition;
            phase = Random.value * 6f;
        }

        void Update()
        {
            float s = Mathf.Sin(Time.time * Speed + phase);
            transform.localPosition = basePos + new Vector3(0f, s * 0.08f, 0f);
            if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * s);
        }
    }
}
