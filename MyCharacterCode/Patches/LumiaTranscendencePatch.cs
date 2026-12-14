using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MyCharacter.MyCharacterCode.Cards;

namespace MyCharacter.MyCharacterCode.Patches;

/// <summary>
/// 让《古老牙齿》（ArchaicTooth）认识露弥娅的"基础牌 → 先古牌"变化映射：
///   降灵敕令（SummoningEdict）→ 百灵听令（AncientEdict）
///
/// 原版 ArchaicTooth.TranscendenceUpgrades 是 **private static** 字典属性，
/// 且 getter 每次访问都会 new 一个只含原版六对映射的新字典（Bash→Break 等）——
/// 无法在运行时直接登记。因此用 Postfix 在每次 getter 返回后把露弥娅的映射补进去：
///   - SetupForPlayer / GetTranscendenceStarterCard 靠 ContainsKey 找牌组中可变化的初始牌
///   - AfterObtained / GetTranscendenceTransformedCard 靠 TryGetValue 生成先古牌
/// 三处访问各自拿到新字典实例，Postfix 均会补全，无需担心幂等。
///
/// 副作用即收益：DustyTome.SetupForPlayer 用 TranscendenceCards（= 本字典 Values）
/// 排除"变化卡"，百灵听令由此自动不会被尘土之书重复发放。
/// </summary>
[HarmonyPatch(typeof(ArchaicTooth), "TranscendenceUpgrades", MethodType.Getter)]
public static class LumiaTranscendencePatch
{
    private static void Postfix(ref Dictionary<ModelId, CardModel> __result)
    {
        __result[ModelDb.Card<SummoningEdict>().Id] = ModelDb.Card<AncientEdict>();
    }
}
