using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MyCharacter.MyCharacterCode.Character;
using MyCharacter.MyCharacterCode.Extensions;

namespace MyCharacter.MyCharacterCode.Potions;

[Pool(typeof(MyCharacterPotionPool))]
public abstract class MyCharacterPotion : CustomPotionModel
{
	public override string? CustomPackedImagePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionImagePath();
	public override string? CustomPackedOutlinePath =>
		$"outline/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionOutlineImagePath();
}