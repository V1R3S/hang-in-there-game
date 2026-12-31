using UnityEngine;

namespace Slap
{
    /// The list of files the game uses. Filled automatically by "Slap/Collect assets" (tools/make does it for you).
    public class GameAssets : ScriptableObject
    {
        public Tuning tuning;
        public TextAsset level, menu;
        public TextAsset artIndex;
        public Texture2D[] atlases = new Texture2D[0];
        public AudioClip[] sounds = new AudioClip[0];
        public Shader[] shaders = new Shader[0];

        static GameAssets it;
        public static GameAssets It => it != null ? it : it = Resources.Load<GameAssets>("GameAssets");
    }
}
