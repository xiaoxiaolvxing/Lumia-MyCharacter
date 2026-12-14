using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Extensions;
using Godot;

namespace MyCharacter.MyCharacterCode.Resources;

public sealed class ClueResource() : BasicCustomResource("MYCHARACTER-CLUE", -1)
{
    // 计数徽章单独放在 charui，避免覆盖 powers/power.png 这个全局能力占位图。
    public override string IconPath => $"{MainFile.ResPath}/images/charui/clue_counter_lumia.png";
    public override string TexturePath => IconPath;
    public override Color MainColor => new("e79b73");
}
