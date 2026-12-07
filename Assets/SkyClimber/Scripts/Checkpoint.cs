using System.Collections.Generic;
using UnityEngine;

namespace SkyClimber
{
    /// <summary>Kontrolna tačka: kad igrač prođe pored zastavice, tu se vraća posle pada.</summary>
    public class Checkpoint : MonoBehaviour
    {
        /// <summary>Sve zastavice koje trenutno postoje (za traku "do sledeće zastavice").</summary>
        public static readonly List<Checkpoint> All = new List<Checkpoint>();

        public int index = 1;
        public SpriteRenderer flag;
        public Color activeColor = new Color(0.2f, 0.85f, 0.3f);

        bool activated;

        public Vector3 SpawnPoint => transform.position + Vector3.up * 0.6f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || other.GetComponent<PlayerController>() == null) return;
            activated = true;
            if (flag != null) flag.color = activeColor;
            if (GameManager.Instance != null) GameManager.Instance.SetCheckpoint(this);
        }
    }
}
