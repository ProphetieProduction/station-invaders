using UnityEngine;

namespace StationInvaders.BioRefuge
{
    /// <summary>
    /// Humain factice pour la scène de test seulement : va-et-vient lent entre deux points.
    /// Les vraies routines des astronautes sont une autre tâche.
    /// </summary>
    public class DummyAstronautMover : MonoBehaviour
    {
        [SerializeField] Vector3 pointA = new Vector3(-4f, 0f, 0f);
        [SerializeField] Vector3 pointB = new Vector3(4f, 0f, 0f);
        [SerializeField] float speed = 0.6f;
        [SerializeField] bool moving = true;

        public bool Moving { get => moving; set => moving = value; }

        public void SetPath(Vector3 a, Vector3 b, float s) { pointA = a; pointB = b; speed = s; }

        void Update()
        {
            if (!moving) return;
            float len = Vector3.Distance(pointA, pointB);
            if (len < 1e-4f) return;
            float u = Mathf.PingPong(Time.time * speed / len, 1f);
            Vector3 next = Vector3.Lerp(pointA, pointB, u);
            Vector3 dir = next - transform.position;
            transform.position = next;
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
