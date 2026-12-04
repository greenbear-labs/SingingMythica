using System.Collections.Generic;
using UnityEngine;

namespace Mythica
{
    // Small bursts of magic sparks in the world: when a creature hatches, grows, or something is placed.
    public class Fx : MonoBehaviour
    {
        class Spark
        {
            public Transform T;
            public Vector3 Velocity;
            public float Size;
            public float Spin;
        }

        readonly List<Spark> sparks = new List<Spark>();
        float age;
        float life;
        Transform ring;
        float ringSize;

        public static void Burst(Vector3 pos, Color color, int count = 18, float speed = 3.5f, float size = 0.22f)
        {
            var go = new GameObject("Sparkles");
            go.transform.position = pos;
            var fx = go.AddComponent<Fx>();
            fx.life = 1.1f;
            Color light = Color.Lerp(color, Color.white, 0.55f);
            for (int i = 0; i < count; i++)
            {
                Color c = i % 3 == 0 ? light : i % 3 == 1 ? color : new Color(1f, 0.92f, 0.5f);
                var t = CreatureBuilder.Prim(i % 2 == 0 ? PrimitiveType.Cube : PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * size, c,
                    new Vector3(Random.value * 360f, Random.value * 360f, 0));
                var dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 1.6f + 0.4f;
                fx.sparks.Add(new Spark { T = t, Velocity = dir.normalized * speed * Random.Range(0.6f, 1.2f), Size = size * Random.Range(0.6f, 1.3f), Spin = Random.Range(-400f, 400f) });
            }
        }

        // A flat ring that grows outward from the ground, for things landing on the island.
        public static void Ring(Vector3 pos, Color color, float size = 2.4f)
        {
            var go = new GameObject("Ring");
            go.transform.position = pos + Vector3.up * 0.04f;
            var fx = go.AddComponent<Fx>();
            fx.life = 0.45f;
            fx.ringSize = size;
            fx.ring = CreatureBuilder.Prim(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(0.2f, 0.01f, 0.2f), color);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            float k = age / life;
            if (k >= 1f) { Destroy(gameObject); return; }
            foreach (var s in sparks)
            {
                s.Velocity += Vector3.down * 7f * dt;
                s.Velocity *= 1f - 1.5f * dt;
                s.T.localPosition += s.Velocity * dt;
                s.T.Rotate(s.Spin * dt, s.Spin * 0.7f * dt, 0);
                s.T.localScale = Vector3.one * s.Size * (1f - k * k);
            }
            if (ring != null)
            {
                float r = Mathf.Lerp(0.2f, ringSize, 1f - (1f - k) * (1f - k));
                float h = 0.01f * (1f - k);
                ring.localScale = new Vector3(r, Mathf.Max(0.001f, h), r) ;
            }
        }
    }
}
