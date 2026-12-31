# 鹈鹕镇随身机 · ValleyPhone

为《星露谷物语》添加一部中文像素风手机。按 **F5** 打开手机，问问村民在哪儿、卖掉刚钓的鱼，或看看农场里还有多少作物需要浇水。手机首页会随季节变化，外壳有三种配色。

[下载 1.4.0 安装包](https://github.com/jiang-baishao/ValleyPhone/releases/download/v1.4.0/ValleyPhone-1.4.0.zip) · [查看版本记录](https://github.com/jiang-baishao/ValleyPhone/releases)

<p>
  <img src="docs/home.png" width="30%" alt="手机首页">
  <img src="docs/chat.png" width="30%" alt="向塞巴斯蒂安打听喜欢的礼物">
  <img src="docs/market.png" width="30%" alt="确认出售背包中的物品">
</p>

## 手机里有什么

| 应用 | 功能 |
| --- | --- |
| 聊天、动态、社交 | 询问村民当前所在的区域、生日和礼物喜好，查看好感度，给动态点赞或回复。 |
| 网购、市场 | 远程逛商店。选中背包里可出售的物品，确认数量和价格后即时收款。市场交易不计入出货收集进度。 |
| 农场、仓库 | 查看作物、动物和出货情况，查询储物箱的位置和物品。 |
| 银行 | 存取活期、开立最多三本定期存折、借款和还款。关闭银行后可以继续查看收支。 |
| 地图、日历 | 打开游戏自带的地图和日历，查看地点、生日和节日。 |
| 设置、钓鱼 | 更换外壳、按键和音效。另装 [连续完美钓鱼 PerfectFishing](https://github.com/jiang-baishao/PerfectFishing) 1.2.0 或更高版本后，可在手机上控制自动钓鱼。 |

## 安装与操作

1. 安装 [SMAPI](https://smapi.io/) 4.5.2 或更高版本。本版在 Windows 中文版《星露谷物语》1.6.15 上测试。
2. 下载上方安装包，解压到游戏的 `Mods` 目录，确认能找到 `Mods/ValleyPhone/manifest.json` 和 `ValleyPhone.dll`。
3. 通过 SMAPI 启动游戏。标题页按 **F2** 可分别开关手机和银行。进入存档后按 **F5** 开关手机，滚轮翻页，右键或 **Esc** 返回。

**自动钓鱼（可选）**　手机可独立使用。想在手机上控制自动钓鱼，可另行[下载 PerfectFishing 1.2.0 安装包](https://github.com/jiang-baishao/PerfectFishing/releases/download/v1.2.0/PerfectFishing-1.2.0.zip)，解压到同一个 `Mods` 目录。进入存档后按 **F5**，选择「钓鱼」即可设置抛竿力度、预留体力和停竿时间。

联机模式尚未实测。

> 银行账本随角色存档保存。贷款逾期会自动扣款，余额不足时活期可变为负数，并暂停存款和借款 7 个游戏日。卸载前请先结清贷款、取回存款。

## 从源码构建

在项目根目录使用 PowerShell 7，按实际安装位置修改游戏路径。构建使用本机游戏和 SMAPI 的程序集，生成文件位于 `ValleyPhone/ValleyPhone.dll`。

```powershell
./Build.ps1 -Game 'C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley'
./tests/BankTest.ps1
```
