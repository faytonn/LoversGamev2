using UnityEngine;

namespace LoversGame
{
    // 4-direction walk/idle animation, Y-sorting and pixel snapping (keeps sprites crisp while moving).
    public class CharacterAnim : MonoBehaviour
    {
        public SpriteRenderer Body;
        public Transform Visual;
        public SpriteRenderer Shadow;
        public SpriteRenderer[] Extras = new SpriteRenderer[0];
        public Sprite[,] Frames;  // [direction, frame]; falls back to the pack character sheet
        public Sprite SeatedSprite;

        public int Facing;      // 0 down, 1 up, 2 left, 3 right
        public bool Moving;
        public bool Bounce;     // dancing / happy hop
        public bool Seated;

        float t;

        public Vector2 Pos { get { return transform.position; } }

        public void Face(Vector2 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y)) Facing = dir.x < 0 ? 2 : 3;
            else Facing = dir.y < 0 ? 0 : 1;
        }

        public static Vector3 Snap(Vector3 p)
        {
            const float u = 1f / Art.PPU;
            return new Vector3(Mathf.Round(p.x / u) * u, Mathf.Round(p.y / u) * u, p.z);
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            int frame = Moving ? 2 + ((int)(t * 7f) % 2) : ((int)(t * 1.6f) % 2);
            var set = Frames ?? Art.Char;
            bool sitting = Seated && SeatedSprite != null;
            if (Body != null)
            {
                if (sitting) Body.sprite = SeatedSprite;
                else if (set != null) Body.sprite = set[Facing, frame];
            }

            Vector3 snapped = Snap(transform.position);
            if (Visual != null)
            {
                float hop = Bounce && !sitting ? Mathf.Round(Mathf.Abs(Mathf.Sin(t * 9f)) * 3f) / Art.PPU : 0f;
                Visual.position = snapped + new Vector3(0f, hop, 0f);
            }
            if (Shadow != null)
            {
                Shadow.enabled = !sitting;
                Shadow.transform.position = snapped;
            }

            int order = Sort.Order(transform.position.y);
            if (Body != null) Body.sortingOrder = order;
            if (Shadow != null) Shadow.sortingOrder = order - 1;
            foreach (var e in Extras) if (e != null) e.sortingOrder = order + 1;
        }
    }
}
