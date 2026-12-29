using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public sealed class MapSceneTests
    {
        /// <summary>マップのシーンにはカメラが置かれていない。カメラは FieldLifetimeScope が生成するので、置いたままだと2台になる。</summary>
        /// <param name="path">確かめるシーンのパス。</param>
        [TestCaseSource(nameof(MapScenePaths))]
        public void MapScene_HasNoCamera(string path)
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                IEnumerable<string> cameras = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Camera>(includeInactive: true))
                    .Select(camera => camera.name);

                Assert.That(cameras, Is.Empty);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static IEnumerable<string> MapScenePaths()
        {
            return AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Maps" }).Select(AssetDatabase.GUIDToAssetPath);
        }
    }
}
