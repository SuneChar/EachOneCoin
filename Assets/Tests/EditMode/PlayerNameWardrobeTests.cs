using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class PlayerNameWardrobeTests
    {
        private const string SetupMenuHint = "请先在 Unity 执行菜单 EachOneCoin/Setup/Apply Wardrobe Player Name Input";
        private const string WardrobePrefabPath = "Assets/Prefabs/UI/Boot/WardrobePanel.prefab";

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private string previousPlayerName;
        private bool savedPreviousName;

        [SetUp]
        public void SetUp()
        {
            Type storeType = Type.GetType("EachOneCoin.Gameplay.PlayerNameStore, Assembly-CSharp", true);
            MethodInfo load = storeType.GetMethod("LoadPlayerName", BindingFlags.Public | BindingFlags.Static);
            previousPlayerName = (string)load.Invoke(null, new object[] { string.Empty });
            savedPreviousName = true;
            storeType.GetMethod("Clear", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            if (savedPreviousName)
            {
                Type storeType = Type.GetType("EachOneCoin.Gameplay.PlayerNameStore, Assembly-CSharp", true);
                if (string.IsNullOrEmpty(previousPlayerName))
                    storeType.GetMethod("Clear", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
                else
                    storeType.GetMethod("SavePlayerName", new[] { typeof(string) }).Invoke(null, new object[] { previousPlayerName });
                savedPreviousName = false;
            }
        }

        [Test]
        public void PlayerNameStore_LengthValidationAndSanitization_Enforces12Chars()
        {
            Type storeType = Type.GetType("EachOneCoin.Gameplay.PlayerNameStore, Assembly-CSharp", true);
            MethodInfo tryValidate = storeType.GetMethod("TryValidate", BindingFlags.Public | BindingFlags.Static);
            MethodInfo saveWithError = storeType.GetMethod("SavePlayerName", new[] { typeof(string), typeof(string).MakeByRefType(), typeof(string).MakeByRefType() });
            MethodInfo load = storeType.GetMethod("LoadPlayerName", BindingFlags.Public | BindingFlags.Static);

            // Empty falls back to default
            Assert.That(load.Invoke(null, new object[] { "玩家1" }), Is.EqualTo("玩家1"));

            // 12 ASCII letters -> valid
            object[] args12Ascii = { "abcdefghijkl", null, 0, null };
            Assert.That((bool)tryValidate.Invoke(null, args12Ascii), Is.True);
            Assert.That((int)args12Ascii[2], Is.EqualTo(12));

            // 13 ASCII letters -> invalid
            object[] args13Ascii = { "abcdefghijklm", null, 0, null };
            Assert.That((bool)tryValidate.Invoke(null, args13Ascii), Is.False);
            Assert.That((int)args13Ascii[2], Is.EqualTo(13));
            Assert.That((string)args13Ascii[3], Does.Contain("昵称过长"));

            // 12 Chinese chars -> valid
            object[] args12Zh = { "一二三四五六七八九十甲乙", null, 0, null };
            Assert.That((bool)tryValidate.Invoke(null, args12Zh), Is.True);
            Assert.That((int)args12Zh[2], Is.EqualTo(12));

            // 13 Chinese chars -> invalid
            object[] args13Zh = { "一二三四五六七八九十甲乙丙", null, 0, null };
            Assert.That((bool)tryValidate.Invoke(null, args13Zh), Is.False);
            Assert.That((int)args13Zh[2], Is.EqualTo(13));

            // Mixed 12 chars -> valid
            object[] args12Mixed = { "玩家Hero123456", null, 0, null };
            Assert.That((bool)tryValidate.Invoke(null, args12Mixed), Is.True);
            Assert.That((int)args12Mixed[2], Is.EqualTo(12));

            // Rich text brackets and control chars are stripped
            object[] saveValid = { "  <b>勇士</b>\r\n ", null, null };
            Assert.That((bool)saveWithError.Invoke(null, saveValid), Is.True);
            string saved = (string)saveValid[1];
            Assert.That(saved, Does.Not.Contain("<"));
            Assert.That(saved, Does.Not.Contain(">"));
            Assert.That(load.Invoke(null, new object[] { "玩家1" }), Is.EqualTo(saved));

            // Saving an over-limit name fails without overwriting previously saved valid name
            object[] saveOver = { "一二三四五六七八九十甲乙丙", null, null };
            Assert.That((bool)saveWithError.Invoke(null, saveOver), Is.False);
            Assert.That(load.Invoke(null, new object[] { "玩家1" }), Is.EqualTo(saved));
        }

        [Test]
        public void RoomState_PlayerName_PreservedAcrossReconnectAndClearedOnRelease()
        {
            Type roomStateType = Type.GetType("EachOneCoin.Networking.RoomState, Assembly-CSharp", true);
            object room = Activator.CreateInstance(roomStateType);

            MethodInfo addWithProfile = roomStateType.GetMethod("AddWithProfile", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo setPlayerName = roomStateType.GetMethod("SetPlayerName", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo nameAt = roomStateType.GetMethod("NameAt", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo tokenAt = roomStateType.GetMethod("TokenAt", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo reserve = roomStateType.GetMethod("Reserve", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo reclaim = roomStateType.GetMethod("Reclaim", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo release = roomStateType.GetMethod("Release", BindingFlags.Public | BindingFlags.Instance);

            int hostSlot = (int)addWithProfile.Invoke(room, new object[] { 10, (byte)0, "房主小明" });
            int guestSlot = (int)addWithProfile.Invoke(room, new object[] { 20, (byte)1, "客机小红" });
            Assert.That(hostSlot, Is.EqualTo(0));
            Assert.That(guestSlot, Is.EqualTo(1));
            Assert.That(nameAt.Invoke(room, new object[] { 0 }), Is.EqualTo("房主小明"));
            Assert.That(nameAt.Invoke(room, new object[] { 1 }), Is.EqualTo("客机小红"));

            Assert.That((bool)setPlayerName.Invoke(room, new object[] { 20, "改名后小红" }), Is.True);
            Assert.That(nameAt.Invoke(room, new object[] { 1 }), Is.EqualTo("改名后小红"));

            string guestToken = (string)tokenAt.Invoke(room, new object[] { 1 });
            Assert.That((bool)reserve.Invoke(room, new object[] { 20, 10d }), Is.True);
            Assert.That((int)reclaim.Invoke(room, new object[] { 99, guestToken, 12d }), Is.EqualTo(1));
            Assert.That(nameAt.Invoke(room, new object[] { 1 }), Is.EqualTo("改名后小红"));

            release.Invoke(room, new object[] { 1 });
            Assert.That(nameAt.Invoke(room, new object[] { 1 }), Is.EqualTo(string.Empty));
        }

        [Test]
        public void WardrobeUI_ManualSave_KeepsImeInputUnclippedAndShowsOverLimitError()
        {
            Type wardrobeType = Type.GetType("WardrobeUI, Assembly-CSharp", true);
            Type nameViewType = Type.GetType("WardrobePlayerNameView, Assembly-CSharp", true);
            Type inputFieldType = Type.GetType("TMPro.TMP_InputField, Unity.TextMeshPro", true);
            Type tmpUguiType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);
            Type storeType = Type.GetType("EachOneCoin.Gameplay.PlayerNameStore, Assembly-CSharp", true);

            GameObject root = new GameObject("TestWardrobeRoot");
            createdObjects.Add(root);
            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);

            GameObject row = new GameObject("PlayerNameRow", typeof(RectTransform));
            row.transform.SetParent(panel.transform, false);
            Component nameView = row.AddComponent(nameViewType);

            GameObject inputGo = new GameObject("PlayerNameInput", typeof(RectTransform));
            inputGo.transform.SetParent(row.transform, false);
            Component inputField = inputGo.AddComponent(inputFieldType);

            GameObject saveGo = new GameObject("SaveButton", typeof(RectTransform));
            saveGo.transform.SetParent(row.transform, false);
            Button saveButton = saveGo.AddComponent<Button>();

            GameObject statusGo = new GameObject("StatusText", typeof(RectTransform));
            statusGo.transform.SetParent(panel.transform, false);
            Component statusText = statusGo.AddComponent(tmpUguiType);

            SetField(nameView, "playerNameInput", inputField);
            SetField(nameView, "savePlayerNameButton", saveButton);
            SetField(nameView, "playerNameStatusText", statusText);

            Component wardrobe = root.AddComponent(wardrobeType);
            SetField(wardrobe, "panel", panel);

            // Force a non-zero characterLimit before Open to prove Open resets it to 0 for IME safety
            PropertyInfo charLimitProp = inputFieldType.GetProperty("characterLimit", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo inputTextProp = inputFieldType.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo statusTextProp = tmpUguiType.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
            charLimitProp.SetValue(inputField, 12);

            wardrobeType.GetMethod("Open", BindingFlags.Public | BindingFlags.Instance).Invoke(wardrobe, new object[] { false });
            Assert.That((int)charLimitProp.GetValue(inputField), Is.EqualTo(0), "TMP_InputField.characterLimit 必须为 0，避免手机输入法拼音预输入被截断。");

            MethodInfo saveMethod = wardrobeType.GetMethod("SavePlayerName", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo loadMethod = storeType.GetMethod("LoadPlayerName", BindingFlags.Public | BindingFlags.Static);

            // Over-limit input: rejected on save, raw input preserved, error shown
            const string overLimit = "一二三四五六七八九十甲乙丙";
            inputTextProp.SetValue(inputField, overLimit);
            Assert.That((bool)saveMethod.Invoke(wardrobe, null), Is.False);
            Assert.That((string)inputTextProp.GetValue(inputField), Is.EqualTo(overLimit));
            Assert.That((string)statusTextProp.GetValue(statusText), Does.Contain("昵称过长"));
            Assert.That((string)loadMethod.Invoke(null, new object[] { string.Empty }), Is.EqualTo(string.Empty));

            // Valid 12-char input: saved and confirmed
            const string validName = "一二三四五六七八九十甲乙";
            inputTextProp.SetValue(inputField, validName);
            Assert.That((bool)saveMethod.Invoke(wardrobe, null), Is.True);
            Assert.That((string)loadMethod.Invoke(null, new object[] { string.Empty }), Is.EqualTo(validName));
            Assert.That((string)statusTextProp.GetValue(statusText), Is.EqualTo("昵称已保存"));

            // Empty input: restores default
            inputTextProp.SetValue(inputField, "   ");
            Assert.That((bool)saveMethod.Invoke(wardrobe, null), Is.True);
            Assert.That((string)loadMethod.Invoke(null, new object[] { "玩家1" }), Is.EqualTo("玩家1"));
            Assert.That((string)statusTextProp.GetValue(statusText), Is.EqualTo("已恢复默认昵称"));
        }

        [Test]
        public void WardrobePanelPrefab_SelfContainsPlayerNameViewWithoutSceneEditsOrLegacyComponents()
        {
            Type inputFieldType = Type.GetType("TMPro.TMP_InputField, Unity.TextMeshPro", true);
            Type tmpTextType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);
            Type nameViewType = Type.GetType("WardrobePlayerNameView, Assembly-CSharp", true);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WardrobePrefabPath);
            Assert.That(prefab, Is.Not.Null, "Missing WardrobePanel.prefab.");

            Transform rowTransform = prefab.transform.Find("PlayerNameRow");
            Transform inputTransform = prefab.transform.Find("PlayerNameRow/PlayerNameInput");
            Transform saveButtonTransform = prefab.transform.Find("PlayerNameRow/SaveNameButton");
            Transform statusTransform = prefab.transform.Find("PlayerNameStatusText");

            Assert.That(rowTransform, Is.Not.Null, SetupMenuHint);
            Assert.That(inputTransform, Is.Not.Null, SetupMenuHint);
            Assert.That(saveButtonTransform, Is.Not.Null, SetupMenuHint);
            Assert.That(statusTransform, Is.Not.Null, SetupMenuHint);

            Component nameView = rowTransform.GetComponent(nameViewType);
            Assert.That(nameView, Is.Not.Null, SetupMenuHint);
            SerializedObject viewSo = new SerializedObject(nameView);
            Assert.That(viewSo.FindProperty("playerNameInput").objectReferenceValue, Is.Not.Null, SetupMenuHint);
            Assert.That(viewSo.FindProperty("savePlayerNameButton").objectReferenceValue, Is.Not.Null, SetupMenuHint);
            Assert.That(viewSo.FindProperty("playerNameStatusText").objectReferenceValue, Is.Not.Null, SetupMenuHint);

            Component inputField = inputTransform.GetComponent(inputFieldType);
            Assert.That(inputField, Is.Not.Null, "PlayerNameInput 必须使用 TMP_InputField。");
            int charLimit = (int)inputFieldType.GetProperty("characterLimit", BindingFlags.Public | BindingFlags.Instance).GetValue(inputField);
            Assert.That(charLimit, Is.EqualTo(0), "WardrobePanel.prefab 的 PlayerNameInput.characterLimit 必须为 0。");
            Assert.That(saveButtonTransform.GetComponent<Button>(), Is.Not.Null);
            Assert.That(statusTransform.GetComponent(tmpTextType), Is.Not.Null);
            Assert.That(prefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0), "WardrobePanel.prefab 不应包含旧版 UI.Text。");
            Assert.That(prefab.GetComponentsInChildren<InputField>(true).Length, Is.EqualTo(0), "WardrobePanel.prefab 不应包含旧版 UI.InputField。");
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(field, Is.Not.Null, "Missing private field: " + fieldName);
            field.SetValue(target, value);
        }
    }
}
