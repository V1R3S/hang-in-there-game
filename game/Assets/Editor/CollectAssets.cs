using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Slap.EditorTools
{
    /// Puts every texture, sound and shader of the game into Resources/GameAssets, so no file has to be dragged by hand.
    public static class CollectAssets
    {
        public static void FromCommandLine() { Debug.Log("[CollectAssets] " + Run()); EditorApplication.Exit(0); }

        [MenuItem("Slap/Collect assets")]
        public static string Run()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory("Assets/Resources");
            var t = Load<Tuning>("Assets/Resources/Tuning.asset");
            var g = Load<GameAssets>("Assets/Resources/GameAssets.asset");
            g.tuning = t;
            g.level = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Level/level.txt");
            g.menu = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Level/menu.txt");
            g.artIndex = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/index.txt");
            g.atlases = All<Texture2D>("t:Texture2D", "Assets/Art");
            g.sounds = All<AudioClip>("t:AudioClip", "Assets/Audio");
            g.shaders = All<Shader>("t:Shader", "Assets/Shaders");
            EditorUtility.SetDirty(g);
            AssetDatabase.SaveAssets();
            return $"atlases {g.atlases.Length}, sounds {g.sounds.Length}, shaders {g.shaders.Length}";
        }

        static T Load<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static T[] All<T>(string filter, string folder) where T : Object =>
            AssetDatabase.FindAssets(filter, new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<T>).Where(a => a != null).ToArray();
    }
}
