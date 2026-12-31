using UnityEngine;

namespace Slap
{
    /// Time for everything that moves. While the capture tool films, every frame is exactly 1/60 second.
    public static class Clock
    {
        public static float Dt => Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        public static float Now => Time.captureDeltaTime > 0 ? Time.time : Time.unscaledTime;
    }
}
