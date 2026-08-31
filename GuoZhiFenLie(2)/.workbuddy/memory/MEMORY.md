# GuoZhiFenLie(1) 项目记忆

## 游戏名称（对外）
- 游戏对外名称现为「果汁调配师」（目录仍为 GuoZhiFenLie/果汁分类，用户已改名）。文案须严格按下方真实玩法写，勿写成三消。

## 游戏真实玩法（已核实源码，勿误写为三消）
- 类型：同色分拣/打包类超休闲游戏（类似 Goods Sort），不是 match-3 三消。
- 操作：玩家从待选区**拖动**带孔洞的彩色托盘到棋盘槽位（初始 4 槽，最多 7 槽）。
- 规则：顶部果汁杯队列自动把**同色杯**飞入对应颜色托盘；托盘装满同色杯即打包收走（纸盒+彩带特效）。
- 胜负：清空所有杯子即过关；**无时间、无步数限制**；唯一失败 = 槽位全满（OutOfSpace，可看广告复活）。
- 系统：金币（过关+90，PlayerPrefs）、红心生命（上限5，30分钟恢复1）、商店、道具（加槽/排序/撤销，分别第5/10/15关解锁）、关卡进度（每5关困难关）。
- 关键证据：BoardManager.cs（HandleTrayDrag/ProcessCupQueue/CheckLevelCompletion/CheckOutOfSpace）、PlaceModel.cs（CanAcceptCup: cup.colorIndex==this.colorIndex）、HeartManager.cs、TrayConfigSO.cs、BoosterButton.cs。
- 颜色：Green/Red/Orangle/Yellow/Brown/Pink/Purple/Blue/White。

## 包体超 30MB 问题
- 抖音小游戏上传限制 30MB，曾报 32.406MB 超限。图片资源约 16.7MB（294张png），最大 Main_bg.png 1.27MB。压缩 UI 图可降包体（待执行）。
