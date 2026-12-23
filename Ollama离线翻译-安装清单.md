# Ollama 离线字幕翻译 —— 安装清单（备用，下次照此执行）

> **状态：未执行**　制定日期：2026-12-21　执行人：待定（本人或 AI）
>
> 读这个文件就能直接动手，不需要再查资料。每一步都有可执行命令和写死的验证判据。

---

## 0. 这件事要达成什么

给 Filee 补上「**英文音频 → 英文字幕 + 中文字幕（双语）**」的能力。

Filee 的 Whisper 只能出单语字幕；要翻译成中文，必须本机有一个 AI 服务器。
现在 `settings.json` 里 `aiServer = "Ollama"`，但机器上 **没装 Ollama**，所以这个功能是死的。

装上之后：全程本地、离线、免费，文档和字幕内容不出本机。

---

## 1. 决策记录（别重新讨论）

| 事项 | 决定 | 依据 |
|---|---|---|
| 走本地还是云端 | **本地 Ollama** | 用户要「够用 + 完全免费 + 离线」 |
| 模型 | **`qwen3:4b`（2.33 GB）** | 翻译够用，CPU 能跑；3b(1.8GB) 更省、7b(4.36GB) 更准但慢 |
| 云端模型 | **不用** | Filee 已硬性禁用 `-cloud` 模型，这是它的隐私设计 |
| 翻译质量预期 | 「看懂够用」档 | 4B 小模型比不上在线大模型，翻字幕可以，翻论文会生硬 |

体积账：Ollama 安装包约 900 MB + 模型 2.33 GB ≈ **装完占约 4 GB**。
C 盘现有空闲 277 GB，不构成压力。

---

## 2. 环境前提（已核实，2026-12-21）

| 项 | 实际值 |
|---|---|
| 机器 | 联想 21M70019CD / Core Ultra 5 125H（14 核 18 线程）/ 32 GB / Intel Arc 核显，**无 N 卡** |
| 系统 | Windows 11 家庭版 24H2 Build 26300 |
| Filee | 2.7.0，发布目录 `D:\GtHbProj\Filee\build-out\win-x64`，启动用 `启动Filee-2.7.0.bat` |
| 当前 Ollama | **未安装**（无 ollama 命令、11434 端口无响应） |
| 测试素材 | `D:\download\测试音频-英文多句.mp3`（31.7 秒 / 7 句英文，实测 Whisper 出 7 条） |

---

## 3. 执行步骤

### 第 1 步：装 Ollama（唯一需要手动下载的东西）

- [ ] 打开 `https://ollama.com/download/windows`，下载 `OllamaSetup.exe`
- [ ] 双击安装，**安装路径不要改**

> 路径必须是默认的 `C:\Users\63212\AppData\Local\Programs\Ollama\`。
> Filee 的 `FindOllamaExe()` 只认这个路径（源码 `OllamaModelManagerViewModel.cs:199`），改了它找不到。

- [ ] 装完确认托盘出现羊驼图标（它会开机自启，后台常驻）

等价的命令行做法（不想手动点时用）：
```powershell
curl.exe -L -o "$env:TEMP\OllamaSetup.exe" https://ollama.com/download/OllamaSetup.exe
Start-Process "$env:TEMP\OllamaSetup.exe" -Wait      # 会弹 UAC，点"是"
```

**判据 1：**
```powershell
Test-Path "$env:LOCALAPPDATA\Programs\Ollama\ollama.exe"    # 必须 True
```

---

### 第 2 步：下载中文模型（优先在 Filee 界面里点，不用命令）

界面路线：
- [ ] 打开 Filee → 左侧 **设置** → **转换引擎**
- [ ] 引擎列表里点选 **Translator**
- [ ] 右侧出现 **「管理 Ollama」** 按钮 → 点开
- [ ] 窗口「Ollama 本地 AI 管理」里确认显示 **服务运行中**
      （显示"服务已停止"就点 **「启动 Ollama 服务」**）
- [ ] 在 **「安装 / 下载离线模型」** 输入框填 `qwen3:4b` → 点 **「拉取模型」**
- [ ] 等进度条走完（2.33 GB；100M 宽带约 4 分钟，10M 约 35 分钟）
- [ ] 「已下载的模型」列表出现它 → 点 **「使用该模型」**
- [ ] 点 **「测试翻译」**

命令行备选（界面走不通时用）：
```powershell
& "$env:LOCALAPPDATA\Programs\Ollama\ollama.exe" pull qwen3:4b
& "$env:LOCALAPPDATA\Programs\Ollama\ollama.exe" list
```

**判据 2：**
```powershell
# 服务在跑，且列表里有 qwen3:4b
(Invoke-RestMethod 'http://127.0.0.1:11434/api/tags' -TimeoutSec 10).models.name   # 含 'qwen3:4b'
```

**判据 3：** Filee 里「测试翻译」返回类似 `"Hello, world!" → "你好，世界！"`。
纯命令验证等价于：
```powershell
& "$env:LOCALAPPDATA\Programs\Ollama\ollama.exe" run qwen3:4b "把这句话翻成中文，只输出译文：Hello, world!"
```

---

### 第 3 步：把翻译挂到字幕预设上

- [ ] Filee → **预设** → 编辑「生成字幕 (Whisper)」（或新建一个）
- [ ] **语音语言** = `English`（也可留「自动」）
- [ ] 勾选 **「翻译字幕」**
- [ ] 目标语言 = **中文**
- [ ] 勾选 **「同时保留原语言字幕」** ← 关键，双语靠这个
- [ ] 保存

> 界面文案来源：`presets.translate_captions` / `presets.keep_original_captions`（zh-CN.json）
> 输出命名规则：`原名.en.srt` + `原名.zh.srt`（源码 `JobQueue.cs:1328`，后缀即目标语言码）

---

### 第 4 步：端到端验证

- [ ] 把 `D:\download\测试音频-英文多句.mp3` 拖进 Filee
- [ ] 检查输出目录

**判据 4（写死）：**

| 检查项 | 必须满足 |
|---|---|
| 文件数 | 至少 2 个：`*.en.srt`、`*.zh.srt` |
| 英文字幕条数 | **7 条**（每句一条） |
| 中文字幕条数 | **7 条** |
| 时间轴 | 两份完全一致（`00:00:00 → 00:00:05,040` … `00:00:28,880 → 00:00:30,860`） |
| 中文内容 | 是中文译文，不是英文原样 |

全部满足 → 完成。任何一条不满足 → 见第 5 节。

---

## 4. 装完之后的实际收益（别过期忘掉）

| 能力 | 入口 |
|---|---|
| 音频/视频 → **双语 SRT** | 「生成字幕 (Whisper)」预设 + 勾"翻译字幕" |
| 已有 SRT/VTT → **翻译成中文**（时间轴不变） | 「翻译」预设（`translator`），支持 srt / vtt |
| 文档/电子书 → 中文（保留排版、表格、图片） | 「翻译」预设，支持 docx / epub / md / txt / html 等 |
| 视频里的图形字幕 → SRT（中文简/繁都认） | 2.7.0 的字幕 OCR，不依赖 Ollama |

翻译语言列表含 **中文(`zh`)**（`PresetEditorViewModel.cs:344`），共 22 种。

---

## 5. 可能出问题的地方

| 现象 | 原因 | 处理 |
|---|---|---|
| 「管理 Ollama」按钮不出现 | 没选中 Translator 引擎 | 先点选 Translator（条件：`IsTranslator && !IsOpenAi`） |
| Filee 说找不到 Ollama | 装到了非默认路径 | 卸了重装到默认路径 |
| 拉模型卡住 / 断开 | `registry.ollama.ai` 国内线路不稳 | 再点一次「拉取模型」，会续传 |
| 拉模型报云端模型被禁 | 输入了带 `-cloud` 的模型名 | 只用本地模型名，如 `qwen3:4b` |
| 翻译报"需要本机 AI 服务器" | Ollama 服务没起 | Filee 里点「启动 Ollama 服务」，或手动 `ollama serve` |
| 翻译超时 | 默认 2 分钟不够 | 设置 → 转换引擎 → AI 服务器 → 等待时间调大 |
| 中文译文生硬 | 4B 模型能力上限 | 换 `qwen2.5:7b`（4.36 GB）或接受现状 |

---

## 6. 不想要了怎么删干净

- [ ] 控制面板 → 卸载 Ollama
- [ ] 删除 `C:\Users\63212\.ollama`（模型全在这，约 2.33 GB）
- [ ] Filee 侧无需改动（`aiServer` 保持 `Ollama` 即可，没服务器时翻译会自动跳过并提示「字幕未翻译即保存」）

---

## 7. 与本次任务相关、已完成的前置（不用重做）

- Filee 已升级到 **2.7.0**（分支 `local-2.7.0`，HEAD `8524209ae` = v2.7.0），并保留自有 pdfclean 定制（`EngineRegistry.cs:76` 挂载点）。
- 简体输出已通过**设置**解决，未改代码：
  `data\settings.json` 的 `whisperExtraArguments = "--prompt 以下是普通话的句子，请用简体中文输出。"`
  （实测对英文音频无副作用：英文 7 句仍出 7 条，文字未被带歪。）
- Whisper 分段能力的已知边界：
  - 英文（有空格）→ `-sow` 生效，**每句一条**
  - 中文（无空格）→ `-sow` 空转，**只能按 30 秒窗口硬切**
  - `--max-len` / `--vad` / 加长停顿 均**无法**改善中文断句（已实测排除，不要重试）
