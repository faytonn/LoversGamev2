using System;
using System.Collections.Generic;
using UnityEngine;

namespace LoversGame
{
    // Something the player can press E on. The player's nearest available one gets the prompt.
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public string Prompt = "Talk";
        public float Radius = 1.3f;
        public float MarkerHeight = 1.35f;
        public Vector2 Offset;
        public Func<bool> IsAvailable;
        public Action OnUse;

        public Vector2 Pos { get { return (Vector2)transform.position + Offset; } }

        public bool Available { get { return isActiveAndEnabled && (IsAvailable == null || IsAvailable()); } }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
    }
}
