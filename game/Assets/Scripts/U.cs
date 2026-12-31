using UnityEngine;

namespace Slap
{
    /// Turns game units (u) into Unity units. 1 Unity unit = 8 u, 1 u = 4 pixels at 720 x 1280.
    public static class U
    {
        public const float K = 1f / 8f;
        public const float Mid = Level.Width / 2;
        public static Vector3 Pos(float x, float y, float z = 0) => new Vector3((x - Mid) * K, y * K, z);
    }
}
