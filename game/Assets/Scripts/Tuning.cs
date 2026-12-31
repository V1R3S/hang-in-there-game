using UnityEngine;

namespace Slap
{
    /// The feel of the game. Open Assets/Resources/Tuning in Unity and change the numbers there.
    [CreateAssetMenu(menuName = "Slap/Tuning")]
    public class Tuning : ScriptableObject
    {
        public TuningData data = new TuningData();
    }
}
