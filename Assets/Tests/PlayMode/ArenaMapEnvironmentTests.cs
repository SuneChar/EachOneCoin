using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ArenaMapEnvironmentTests
{
    [UnityTest]
    public IEnumerator BuildEnvironment_ReplacesVisualWithoutTouchingOtherObjects_AndClearsOnNull()
    {
        var scene = SceneManager.CreateScene("Environment test " + Guid.NewGuid());
        var mapType = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
        var builder = Type.GetType("EachOneCoin.Gameplay.ArenaMapBuilder, Assembly-CSharp", true).GetMethod("BuildEnvironment");
        var field = mapType.GetField("environmentPrefab", BindingFlags.Instance | BindingFlags.NonPublic);
        var map = ScriptableObject.CreateInstance(mapType);
        var visual = new GameObject("Visual source");
        var other = new GameObject("Existing tiles");
        SceneManager.MoveGameObjectToScene(other, scene);
        try
        {
            builder.Invoke(null, new object[] { map, scene });
            Assert.That(scene.rootCount, Is.EqualTo(1));
            field.SetValue(map, visual);
            builder.Invoke(null, new object[] { map, scene });
            var environment = scene.GetRootGameObjects().Single(root => root != other);
            Assert.That(environment.transform.childCount, Is.EqualTo(1));
            Assert.That(environment.transform.GetChild(0).position, Is.EqualTo(Vector3.zero));
            builder.Invoke(null, new object[] { map, scene });
            Assert.That(scene.rootCount, Is.EqualTo(2));
            Assert.That(scene.GetRootGameObjects(), Does.Contain(other));
            field.SetValue(map, null);
            builder.Invoke(null, new object[] { map, scene });
            Assert.That(scene.rootCount, Is.EqualTo(1));
            Assert.That(scene.GetRootGameObjects(), Does.Contain(other));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(map);
            UnityEngine.Object.DestroyImmediate(visual);
            SceneManager.UnloadSceneAsync(scene);
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator BuildEnvironment_RejectsGameplayComponentsBeforeInstantiation()
    {
        var scene = SceneManager.CreateScene("Unsafe environment test " + Guid.NewGuid());
        var mapType = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
        var builder = Type.GetType("EachOneCoin.Gameplay.ArenaMapBuilder, Assembly-CSharp", true).GetMethod("BuildEnvironment");
        var map = ScriptableObject.CreateInstance(mapType);
        var visual = new GameObject("Unsafe source");
        visual.AddComponent<BoxCollider>();
        try
        {
            mapType.GetField("environmentPrefab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(map, visual);
            LogAssert.Expect(LogType.Warning, "地图环境模型只能包含视觉内容，不可包含碰撞体、刚体或脚本；已跳过环境模型。");
            builder.Invoke(null, new object[] { map, scene });
            Assert.That(scene.rootCount, Is.Zero);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(map);
            UnityEngine.Object.DestroyImmediate(visual);
            SceneManager.UnloadSceneAsync(scene);
        }
        yield return null;
    }
}
