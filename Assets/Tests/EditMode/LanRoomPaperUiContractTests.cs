using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection;
using EachOneCoin.Networking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class LanRoomPaperUiContractTests
    {
        private const string LanRoomPrefabPath = "Assets/Prefabs/UI/Boot/LanRoomPanel.prefab";
        private const string WardrobePrefabPath = "Assets/Prefabs/UI/Boot/WardrobePanel.prefab";
        private const string AppearanceCatalogPath = "Assets/Data/Characters/Appearances/DefaultAppearanceCatalog.asset";
        private const string EmptyAppearancePath = "Assets/Data/Characters/Appearances/Appearance_None.asset";
        private const string PortraitDefaultPath = "Assets/Art/UI/HUD/PlayerStatus/PortraitDefault.asset";
        private const string ExpectedPhase4MenuPath = "EachOneCoin/Setup/MainMenu/Apply Phase 4 (LanRoomPanel)";

        private readonly List<GameObject> createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private static Type ResolveRuntimeType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp", true);
        }

        private static Type ResolveEditorType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp-Editor", true);
        }

        private static Type ResolveTypeAcrossLoadedAssemblies(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type t = assemblies[i].GetType(fullName, false);
                if (t != null) return t;
            }
            throw new TypeLoadException("Unable to resolve type across loaded assemblies: " + fullName);
        }

        [Test]
        public void LanRoomUI_IsDecoupledFromBootMenu_WithSingleInitializeOverload()
        {
            Type bootMenuType = ResolveRuntimeType("BootMenu");
            Type lanHostType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.IBootLanRoomHost");
            Type transitionHostType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.IBootTransitionHost");
            Type lanRoomUiType = ResolveRuntimeType("LanRoomUI");

            Assert.That(lanHostType.IsInterface, Is.True, "IBootLanRoomHost 必须为接口");
            Assert.That(lanHostType.IsAssignableFrom(bootMenuType), Is.True, "BootMenu 必须实现 IBootLanRoomHost");
            Assert.That(
                transitionHostType.GetMethod("RequestCloseLanRoom", new[] { typeof(Action) }),
                Is.Not.Null,
                "IBootTransitionHost 必须声明 RequestCloseLanRoom(Action)");

            const BindingFlags allInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo[] fields = lanRoomUiType.GetFields(allInstance);
            for (int i = 0; i < fields.Length; i++)
            {
                Assert.That(
                    fields[i].FieldType,
                    Is.Not.EqualTo(bootMenuType),
                    "LanRoomUI 不得直接持有 BootMenu 字段: " + fields[i].Name);
            }

            MethodInfo[] inits = Array.FindAll(
                lanRoomUiType.GetMethods(allInstance | BindingFlags.DeclaredOnly),
                m => m.Name == "Initialize");
            Assert.That(inits.Length, Is.EqualTo(1), "LanRoomUI.Initialize 必须仅保留单一重载");

            ParameterInfo[] parameters = inits[0].GetParameters();
            Assert.That(parameters.Length, Is.EqualTo(1));
            Assert.That(parameters[0].ParameterType, Is.EqualTo(lanHostType), "LanRoomUI.Initialize 必须接收 IBootLanRoomHost");
        }

        [Test]
        public void LanQrCodeTextureBuilder_FourColorQr_EncodesFourFactionColorsAndDecodesViaZxing()
        {
            Type builderType = ResolveRuntimeType("EachOneCoin.Networking.LanQrCodeTextureBuilder");
            MethodInfo buildMethod = builderType.GetMethod(
                "BuildFourColorQrTexture",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(string), typeof(int), typeof(int) },
                null);
            Assert.That(buildMethod, Is.Not.Null, "LanQrCodeTextureBuilder 缺少 BuildFourColorQrTexture(string, int, int)");

            Color32 inkCharcoal = (Color32)builderType.GetField("InkCharcoal", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color32 vermilion = (Color32)builderType.GetField("FinderTopLeftVermilion", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color32 amber = (Color32)builderType.GetField("FinderTopRightAmber", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color32 cobalt = (Color32)builderType.GetField("FinderBottomLeftCobalt", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color32 emerald = (Color32)builderType.GetField("AlignBottomRightEmerald", BindingFlags.Public | BindingFlags.Static).GetValue(null);

            IPAddress expectedIp = IPAddress.Parse("192.168.1.42");
            const ushort expectedPort = 7777;
            string payload = LanInvitation.Encode(expectedIp, expectedPort);

            Texture2D tex = (Texture2D)buildMethod.Invoke(null, new object[] { payload, 256, 2 });
            Assert.That(tex, Is.Not.Null, "生成的四色二维码纹理不能为空");
            try
            {
                Assert.That(tex.width, Is.GreaterThanOrEqualTo(128));
                Assert.That(tex.height, Is.EqualTo(tex.width));

                Color32[] pixels = tex.GetPixels32();
                bool hasInk = false;
                bool hasVermilion = false;
                bool hasAmber = false;
                bool hasCobalt = false;
                bool hasEmerald = false;

                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 c = pixels[i];
                    if (Color32Equals(c, inkCharcoal)) hasInk = true;
                    else if (Color32Equals(c, vermilion)) hasVermilion = true;
                    else if (Color32Equals(c, amber)) hasAmber = true;
                    else if (Color32Equals(c, cobalt)) hasCobalt = true;
                    else if (Color32Equals(c, emerald)) hasEmerald = true;
                }

                Assert.That(hasInk, Is.True, "二维码应包含炭墨数据模块");
                Assert.That(hasVermilion, Is.True, "二维码左上定位芯应包含朱红色");
                Assert.That(hasAmber, Is.True, "二维码右上定位芯应包含琥珀金色");
                Assert.That(hasCobalt, Is.True, "二维码左下定位芯应包含钴蓝色");
                Assert.That(hasEmerald, Is.True, "二维码右下对齐点应包含翠绿色");

                // 使用 ZXing.BarcodeReaderGeneric 无损解码验证
                Type readerType = ResolveTypeAcrossLoadedAssemblies("ZXing.BarcodeReaderGeneric");
                Type optionsType = ResolveTypeAcrossLoadedAssemblies("ZXing.Common.DecodingOptions");
                Type barcodeFormatType = ResolveTypeAcrossLoadedAssemblies("ZXing.BarcodeFormat");
                Type luminanceType = ResolveTypeAcrossLoadedAssemblies("ZXing.RGBLuminanceSource");
                Type bitmapFormatType = luminanceType.GetNestedType("BitmapFormat", BindingFlags.Public);

                object reader = Activator.CreateInstance(readerType);
                readerType.GetProperty("AutoRotate")?.SetValue(reader, true);

                object options = Activator.CreateInstance(optionsType);
                optionsType.GetProperty("TryHarder")?.SetValue(options, true);
                Type listFormatType = typeof(List<>).MakeGenericType(barcodeFormatType);
                object formatList = Activator.CreateInstance(listFormatType);
                listFormatType.GetMethod("Add").Invoke(formatList, new[] { Enum.Parse(barcodeFormatType, "QR_CODE") });
                optionsType.GetProperty("PossibleFormats")?.SetValue(options, formatList);
                readerType.GetProperty("Options")?.SetValue(reader, options);

                byte[] rgbaBytes = new byte[pixels.Length * 4];
                for (int i = 0; i < pixels.Length; i++)
                {
                    int n = i * 4;
                    rgbaBytes[n] = pixels[i].r;
                    rgbaBytes[n + 1] = pixels[i].g;
                    rgbaBytes[n + 2] = pixels[i].b;
                    rgbaBytes[n + 3] = pixels[i].a;
                }

                object rgba32Enum = Enum.Parse(bitmapFormatType, "RGBA32");
                object luminanceSource = Activator.CreateInstance(
                    luminanceType,
                    new object[] { rgbaBytes, tex.width, tex.height, rgba32Enum });

                Type baseLuminanceType = ResolveTypeAcrossLoadedAssemblies("ZXing.LuminanceSource");
                MethodInfo decodeMethod = readerType.GetMethod(
                    "Decode",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new[] { baseLuminanceType },
                    null);
                Assert.That(decodeMethod, Is.Not.Null, "ZXing.BarcodeReaderGeneric.Decode(LuminanceSource) 未找到");

                object result = decodeMethod.Invoke(reader, new[] { luminanceSource });
                Assert.That(result, Is.Not.Null, "四阵营色二维码必须能被 ZXing.BarcodeReaderGeneric 无损解码");

                string decodedText = result.GetType().GetProperty("Text")?.GetValue(result) as string;
                Assert.That(decodedText, Is.EqualTo(payload));
                Assert.That(LanInvitation.TryDecode(decodedText, out IPAddress decodedIp, out ushort decodedPort), Is.True);
                Assert.That(decodedIp, Is.EqualTo(expectedIp));
                Assert.That(decodedPort, Is.EqualTo(expectedPort));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void RoomState_FreeFourSeatSwap_UpdatesHostSlotAndProtectsHostFromReserve()
        {
            Type roomStateType = ResolveRuntimeType("EachOneCoin.Networking.RoomState");
            object room = Activator.CreateInstance(roomStateType);

            PropertyInfo hostSlotProp = roomStateType.GetProperty("HostSlot", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(hostSlotProp, Is.Not.Null, "RoomState 缺少 HostSlot 属性");

            MethodInfo add = roomStateType.GetMethod("Add", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo slotOf = roomStateType.GetMethod("SlotOf", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo isOccupied = roomStateType.GetMethod("IsOccupied", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo isReserved = roomStateType.GetMethod("IsReserved", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo tokenAt = roomStateType.GetMethod("TokenAt", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo tryMoveOrSwap = roomStateType.GetMethod("TryMoveOrSwapSeat", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo reserve = roomStateType.GetMethod("Reserve", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo reclaim = roomStateType.GetMethod("Reclaim", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(tryMoveOrSwap, Is.Not.Null, "RoomState 缺少 TryMoveOrSwapSeat(int, int)");

            Assert.That((int)add.Invoke(room, new object[] { 100 }), Is.EqualTo(0));
            Assert.That((int)add.Invoke(room, new object[] { 101 }), Is.EqualTo(1));
            Assert.That((int)add.Invoke(room, new object[] { 102 }), Is.EqualTo(2));
            Assert.That((int)hostSlotProp.GetValue(room), Is.EqualTo(0));

            // 1. 访客 101 移至空位 3
            Assert.That((bool)tryMoveOrSwap.Invoke(room, new object[] { 101, 3 }), Is.True);
            Assert.That((int)slotOf.Invoke(room, new object[] { 101 }), Is.EqualTo(3));
            Assert.That((bool)isOccupied.Invoke(room, new object[] { 1 }), Is.False);
            Assert.That((int)hostSlotProp.GetValue(room), Is.EqualTo(0));

            // 2. 房主 100（0号位）与访客 102（2号位）互换 -> HostSlot 更新为 2
            Assert.That((bool)tryMoveOrSwap.Invoke(room, new object[] { 100, 2 }), Is.True);
            Assert.That((int)slotOf.Invoke(room, new object[] { 100 }), Is.EqualTo(2));
            Assert.That((int)slotOf.Invoke(room, new object[] { 102 }), Is.EqualTo(0));
            Assert.That((int)hostSlotProp.GetValue(room), Is.EqualTo(2), "房主移至 2 号位后 HostSlot 必须更新为 2");

            // 3. 新房主席位（2号位）拒绝 Reserve
            Assert.That((bool)reserve.Invoke(room, new object[] { 100, 10d }), Is.False, "房主所在席位不得被 Reserve");

            // 4. 原 0 号位现为访客 102，可正常 Reserve
            string guestToken = (string)tokenAt.Invoke(room, new object[] { 0 });
            Assert.That(guestToken, Is.Not.Null.And.Not.Empty);
            Assert.That((bool)reserve.Invoke(room, new object[] { 102, 10d }), Is.True, "非房主的 0 号位访客应允许 Reserve");
            Assert.That((bool)isReserved.Invoke(room, new object[] { 0 }), Is.True);

            // 5. 拒绝向 Reserved 席位换位，并拒绝越界索引
            Assert.That((bool)tryMoveOrSwap.Invoke(room, new object[] { 101, 0 }), Is.False, "不得向 Reserved 席位换位");
            Assert.That((bool)tryMoveOrSwap.Invoke(room, new object[] { 101, -1 }), Is.False, "不得向负索引换位");
            Assert.That((bool)tryMoveOrSwap.Invoke(room, new object[] { 101, 4 }), Is.False, "不得向越界索引换位");
            Assert.That((bool)tryMoveOrSwap.Invoke(room, new object[] { 101, 3 }), Is.False, "原地换位应返回 false");

            // 6. 原 0 号位访客可正常 Reclaim
            int reclaimedSlot = (int)reclaim.Invoke(room, new object[] { 202, guestToken, 12d });
            Assert.That(reclaimedSlot, Is.EqualTo(0), "非房主的 0 号位访客应可正常 Reclaim");
            Assert.That((int)slotOf.Invoke(room, new object[] { 202 }), Is.EqualTo(0));
            Assert.That((bool)isReserved.Invoke(room, new object[] { 0 }), Is.False);
        }

        [Test]
        public void BootLanRoomSetupUtility_ExposesExpectedMenuPathAndMethods()
        {
            Type utilityType = ResolveEditorType("EachOneCoin.Editor.BootLanRoomSetupUtility");

            FieldInfo menuPathField = utilityType.GetField("MenuPath", BindingFlags.Public | BindingFlags.Static);
            Assert.That(menuPathField, Is.Not.Null, "缺少公开常量 MenuPath");
            Assert.That(menuPathField.GetRawConstantValue(), Is.EqualTo(ExpectedPhase4MenuPath));

            MethodInfo applyAll = utilityType.GetMethod("ApplyAllPhase4", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            Assert.That(applyAll, Is.Not.Null, "缺少公开静态方法 ApplyAllPhase4()");

            MenuItem menuAttr = Attribute.GetCustomAttribute(applyAll, typeof(MenuItem)) as MenuItem;
            Assert.That(menuAttr, Is.Not.Null, "ApplyAllPhase4 必须挂载 [MenuItem]");
            Assert.That(menuAttr.menuItem, Is.EqualTo(ExpectedPhase4MenuPath));

            MethodInfo applyPanel = utilityType.GetMethod("ApplyLanRoomPanel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            Assert.That(applyPanel, Is.Not.Null, "缺少公开静态方法 ApplyLanRoomPanel()");
        }

        [Test]
        public void LanRoomPanelPrefab_HasZeroMissingScriptsAndValidPaperRefsWhenUpgraded()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LanRoomPrefabPath);
            Assert.That(prefab, Is.Not.Null, LanRoomPrefabPath);

            AssertNoMissingScripts(prefab, LanRoomPrefabPath);
            Assert.That(prefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0), "LanRoomPanel.prefab 不应包含旧版 UnityEngine.UI.Text");
            Assert.That(prefab.GetComponentsInChildren<InputField>(true).Length, Is.EqualTo(0), "LanRoomPanel.prefab 不应包含旧版 UnityEngine.UI.InputField");

            Type paperRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.LanRoomPaperViewRefs");
            Component paperRefs = prefab.GetComponent(paperRefsType);
            if (paperRefs == null) return;

            Assert.That(prefab.activeSelf, Is.False, "LanRoomPanel 根必须保持 inactive");

            Type fitterType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter");
            Type followerType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootAnchorFollower");

            var so = new SerializedObject(paperRefs);

            string[] singleRefFields =
            {
                "stageBox",
                "stageFitter",
                "returnCornerFold",
                "returnFoldMainLabel",
                "returnFoldSubLabel",
                "statusDotImage",
                "ticketBandTitleText",
                "ticketBandCodeText",
                "idlePaneRoot",
                "hostPaneRoot",
                "scanPaneRoot",
                "guestPaneRoot",
                "qrStickerRoot",
                "guestAddressText",
                "guestLeaveButton",
                "stampNoticeText",
                "stampNoticeGroup",
                "footerHintText",
                "legacyBridgeRoot"
            };
            for (int i = 0; i < singleRefFields.Length; i++)
            {
                AssertSerializedRefNotNull(so, singleRefFields[i], "LanRoomPaperViewRefs");
            }

            Component fitter = so.FindProperty("stageFitter").objectReferenceValue as Component;
            Assert.That((bool)fitterType.GetProperty("ApplySafeArea", BindingFlags.Public | BindingFlags.Instance).GetValue(fitter), Is.True,
                "LanRoomPaperViewRefs.stageFitter.ApplySafeArea 必须为 true");

            SerializedProperty seatSlotsProp = AssertSerializedArrayNotNull(so, "seatSlots", 4, "LanRoomPaperViewRefs");
            AssertSerializedArrayNotNull(so, "difficultyDiamondIcons", 3, "LanRoomPaperViewRefs");

            string[] seatRefFields =
            {
                "seatButton",
                "occupiedRoot",
                "stickyPaperImage",
                "washiTapeImage",
                "portraitMaskImage",
                "portraitBackdropImage",
                "portraitBaseImage",
                "portraitOverlayContainer",
                "portraitFrameImage",
                "defaultPortraitSprite",
                "playerNameText",
                "outfitNameText",
                "hostCrownObject",
                "selfTagObject",
                "wardrobeBadgeMount",
                "emptyPadRoot",
                "emptyHintText"
            };
            string[] wardrobeSeatRefFields =
            {
                "previewSportScarf",
                "previewSportCap",
                "previewSportVisor",
                "previewHeadset",
                "previewMedalSash",
                "extraAccessoryPreview"
            };
            SerializedProperty wardrobeAccPreviewsProp = null;
            GameObject wardrobePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WardrobePrefabPath);
            if (wardrobePrefab != null)
            {
                Type wardrobeRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.WardrobePaperViewRefs");
                Component wardrobeRefs = wardrobePrefab.GetComponent(wardrobeRefsType);
                if (wardrobeRefs != null)
                {
                    wardrobeAccPreviewsProp = new SerializedObject(wardrobeRefs).FindProperty("accessoryPreviews");
                }
            }
            for (int i = 0; i < 4; i++)
            {
                Component seatView = seatSlotsProp.GetArrayElementAtIndex(i).objectReferenceValue as Component;
                Assert.That(seatView, Is.Not.Null, "seatSlots[" + i + "] 为空");
                var seatSo = new SerializedObject(seatView);
                Assert.That(seatSo.FindProperty("seatIndex").intValue, Is.EqualTo(i), "seatSlots[" + i + "].seatIndex 不匹配");
                for (int f = 0; f < seatRefFields.Length; f++)
                {
                    AssertSerializedRefNotNull(seatSo, seatRefFields[f], "LanRoomSeatStickyView[" + i + "]");
                }

                if (FindDescendantByName(seatView.transform, "PortraitRoot") != null)
                {
                    for (int f = 0; f < wardrobeSeatRefFields.Length; f++)
                    {
                        AssertSerializedRefNotNull(seatSo, wardrobeSeatRefFields[f], "LanRoomSeatStickyView[" + i + "]");
                    }

                    if (wardrobeAccPreviewsProp != null)
                    {
                        SerializedProperty seatAccProp = seatSo.FindProperty("accessoryPreviews");
                        Assert.That(seatAccProp, Is.Not.Null, "LanRoomSeatStickyView[" + i + "] 缺少 accessoryPreviews");
                        Assert.That(seatAccProp.arraySize, Is.EqualTo(wardrobeAccPreviewsProp.arraySize),
                            "LanRoomSeatStickyView[" + i + "].accessoryPreviews 长度应与 WardrobePanel 一致");
                        for (int k = 0; k < wardrobeAccPreviewsProp.arraySize; k++)
                        {
                            SerializedProperty srcElem = wardrobeAccPreviewsProp.GetArrayElementAtIndex(k);
                            SerializedProperty dstElem = seatAccProp.GetArrayElementAtIndex(k);
                            Assert.That(dstElem.FindPropertyRelative("profile").objectReferenceValue,
                                Is.EqualTo(srcElem.FindPropertyRelative("profile").objectReferenceValue),
                                "LanRoomSeatStickyView[" + i + "].accessoryPreviews[" + k + "].profile 不匹配");
                            var srcImg = srcElem.FindPropertyRelative("image").objectReferenceValue as Image;
                            var dstImg = dstElem.FindPropertyRelative("image").objectReferenceValue as Image;
                            Assert.That(dstImg, Is.Not.Null, "LanRoomSeatStickyView[" + i + "].accessoryPreviews[" + k + "].image 为空");
                            Assert.That(dstImg.sprite, Is.Not.Null, "LanRoomSeatStickyView[" + i + "].accessoryPreviews[" + k + "].sprite 为空");
                            if (srcImg != null && srcImg.rectTransform.localScale.x < 0f)
                            {
                                Assert.That(dstImg.rectTransform.localScale.x, Is.LessThan(0f),
                                    "LanRoomSeatStickyView[" + i + "].accessoryPreviews[" + k + "] 应保留水平翻转");
                            }
                        }
                    }
                }
            }

            // 校验 MapSelectButton 与 NpcDifficultyButton 仍为根直接子节点且挂 BootAnchorFollower
            foreach (string directButtonName in new[] { "MapSelectButton", "NpcDifficultyButton" })
            {
                Transform directBtn = prefab.transform.Find(directButtonName);
                Assert.That(directBtn, Is.Not.Null, directButtonName + " 必须保持为 LanRoomPanel 根的直接子节点");
                Component follower = directBtn.GetComponent(followerType);
                Assert.That(follower, Is.Not.Null, directButtonName + " 必须挂载 BootAnchorFollower");
                var fSo = new SerializedObject(follower);
                RectTransform slot = fSo.FindProperty("targetSlot")?.objectReferenceValue as RectTransform;
                Assert.That(slot, Is.Not.Null, directButtonName + ".BootAnchorFollower.targetSlot 为空");
                Assert.That(slot.IsChildOf(prefab.transform), Is.True, directButtonName + ".BootAnchorFollower.targetSlot 必须位于 LanRoomPanel 内");
            }

            // 校验 StartMatchButton 与 LanParamsStrip 中心 Y 差值 <= 1f
            Transform stageBox = so.FindProperty("stageBox").objectReferenceValue as Transform;
            Transform paramsStrip = FindDescendantByName(stageBox, "LanParamsStrip");
            Transform startMatchBtn = FindDescendantByName(stageBox, "StartMatchButton");
            Assert.That(paramsStrip, Is.Not.Null, "StageBox 内缺少 LanParamsStrip");
            Assert.That(startMatchBtn, Is.Not.Null, "StageBox 内缺少 StartMatchButton");

            Vector3 paramsLocalInStage = stageBox.InverseTransformPoint(paramsStrip.position);
            Vector3 startLocalInStage = stageBox.InverseTransformPoint(startMatchBtn.position);
            Assert.That(
                Mathf.Abs(startLocalInStage.y - paramsLocalInStage.y),
                Is.LessThanOrEqualTo(1f),
                "StartMatchButton 与 LanParamsStrip 中心 Y 差值必须 <= 1f");
        }

        [Test]
        public void LanRoomSeatStickyView_WardrobeMode_TintsBodyOnPaperBackdropAndTogglesStaticLayersExclusively()
        {
            Type seatViewType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.LanRoomSeatStickyView");
            Type catalogType = ResolveRuntimeType("EachOneCoin.Gameplay.CharacterAppearanceCatalog");
            Type profileType = ResolveRuntimeType("EachOneCoin.Gameplay.CharacterAppearanceProfile");

            UnityEngine.Object catalog = AssetDatabase.LoadAssetAtPath(AppearanceCatalogPath, catalogType);
            UnityEngine.Object emptyProfile = AssetDatabase.LoadAssetAtPath(EmptyAppearancePath, profileType);
            Sprite defaultPortrait = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitDefaultPath);
            Assert.That(catalog, Is.Not.Null, AppearanceCatalogPath);
            Assert.That(defaultPortrait, Is.Not.Null, PortraitDefaultPath);

            MethodInfo getProfile = catalogType.GetMethod("GetProfile", BindingFlags.Public | BindingFlags.Instance);
            int catalogCount = (int)catalogType.GetProperty("Count", BindingFlags.Public | BindingFlags.Instance).GetValue(catalog);
            Assert.That(catalogCount, Is.GreaterThanOrEqualTo(11), "DefaultAppearanceCatalog 应至少包含 11 套默认与扩展装扮");

            GameObject seatGo = Track(new GameObject("TestLanSeatWardrobeMode", typeof(RectTransform)));
            Component seatView = seatGo.AddComponent(seatViewType);

            Image backdrop = CreateChildImage(seatGo.transform, "Backdrop");
            Image baseImg = CreateChildImage(seatGo.transform, "Base");
            Image frameImg = CreateChildImage(seatGo.transform, "Frame");
            Image scarf = CreateChildImage(seatGo.transform, "Scarf");
            Image cap = CreateChildImage(seatGo.transform, "Cap");
            Image visor = CreateChildImage(seatGo.transform, "Visor");
            Image headset = CreateChildImage(seatGo.transform, "Headset");
            Image sash = CreateChildImage(seatGo.transform, "Sash");
            Image extra = CreateChildImage(seatGo.transform, "Extra");

            int extraCount = catalogCount - 4;
            var extraProfiles = new UnityEngine.Object[extraCount];
            var extraImages = new Image[extraCount];
            for (int i = 0; i < extraCount; i++)
            {
                extraProfiles[i] = (UnityEngine.Object)getProfile.Invoke(catalog, new object[] { i + 4 });
                extraImages[i] = CreateChildImage(seatGo.transform, "ExtraStatic_" + i);
            }

            var so = new SerializedObject(seatView);
            so.FindProperty("portraitBackdropImage").objectReferenceValue = backdrop;
            so.FindProperty("portraitBaseImage").objectReferenceValue = baseImg;
            so.FindProperty("portraitFrameImage").objectReferenceValue = frameImg;
            so.FindProperty("defaultPortraitSprite").objectReferenceValue = defaultPortrait;
            so.FindProperty("previewSportScarf").objectReferenceValue = scarf;
            so.FindProperty("previewSportCap").objectReferenceValue = cap;
            so.FindProperty("previewSportVisor").objectReferenceValue = visor;
            so.FindProperty("previewHeadset").objectReferenceValue = headset;
            so.FindProperty("previewMedalSash").objectReferenceValue = sash;
            so.FindProperty("extraAccessoryPreview").objectReferenceValue = extra;
            SerializedProperty accProp = so.FindProperty("accessoryPreviews");
            accProp.arraySize = extraCount;
            for (int i = 0; i < extraCount; i++)
            {
                SerializedProperty elem = accProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("profile").objectReferenceValue = extraProfiles[i];
                elem.FindPropertyRelative("image").objectReferenceValue = extraImages[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            MethodInfo bindOccupied = seatViewType.GetMethod("BindOccupied", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(bindOccupied, Is.Not.Null);

            // 1. 验证 4 个基础槽位 + 4 阵营着色 + 暖纸圆底
            for (int slot = 0; slot < 4; slot++)
            {
                object profile = getProfile.Invoke(catalog, new object[] { slot });
                bindOccupied.Invoke(seatView, new object[] { slot, "P" + slot, "Outfit" + slot, profile, slot == 0, slot == 0, true });

                Assert.That(backdrop.color.r, Is.GreaterThan(0.90f), "圆底应固定为暖纸色 #EFECE2");
                Assert.That(backdrop.color.g, Is.GreaterThan(0.90f), "圆底应固定为暖纸色 #EFECE2");
                Assert.That(backdrop.color.b, Is.GreaterThan(0.85f), "圆底应固定为暖纸色 #EFECE2");

                if (slot == 0) Assert.That(baseImg.color.r, Is.GreaterThan(0.8f));
                else if (slot == 1) Assert.That(baseImg.color.b, Is.GreaterThan(0.8f));
                else if (slot == 2) Assert.That(baseImg.color.g, Is.GreaterThan(0.6f));
                else Assert.That(baseImg.color.r, Is.GreaterThan(0.9f));

                Assert.That(scarf.gameObject.activeSelf, Is.EqualTo(slot == 0));
                Assert.That(cap.gameObject.activeSelf, Is.EqualTo(slot == 0));
                Assert.That(visor.gameObject.activeSelf, Is.EqualTo(slot == 1));
                Assert.That(headset.gameObject.activeSelf, Is.EqualTo(slot == 2));
                Assert.That(sash.gameObject.activeSelf, Is.EqualTo(slot == 3));
                Assert.That(extra.gameObject.activeSelf, Is.False);
                for (int k = 0; k < extraCount; k++)
                {
                    Assert.That(extraImages[k].gameObject.activeSelf, Is.False);
                }
            }

            // 2. 验证 7 件附加静态装扮排他显隐
            for (int i = 0; i < extraCount; i++)
            {
                bindOccupied.Invoke(seatView, new object[] { i % 4, "P", "Extra" + i, extraProfiles[i], false, true, true });
                Assert.That(scarf.gameObject.activeSelf, Is.False);
                Assert.That(cap.gameObject.activeSelf, Is.False);
                Assert.That(visor.gameObject.activeSelf, Is.False);
                Assert.That(headset.gameObject.activeSelf, Is.False);
                Assert.That(sash.gameObject.activeSelf, Is.False);
                Assert.That(extra.gameObject.activeSelf, Is.False);
                for (int k = 0; k < extraCount; k++)
                {
                    Assert.That(extraImages[k].gameObject.activeSelf, Is.EqualTo(k == i));
                }
            }

            // 3. 验证无配饰与 null 均关闭全部配饰层
            object[] emptyCases = { emptyProfile, null };
            for (int c = 0; c < emptyCases.Length; c++)
            {
                bindOccupied.Invoke(seatView, new object[] { 0, "P", "无配饰", emptyCases[c], false, true, true });
                Assert.That(scarf.gameObject.activeSelf, Is.False);
                Assert.That(cap.gameObject.activeSelf, Is.False);
                Assert.That(visor.gameObject.activeSelf, Is.False);
                Assert.That(headset.gameObject.activeSelf, Is.False);
                Assert.That(sash.gameObject.activeSelf, Is.False);
                Assert.That(extra.gameObject.activeSelf, Is.False);
                for (int k = 0; k < extraCount; k++)
                {
                    Assert.That(extraImages[k].gameObject.activeSelf, Is.False);
                }
            }
        }

        private static Image CreateChildImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Image>();
        }

        private static bool Color32Equals(Color32 a, Color32 b)
        {
            return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        }

        private static void AssertNoMissingScripts(GameObject root, string label)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[i].gameObject);
                Assert.That(missing, Is.EqualTo(0), label + " 节点存在 Missing Script: " + all[i].name);
            }
        }

        private static UnityEngine.Object AssertSerializedRefNotNull(SerializedObject so, string propName, string ownerLabel)
        {
            SerializedProperty prop = so.FindProperty(propName);
            Assert.That(prop, Is.Not.Null, ownerLabel + " 缺少序列化字段: " + propName);
            Assert.That(prop.objectReferenceValue, Is.Not.Null, ownerLabel + "." + propName + " 未绑定");
            return prop.objectReferenceValue;
        }

        private static SerializedProperty AssertSerializedArrayNotNull(SerializedObject so, string propName, int expectedLength, string ownerLabel)
        {
            SerializedProperty prop = so.FindProperty(propName);
            Assert.That(prop, Is.Not.Null, ownerLabel + " 缺少序列化数组字段: " + propName);
            Assert.That(prop.arraySize, Is.EqualTo(expectedLength), ownerLabel + "." + propName + " 数组长度不匹配");
            for (int i = 0; i < expectedLength; i++)
            {
                Assert.That(prop.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null,
                    ownerLabel + "." + propName + "[" + i + "] 未绑定");
            }
            return prop;
        }

        private static Transform FindDescendantByName(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name) return child;
                Transform nested = FindDescendantByName(child, name);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
