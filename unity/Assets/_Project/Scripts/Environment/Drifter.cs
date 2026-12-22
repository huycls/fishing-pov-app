using UnityEngine;

namespace FishingPOV.Environment
{
    /// <summary>
    /// Trôi chậm theo 1 hướng (mây, thuyền).
    /// - Mây: ra khỏi vùng thì quay lại đầu bên kia.
    /// - Thuyền: pingPong = quay đầu khi tới mép, floatOnWater = nhấp nhô theo sóng.
    /// </summary>
    public class Drifter : MonoBehaviour
    {
        public Vector3 velocity = new Vector3(1f, 0f, 0f);
        public float minX = -160f, maxX = 160f;
        public bool pingPong;
        public bool faceDirection;
        public bool floatOnWater;
        public float floatOffset;

        private void Update()
        {
            var p = transform.position + velocity * Time.deltaTime;
            if (pingPong)
            {
                if ((p.x > maxX && velocity.x > 0f) || (p.x < minX && velocity.x < 0f)) velocity.x = -velocity.x;
            }
            else
            {
                if (velocity.x > 0f && p.x > maxX) p.x = minX;
                if (velocity.x < 0f && p.x < minX) p.x = maxX;
            }
            if (floatOnWater) p.y = WaterSurface.HeightAt(p.x, p.z) + floatOffset;
            transform.position = p;

            if (faceDirection && velocity.sqrMagnitude > 0.0001f)
            {
                var target = Quaternion.LookRotation(new Vector3(velocity.x, 0f, velocity.z));
                if (floatOnWater)
                {
                    var n = Vector3.Slerp(Vector3.up, WaterSurface.NormalAt(p.x, p.z), 0.6f);
                    target = Quaternion.FromToRotation(Vector3.up, n) * target;
                }
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-1.5f * Time.deltaTime));
            }
        }
    }
}
