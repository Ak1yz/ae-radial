# AE 轮盘 (AeRadial)

After Effects 快捷轮盘：按住 `Caps Lock` 在鼠标位置呼出，移动鼠标高亮、松开执行；`Esc` 取消。

- 外圈：AE 工具栏（选择 V / 文字 Ctrl+T / 形状 Q / 钢笔 G / 锚点 Y / 旋转 W / 手形 H / 缩放 Z）
- 内圈：新建图层（纯色层 Ctrl+Y / 文字层 / 形状层 / 调整层 / 空对象 / 摄像机 / 灯光 / 新建合成 Ctrl+N）
- 中心：**设置**（松开落在中心打开设置界面）

## 使用

1. 双击 `dist\AeRadial.exe`（托盘出现图标即已启动）
2. 打开 After Effects，按住 `Caps Lock`
3. 托盘右键：设置… / 开机自启 / 退出

只在 After Effects（AfterFX.exe）是前台窗口时才会拦截唤出键；其它软件里不受影响，Caps Lock 照常使用。

## 设置

中心「设置」或托盘右键「设置…」打开：

- 唤出按键：Caps Lock（默认）/ Tab / ~ / F1
- 轮盘大小：70%–140%
- 外环 8 格 / 内环 8 格：每格可从 16 个动作里任选（或设为「空」）

改动立即生效并保存到 `%LOCALAPPDATA%\AeRadial\settings.ini`。

## 结构

- `src\WheelData.cs`：动作清单（Catalog）、各位置配置、settings.ini 读写
- `src\WheelForm.cs`：轮盘绘制（分层窗口，逐像素 alpha 抗锯齿）与选中逻辑
- `src\SettingsForm.cs`：设置界面
- `src\KeyboardHook.cs`：全局 Tab 拦截（低级键盘钩子）
- `src\ActionRunner.cs`：发送按键 / 执行 JSX（新建形状层）
- `src\AeWindow.cs`：判断前台窗口是否为 AfterFX.exe
- `src\Native.cs`：Win32 互操作（分层窗口、按键注入）
- `src\Toast.cs`：启动提示
- `src\Program.cs`：托盘、开机自启、命令行参数
- `build.ps1`：用系统自带 csc 编译，输出 `dist\AeRadial.exe`

## 重新编译

```powershell
.\build.ps1
```

## 备注

- 形状层没有默认快捷键，走一小段 JSX（`AfterFX.exe -r`）新建，脚本写在 `%LOCALAPPDATA%\AeRadial\newShapeLayer.jsx`
- 预览图：`dist\preview.png`（`AeRadial.exe --shot out.png` 生成）
- 命令行参数：`--demo` 在当前鼠标处显示轮盘 3.5 秒；`--settings` 单独打开设置窗口