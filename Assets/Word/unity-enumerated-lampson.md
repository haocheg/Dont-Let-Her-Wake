# MIO-404 游戏设计文档

> 日期：2026-06-20 | 状态：设计中（待审批）

---

## 1. 游戏概述

| 属性 | 值 |
|---|---|
| 名称 | MIO-404 |
| 类型 | 叙事（选择取向）+ 解谜 |
| 灵感 | Game Jam 主题 "别按那个按钮"，解谜参考 "这里没有游戏" |
| 视角 | 模拟电脑屏幕操作 |
| 引擎 | Unity 6000.3.15f1 + URP 17.3.0 |
| 框架 | Umo Framework v0.3.0（8模块） |

**故事概要：** 玩家在学校旧电脑室调查一台异常电脑，在电脑中发现失忆少女，只能隔着屏幕交流。通过探索触碰特定按键（key）让少女恢复记忆。玩家需要观察、对话、解谜，判断"那个键"到底指什么，并决定是否让她恢复记忆。

---

## 2. 核心玩法

### 2.1 关卡流程

```
关卡开始 → 少女出现，对话引入 → 桌面环境可交互
    → 玩家观察/点击/拖拽，寻找"那个键"的线索
    → 少女偶尔插话（悬停触发碎碎念、长时间无进展给提示）
    → 玩家找到正确键 → 按下 → 回忆度上升 → 剧情推进
    → （或按错键 → 后果 → 可能直接Bad End）
    → 关卡结束，过渡到下一关
```

### 2.2 "Key" 的定义

源自 Game Jam 主题"别按那个按钮"——核心是**键盘上的按键/按钮**。每关有一个特定的"那个键"，玩家需要通过观察和解谜找出来并按下。

### 2.3 交互方式

| 操作 | 用途 | 输入系统映射 |
|---|---|---|
| 左键单击 | 对话、点击按钮/文字/图标等机关 | `Click` Action (Mouse Left Button press) |
| 左键拖拽 | 拖动字母、滑块、窗口，A拖到B组合 | `Drag` Action (hold + delta) |
| 鼠标长按 | 特定物件按住不放 | `LongPress` Action (hold > 0.5s) |
| 鼠标悬停 | 触发少女碎碎念或视觉反馈（高亮、抖动） | `Point` Action (position + time) |

---

## 3. 视觉设计方向

### 3.1 屏幕布局：经典桌面模拟

全屏模拟操作系统桌面环境。桌面图标、窗口、任务栏一应俱全。少女以独立窗口形式出现。谜题元素散布在桌面各处。

### 3.2 美术风格：虚构OS

不拟真任何真实操作系统（Win/Mac），打造属于 MIO-404 的独特视觉语言。具体风格由美工决定，程序侧提供**可替换的接口**（Sprite、颜色、字体等统一通过 ScriptableObject 配置）。

### 3.3 少女呈现：可拖拽视频窗口 + 文字气泡

- 少女出现在一个可拖拽的视频通话风格窗口中
- 对话以文字气泡形式从窗口旁弹出，带打字机效果
- 窗口可最小化（最小化可能导致剧情后果）
- 窗口标题栏随剧情变化
- 立绘表情由对话数据驱动切换
- 美术资源：立绘 Sprite 集（Normal / Thinking / Surprised / Sad 等），接口统一为 `Sprite` 赋值

---

## 4. 结局系统

### 4.1 回忆度

单一数值维度：**回忆度 (Memory Level)**，范围 0-100。

- 找到正确 key → 回忆度上升
- 按错 key → 可能下降或无变化
- 部分操作直接导向 Bad End（不经过数值判定）
- 回忆度影响：结局走向、日常对话态度、少女闲聊内容

### 4.2 关键旗标

部分重要选择以布尔旗标记录（如"是否告诉她真名"），配合回忆度决定最终结局。

---

## 5. 对话系统

### 5.1 类型：线性 + 条件分支

- 关卡对话基本固定顺序
- 回忆度改变少数语句（条件替换）
- 部分节点有 2-3 个选项，影响回忆度或旗标
- 闲聊为预设随机对话，按回忆度分段抽取

### 5.2 触发方式

| 触发 | 说明 |
|---|---|
| 关卡事件 | 剧情推进时的对话串，逐句播放 |
| 点击少女 | 从"闲聊池"按回忆度随机抽取 |
| 悬停物品 | 少女对该物品的碎碎念/隐晦提示 |
| 长时间无进展 | 从"提示池"随机抽取，催促玩家 |

### 5.3 对话数据结构

```
DialogueLine
├── text: string              对话文本
├── expression: GirlExpression  立绘表情枚举
├── autoAdvance: float          自动推进秒数 (0=需点击)
└── isChoice: bool              是否弹出选择项
    └── choices: DialogueChoice[]
        ├── text: string          选项文本
        ├── memoryDelta: int      对回忆度的影响
        └── nextLineIndex: int    跳转到哪一句
```

---

## 6. 系统架构

### 6.1 架构选型：模块化混合（Umo 加持瘦身版）

核心思想：场景里用 GameObject 可视化摆放桌面物品，物品行为由组件化脚本定义，关卡参数在 ScriptableObject 中，系统间通过 EventBus 解耦。Umo 负责所有底层基础设施。

### 6.2 项目结构

```
Assets/
├── _Game/
│   ├── Scripts/
│   │   ├── Core/                    # 游戏核心状态
│   │   │   ├── GameManager.cs       # 游戏主控 (回忆度、关卡切换)
│   │   │   └── GameState.cs         # ScriptableObject，存回忆度等
│   │   │
│   │   ├── Desktop/                 # 桌面交互层
│   │   │   ├── DesktopItem.cs       # 可交互物品基类
│   │   │   ├── IInteraction.cs      # 交互接口
│   │   │   ├── Clickable.cs         # 单击
│   │   │   ├── Draggable.cs         # 拖拽
│   │   │   ├── LongPressable.cs     # 长按
│   │   │   ├── Hoverable.cs         # 悬停（触发提示/碎碎念）
│   │   │   └── KeyTarget.cs         # 关卡目标key
│   │   │
│   │   ├── Dialogue/                # 对话系统
│   │   │   ├── DialogueManager.cs   # 对话播放控制
│   │   │   ├── DialogueBubble.cs    # 气泡UI
│   │   │   └── DialogueData.cs      # 对话数据容器（SO）
│   │   │
│   │   ├── Girl/                    # 少女窗口
│   │   │   └── GirlWindow.cs        # 可拖拽视频窗口 + 表情管理
│   │   │
│   │   └── UI/                      # 桌面UI
│   │       ├── DesktopUI.cs         # 桌面整体管理、输入分发
│   │       └── Taskbar.cs           # 任务栏
│   │
│   ├── Data/                        # ScriptableObject 数据
│   │   ├── Levels/                  # 每关一个SO
│   │   └── GlobalGameState.asset    # 全局状态
│   │
│   ├── Prefabs/
│   ├── Scenes/
│   │   ├── Boot.unity               # 启动/初始化
│   │   ├── MainMenu.unity           # 主菜单
│   │   └── Level_*.unity            # 关卡场景
│   │
│   └── Resources/                   # 运行时加载
│       ├── Art/                     # 美工资源（占位→替换接口）
│       └── Audio/                   # 音频
```

### 6.3 交互系统详细设计

```
DesktopItem (基类)
├── 持有 Collider2D + 视觉反馈组件
├── 可挂多个 IInteraction 实现
├── 统一管理：启用/禁用/高亮/抖动

IInteraction (接口)
├── Clickable          → 单击 → onClick 事件
├── Draggable          → 拖拽 → onDragStart/Move/End
├── LongPressable      → 长按 → onHoldComplete(秒数)
├── Hoverable          → 悬停 → onHoverEnter/Exit(秒数)
└── KeyTarget          → 继承 Clickable + 额外逻辑
                           ├── isCorrectKey: bool
                           ├── wrongKeyConsequence: enum
                           └── onKeyPressed → EventBus

输入检测链路：
  玩家输入(New Input System)
      → DesktopUI 捕获鼠标位置
      → Raycast 检测命中的 DesktopItem
      → 检查该Item上挂载的 IInteraction
      → 根据操作类型触发对应回调
      → 回调内部发 EventBus 事件
```

**New Input System Actions：**

| Action | 绑定 | 用途 |
|---|---|---|
| Click | Mouse Left Button (press) | 单击 |
| Drag | Mouse Left Button (hold + delta) | 拖拽 |
| LongPress | Mouse Left Button (hold time > 0.5s) | 长按 |
| Point | Mouse Position | 悬停检测 |

### 6.4 少女窗口设计

```
GirlWindow (继承自 Umo.UI 面板)
├── 可拖拽（挂载 Draggable）
├── 可最小化（按钮 → 缩到任务栏，可能触发剧情事件）
├── Image 组件（立绘区域 ← 美工接口：换 Sprite 即可）
├── 对话气泡（DialogueBubble 预制体动态生成）
├── 表情状态：Normal / Thinking / Surprised / Sad ...
└── 标题栏文字随剧情变化
```

### 6.5 存档设计

使用 Umo.Save（已提供多槽位 + JSON + AES）。

```
SaveData
├── currentLevel: int
├── memoryLevel: int            回忆度 (0-100)
├── checkpointId: string        关卡内检查点
├── viewedDialogueIds: string[] 已播放对话（防重复）
├── flags: Dictionary<string, bool>  关键旗标
└── settings: GameSettings      音量设置
```

存档时机：手动存档（菜单）、自动存档（检查点/关卡切换）、关键选择后。

### 6.6 关卡数据结构 (ScriptableObject)

```
LevelData
├── levelId: int
├── levelName: string
├── sceneReference: SceneAsset
├── desktopLayout
│   ├── backgroundSprite: Sprite       ← 美工接口
│   └── items: DesktopItemConfig[]
│       ├── itemId: string
│       ├── position: Vector2
│       ├── interactionTypes: enum flags
│       ├── hoverHintId: string
│       ├── keyTarget: KeyConfig?      (如果是key目标)
│       │   ├── isCorrect: bool
│       │   ├── memoryReward: int
│       │   └── wrongConsequence: enum
│       └── visualSprites: Sprite[]    ← 美工接口
├── dialogueSequences: DialogueSequence[]
│   ├── sequenceId: string
│   ├── trigger: enum (onLevelStart / onFind / onPressKey / onWrongKey)
│   └── lines: DialogueLine[]
├── girlWindowConfig
│   ├── windowTitle: string
│   └── defaultExpression: GirlExpression
└── bgmTrack: AudioClip                ← 美工接口
```

### 6.7 Umo 模块分工

| Umo 模块 | 职责 |
|---|---|
| `Umo.Core` | EventBus 系统间通信、ManagerHub 统一管理 Manager 生命周期、LogUtil |
| `Umo.UI` | Canvas 层级管理、GirlWindow 面板、对话气泡弹窗、面板栈导航 |
| `Umo.Save` | 存档/读档/多槽位/AES 加密 |
| `Umo.Audio` | BGM/SFX 播放、音量控制、CrossFade 过渡 |
| `Umo.Scene` | 场景异步加载、关卡切换过渡效果 |
| `Umo.Pool` | 对话气泡、桌面物品等频繁创建/销毁对象的对象池 |
| `Umo.TimerExt` | 打字机效果延时、长时间无进展计时器、定时调度 |
| `Umo.Resource` | 美工/Audio 资源加载与引用计数缓存（美工接口的关键） |

### 6.8 美工接口汇总

所有美工可替换的元素统一入口：

| 内容 | 接口形式 | 替换方式 |
|---|---|---|
| 桌面背景 | `Sprite` 字段（LevelData） | 替换 SO 中的 Sprite 引用 |
| 桌面物品外观 | `Sprite[]` 数组（normal/hover/pressed） | 替换 SO 中的 Sprite 引用 |
| 少女立绘 | `Image.sprite`（GirlWindow） | 替换表情 Sprite 集 |
| 对话气泡样式 | 预制体中的 Image/Material | 替换预制体或素材 |
| UI 主题色/字体 | 全局 Theme SO | 替换 SO 字段 |
| 音效/BGM | `AudioClip` 字段 | 替换 SO 中的 AudioClip 引用 |

---

## 7. 开发分期

### 第一期：核心原型（可玩的最小闭环）

- [ ] Boot 场景 + Umo 初始化
- [ ] DesktopUI + DesktopItem + 4 种交互组件
- [ ] New Input System 输入映射
- [ ] GirlWindow（基础版，静态立绘）
- [ ] DialogueManager + DialogueBubble（打字机效果）
- [ ] GameManager（回忆度管理）
- [ ] EventBus 事件定义
- [ ] 单关 Demo（验证交互+对话+key 流程）

### 第二期：系统完善

- [ ] 存档/读档（接入 Umo.Save）
- [ ] 音量设置 + Umo.Audio 接入
- [ ] 关卡数据结构（LevelData SO）
- [ ] 场景切换（Umo.Scene）
- [ ] 设置菜单、主菜单
- [ ] GirlWindow 全功能（最小化、表情切换）
- [ ] 闲聊池 + 提示池

### 第三期：内容填充

- [ ] LevelData SO × N 关
- [ ] 对话内容编写
- [ ] 结局逻辑
- [ ] 美工资源对接替换

---

## 8. 事件总线约定

所有系统间通信的事件名称前缀规范：

| 前缀 | 含义 | 示例 |
|---|---|---|
| `key.*` | 按键相关 | `key.pressed.correct`, `key.pressed.wrong` |
| `dialogue.*` | 对话相关 | `dialogue.sequence.start`, `dialogue.line.complete` |
| `girl.*` | 少女窗口 | `girl.window.minimized`, `girl.expression.changed` |
| `game.*` | 游戏状态 | `game.memory.changed`, `game.level.loaded` |
| `ui.*` | 桌面UI | `ui.item.hovered`, `ui.item.drag_started` |

---

## 9. 技术决策记录

| 决策 | 理由 |
|---|---|
| 使用 Umo 框架而非从零搭建 | 8 个模块覆盖存档/音频/UI/场景/对象池/资源管理，大幅减少需要编写的底层代码 |
| New Input System 而非旧 Input Manager | 项目已配置，支持更灵活的事件驱动输入处理 |
| ScriptableObject 而非 JSON 做关卡数据 | SO 在 Unity 编辑器中可视图编辑，支持引用 Unity 资源（Sprite/AudioClip），更适合团队协作 |
| EventBus 而非直接引用 | 系统解耦，方便独立测试和后期扩展 |
| 虚构 OS 而非拟真特定系统 | 给美工最大自由度，避免"做得不像"的视觉落差 |

---

> 此文档为设计阶段产出，确认后将进入 `writing-plans` 技能编写实施计划。
