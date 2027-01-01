using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Field;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    /// <summary>自作のコンポーネントの [SerializeField] の参照が、設定されていないまま残っていないかを確かめる。</summary>
    public sealed class SerializedReferenceTests
    {
        private GameObject? _created;

        [TearDown]
        public void DestroyCreated()
        {
            if (_created != null) UnityEngine.Object.DestroyImmediate(_created);
        }

        /// <summary>シーンに置いた自作のコンポーネントは、[SerializeField] の参照がすべて設定されている。</summary>
        /// <param name="path">確かめるシーンのパス。</param>
        [TestCaseSource(nameof(ScenePaths))]
        public void Scene_HasNoUnassignedReferences(string path)
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                Assert.That(scene.GetRootGameObjects().SelectMany(UnassignedReferencesIn), Is.Empty);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>プレハブに付けた自作のコンポーネントは、[SerializeField] の参照がすべて設定されている。</summary>
        /// <param name="path">確かめるプレハブのパス。</param>
        [TestCaseSource(nameof(PrefabPaths))]
        public void Prefab_HasNoUnassignedReferences(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            Assert.That(UnassignedReferencesIn(prefab), Is.Empty);
        }

        /// <summary>参照を設定していないコンポーネントがあると、その場所とフィールドの名前が見つかる。</summary>
        [Test]
        public void UnassignedReferencesIn_NewFieldLifetimeScope_ReportsEachField()
        {
            _created = new GameObject("Scope", typeof(FieldLifetimeScope));

            Assert.That(UnassignedReferencesIn(_created), Is.EqualTo(new[]
            {
                "Scope: FieldLifetimeScope._cameraPrefab",
                "Scope: FieldLifetimeScope._ground",
            }));
        }

        private static IEnumerable<string> ScenePaths()
        {
            return AssetPaths("t:Scene");
        }

        private static IEnumerable<string> PrefabPaths()
        {
            return AssetPaths("t:Prefab");
        }

        private static IEnumerable<string> AssetPaths(string filter)
        {
            return AssetDatabase.FindAssets(filter, new[] { "Assets/_Project" }).Select(AssetDatabase.GUIDToAssetPath);
        }

        private static IEnumerable<string> UnassignedReferencesIn(GameObject root)
        {
            return root.GetComponentsInChildren<MonoBehaviour>(includeInactive: true)
                // スクリプトが見つからないコンポーネントは null になる
                .Where(component => component != null)
                .SelectMany(component => UnassignedFieldsOf(component)
                    .Select(field => $"{component.name}: {component.GetType().Name}.{field}"));
        }

        private static IEnumerable<string> UnassignedFieldsOf(MonoBehaviour component)
        {
            using var serialized = new SerializedObject(component);
            foreach (FieldInfo field in OwnSerializedFieldsOf(component.GetType()))
            {
                SerializedProperty property = serialized.FindProperty(field.Name);
                SerializedProperty end = property.GetEndProperty();
                // 配列の要素と、入れ子にしたクラスの中の参照も調べる
                do
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null)
                    {
                        yield return property.propertyPath;
                    }
                }
                while (property.Next(enterChildren: property.propertyType == SerializedPropertyType.Generic) && !SerializedProperty.EqualContents(property, end));
            }
        }

        /// <summary>継承元も含めて、自作のクラスが宣言した [SerializeField] のフィールドを返す。ライブラリのクラスのフィールドは、空でもよいことがあるので含めない。</summary>
        /// <param name="type">調べるコンポーネントの型。</param>
        /// <returns>見つかったフィールド。</returns>
        private static IEnumerable<FieldInfo> OwnSerializedFieldsOf(Type type)
        {
            for (Type current = type; current.Assembly.GetName().Name.StartsWith("Game."); current = current.BaseType)
            {
                foreach (FieldInfo field in current.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (field.IsDefined(typeof(SerializeField))) yield return field;
                }
            }
        }
    }
}
