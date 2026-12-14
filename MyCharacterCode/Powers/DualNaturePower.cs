using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// 《表里双生》：永久解除【明察】与【降灵】的互斥。
///
/// 规范 #71：若在一种姿态中触发/进入另一种姿态，不再顶掉旧姿态，
/// 而是同时保有两者的全部常驻效果（回合结束时仍按各自规则退出）。
/// </summary>
public sealed class DualNaturePower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "表里双生",
            "解除【明察】与【降灵】的互斥。你可以同时保有两种姿态及其全部常驻效果。",
            "解除【明察】与【降灵】的互斥。你可以同时保有两种姿态及其全部常驻效果。"),
        _ => new PowerLoc(
            "Dual Nature",
            "Insight and Seance no longer exclude each other. You keep both stances and all of their effects.",
            "Insight and Seance no longer exclude each other. You keep both stances and all of their effects.")
    };
}
