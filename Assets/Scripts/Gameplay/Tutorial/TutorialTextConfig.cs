using UnityEngine;

namespace EachOneCoin.Gameplay.Tutorial
{
    [CreateAssetMenu(menuName = "EachOneCoin/Tutorial/Text Config", fileName = "TutorialTextConfig")]
    public sealed class TutorialTextConfig : ScriptableObject
    {
        [Header("开场和完成")]
        [TextArea(3, 8)] public string introduction = "【世界观介绍·占位文案】\n\n在这片土地上，用你的颜色开辟道路，收集金币，争夺胜利。";
        public string startButton = "开始教程";
        [TextArea(2, 6)] public string completion = "教程完成！\n\n你已学会移动、涂色、拾取和攻击。";
        public string returnButton = "返回主菜单";
        public string targetName = "练习目标";

        [Header("步骤提示（{control} 会替换为当前设备操作）")]
        [TextArea(2, 4)] public string movement = "移动：{control}，向前走一段距离。";
        [TextArea(2, 4)] public string paint = "涂色：继续移动，经过地面即可涂上自己的颜色。";
        [TextArea(2, 4)] public string pickup = "拾取：走向金币；只有与出生点连通的己方领地才能拾取。";
        [TextArea(2, 4)] public string attack = "攻击：{control}，击中练习目标。蓄力越久，攻击越强。";

        [Header("设备操作提示（{keys} 或 {key} 会替换为当前按键）")]
        public string keyboardMovement = "使用 {keys}";
        public string gamepadMovement = "推动左摇杆";
        public string touchMovement = "拖动左侧摇杆";
        public string keyboardAttack = "按住{key}瞄准后松开";
        public string gamepadAttack = "按住攻击键瞄准后松开";
        public string touchAttack = "拖动并释放攻击摇杆";
    }
}
