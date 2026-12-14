# 环境 · 构建 · 发布

## 环境

| 项目 | 值 |
|---|---|
| 游戏版本 | `v0.114.0`，Steam build `26909018` |
| 游戏目录 | `D:\steam\steamapps\common\Slay the Spire 2` |
| 模组部署目录 | `D:\steam\steamapps\common\Slay the Spire 2\mods\MyCharacter` |
| Godot | `4.5.1.stable.mono.official.f62fdbde1` |
| .NET SDK | `9.0.321`，目标框架 `net9.0` |
| BaseLib | `3.4.9`，Workshop ID `3737335127` |
| 工程根目录 | `D:\STS2Mods\MyCharacter` |
| 模组内部 ID | `MyCharacter`（**不可改**） |
| Git | **无版本控制**，不要假设能回滚 |
| 权限 | danger-full-access |

**权威源码目录**：`D:\STS2Mods\MyCharacter`。
`C:\Users\...\outputs\MyCharacter\` 是旧副本，**不要改**。

**不要扫描的目录**：`_decomp\`（4540 个反编译 .cs）、`MyCharacter\.godot\`（861 个构建产物）、
`tools/artgen/art/`（大图）。需要 API 时按精确路径读单个文件。

## 构建与发布

```powershell
cd D:\STS2Mods\MyCharacter
dotnet build .\MyCharacter.csproj --no-incremental
dotnet publish .\MyCharacter.csproj -c Release
```

**判定成功看 PCK，不看退出码**：Godot 导出会报无害证书错误并返回 `-1`。

```powershell
$p='D:\steam\steamapps\common\Slay the Spire 2\mods\MyCharacter\MyCharacter.pck'
$b=[System.IO.File]::ReadAllBytes($p)
[System.Text.Encoding]::ASCII.GetString($b,0,4)   # 必须是 GDPC
```

**编译基线**：0 错误 / **9 个警告**（既有可空性 + 模型前缀警告，非新引入）。

**当前产物**：`MyCharacter.pck` 约 159MB（2026-12-09 22:48），头部 `GDPC` ✅

> ⚠️ **加了图片必须重新 publish**，否则 PCK 里没有新资源。
>
> ⚠️ **publish 前必须关闭游戏**。运行时会锁住 `MyCharacter.dll`，publish 报
> `MSB3027 / MSB3021：文件被锁定`（重试 10 次后失败），产物停留在旧版本。

> ⚠️ 换图片后需**删对应 `.import`** 强制重新导入：
> `Get-ChildItem MyCharacter\images\charui -Filter *.import | Remove-Item -Force`
