using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SlotGame.EditorTools
{
    /// <summary>Small helpers shared by the setup tools.</summary>
    internal static class EditorUtil
    {
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        public static T LoadRequired<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException($"Missing asset: {path} ({typeof(T).Name})");
            return asset;
        }

        public static Sprite Sprite(string relativePath)
        {
            return LoadRequired<Sprite>(SpriteImportSettings.SpriteRoot + relativePath + ".png");
        }

        /// <summary>Assigns a private [SerializeField] object reference by name.</summary>
        public static void Set(Object target, string propertyName, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = Find(so, propertyName);
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string propertyName, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = Find(so, propertyName);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject so, string propertyName)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
                throw new InvalidOperationException($"{so.targetObject.GetType().Name} has no serialized field '{propertyName}'.");
            return prop;
        }
    }
}
