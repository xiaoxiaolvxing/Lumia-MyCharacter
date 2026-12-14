using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Assets;
using MyCharacter.MyCharacterCode.Extensions;
using Godot;

namespace MyCharacter.MyCharacterCode.Character;

public class MyCharacterCardPool : CustomCardPoolModel
{
    public override string Title => MyCharacter.CharacterId; //This is not a display name.
    
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();


    /* These HSV values will determine the color of your card back.
    They are applied as a shader onto an already colored image,
    so it may take some experimentation to find a color you like.
    Generally they should be values between 0 and 1. */
    // S3 档案铭牌卡框：颜色画死在贴图里，H/S/V=1 让 hsv.gdshader 恒等输出（不染偏色）。
    public override float H => 1f; //Hue; changes the color.
    public override float S => 1f; //Saturation
    public override float V => 1f; //Brightness

    /// <summary>
    /// 整池统一卡框（统一接口：BaseLib 在 CardModel.CardFrame 层转发，
    /// 本池全部卡牌生效，无需逐卡设置）。
    /// </summary>
    public override Texture2D CustomFrame(CustomCardModel card)
    {
        //This will attempt to load MyCharacter/images/cards/frame.png
        return PreloadManager.Cache.GetTexture2D("cards/frame.png".ImagePath());
    }

    //Color of small card icons
    public override Color DeckEntryCardColor => new("8ec8d4");
    
    public override bool IsColorless => false;
}
