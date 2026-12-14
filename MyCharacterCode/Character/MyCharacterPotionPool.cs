using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Extensions;
using Godot;

namespace MyCharacter.MyCharacterCode.Character;

public class MyCharacterPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => MyCharacter.Color;
    

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}