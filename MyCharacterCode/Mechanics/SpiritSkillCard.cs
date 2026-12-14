namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 标记一张牌带有【灵术】词条。
///
/// 用途：
/// * 【降灵】三选一候选池的筛选条件（规范 3.2）。
/// * 《怪谈专栏》《灵界侦探社》等「带灵术的牌」判定。
///
/// ⚠️ 本接口**不再**承担「降灵期间攻击牌基础伤害 +3」的语义：
/// 该规则已按用户要求从实现中移除（原规范 §3.2 第 3 条常驻效果）。
/// 若日后要恢复，应在 MyCharacterMechanics 中集中实现，不要散落到各张卡里。
///
/// 注意：直接切态牌（《降灵敕令》《幽界借道》《百鬼开路》《幽冥同行》）**不**实现本接口。
/// </summary>
public interface ISpiritSkillCard
{
}
