# 开发进度记录

## 最后更新时间
2025-10-10 03:15

## 当前版本
v1.1.0 (发布时间: 2025-10-10 03:12)

---

## 已完成功能

### 1. 后置扩展点支持
- ✅ 注册 `snapshot_after_save` 扩展点
- ✅ 注册 `snapshot_after_restore` 扩展点
- ✅ 在快速保存、对话框保存后执行
- ✅ 在快速恢复、对话框恢复、极速恢复后执行
- ✅ 在通知窗口显示后执行
- ✅ 支持同步/异步执行模式
- ✅ 支持错误处理配置

### 2. 双模式按键指令

#### PRESS 命令（VK模式）
- 发送方式: VK码 + 扫描码
- 持续时间: 约100ms (50ms按下 + 50ms释放)
- 适用场景: 游戏内正常按键操作
- 实现: `InputSimulator.PressKey()`

#### PRESS_SCAN 命令（双重发送模式）
- 发送方式:
  1. 第一遍：VK码 + 扫描码（兼容模式）
  2. 第二遍：纯扫描码（wVk=0）
- 持续时间: 约200ms
- 适用场景: "按任意键继续"等特殊场景
- 实现: `InputSimulator.PressKeyScanCodeOnly()`

### 3. 窗口操作命令

#### ACTIVATE_WINDOW
- 功能: 根据窗口标题激活窗口
- 支持: 精确匹配和部分匹配
- 支持: 带空格的窗口标题

#### ACTIVATE_PROCESS
- 功能: 根据进程名激活窗口
- 支持: 自动移除.exe后缀
- 支持: 带空格的进程名

### 4. 诊断命令

#### LOG_ACTIVE_WINDOW
- 功能: 记录当前激活窗口的标题和进程名
- 用途: 调试窗口焦点问题

#### LIST_WINDOWS
- 功能: 列出所有可见窗口
- 输出: 进程名和窗口标题
- 用途: 查找正确的窗口标题/进程名

### 5. 技术改进

#### 扫描码支持
- ✅ 添加 MapVirtualKey API
- ✅ 虚拟键码自动转换为硬件扫描码
- ✅ 按键发送同时包含VK和扫描码
- ✅ 支持扩展键（方向键、Home、End等）

#### 通知窗口优化
- ✅ 设置 ShowActivated = false
- ✅ 保存前台窗口句柄
- ✅ 异步恢复前台窗口焦点
- ✅ 避免抢夺用户焦点

#### 代码异步化
- ✅ RestoreSnapshotWithOptions: bool → async Task<bool>
- ✅ RestoreSnapshotWithProgress: void → async Task
- ✅ 所有调用点使用 await

---

## 当前问题（进行中）

### 问题：特定按键在"按任意键"界面无响应

#### 现象
- ❌ PRESS E 无法跳过"请按任意键"
- ❌ PRESS_SCAN E 无法跳过"请按任意键"
- ✅ PRESS_SCAN SPACE 可以跳过
- ✅ 手工按E键可以跳过

#### 已验证的事实
- ✅ 窗口焦点正确（LOG_ACTIVE_WINDOW 显示正确）
- ✅ 按键发送成功（日志显示所有SendInput返回1）
- ✅ 游戏手工操作支持任意键（包括E键）
- ❓ 脚本发送的E键为何无效？

#### 当前假设
1. **按键持续时间假设**
   - 游戏可能要求E键（确认键）持续时间 > 50ms
   - SPACE键（非功能键）没有这个限制
   - 待验证: test_e_long_press.txt (E键持续200ms)

2. **游戏防误触机制**
   - 游戏可能在"按任意键"阶段特殊处理E键
   - 防止玩家误触直接进入游戏
   - 待验证: 对比其他按键（ENTER等）

3. **双重发送时序问题**
   - 200ms内发送4个事件可能被认为无效
   - 待验证: 单次发送 vs 双重发送对比

#### 已创建的测试脚本
- `test_simple.txt` - 基础PRESS_SCAN E测试
- `test_space.txt` - PRESS_SCAN SPACE对比测试
- `test_e_longer_wait.txt` - 延长窗口激活等待时间
- `test_press_e.txt` - 单次PRESS E测试
- `test_single_press_e.txt` - 验证单次发送
- `test_enter.txt` - 测试ENTER键响应
- `test_e_long_press.txt` - ⭐ E键长按200ms（关键测试）
- `test_space_short.txt` - ⭐ SPACE短按对比（关键测试）

#### 当前临时解决方案
使用组合方案（已验证有效）:
```
PRESS_SCAN SPACE  # 跳过"请按任意键"
WAIT 1000
CLICK 0.1 0.6 L200  # 点击屏幕
ACTIVATE_PROCESS Project_Plague-Win64-Shipping
WAIT 200
PRESS_SCAN E  # 多次E键组合
WAIT 200
PRESS E
WAIT 200
PRESS_SCAN E
WAIT 200
PRESS E
```

---

## 待办事项

### 高优先级
- [ ] 测试 test_e_long_press.txt - 验证按键持续时间假设
- [ ] 测试 test_space_short.txt - 验证SPACE键特殊性
- [ ] 根据测试结果决定解决方案:
  - 方案A: 为E键添加可配置的持续时间参数
  - 方案B: 文档说明使用SPACE/ENTER跳过"按任意键"
  - 方案C: 修改默认按键持续时间

### 中优先级
- [ ] 更新 README.txt 说明按键模式差异
- [ ] 添加脚本命令参考文档
- [ ] 优化日志输出（可选的详细程度）

### 低优先级
- [ ] 考虑添加按键重复次数参数（如 PRESS E 3）
- [ ] 考虑添加按键持续时间参数（如 PRESS E HOLD:200）
- [ ] 性能优化：减少不必要的日志

---

## 技术要点

### 按键发送机制

#### PRESS（单次VK模式）
```csharp
wVk = virtualKeyCode
wScan = scanCode
dwFlags = extendedFlag
持续: 50ms
```

#### PRESS_SCAN（双重发送模式）
```csharp
// 第一遍：VK模式
wVk = virtualKeyCode
wScan = scanCode
持续: 50ms

等待: 50ms

// 第二遍：纯扫描码模式
wVk = 0
wScan = scanCode
持续: 50ms

总时长: ~200ms
```

### 扫描码转换
```csharp
uint scanCode = MapVirtualKey(virtualKeyCode, 0);
// MAPVK_VK_TO_VSC = 0

示例:
E键:  VK=0x45 (69) → ScanCode=0x12 (18)
空格: VK=0x20 (32) → ScanCode=0x39 (57)
```

---

## 文件清单

### 修改的核心文件
- `src/DirectorySnapshot.App/MainWindow.xaml.cs` - 添加后置扩展点调用
- `src/DirectorySnapshot.App/NotificationWindow.xaml.cs` - 窗口焦点优化
- `src/DirectorySnapshot.App/Services/InputSimulator.cs` - 双模式按键实现
- `src/DirectorySnapshot.App/Services/ScriptEngine.cs` - 新增命令支持

### 测试脚本目录
`D:\hh\test-asl\`
- quick_enter.txt - 工作脚本（使用SPACE+组合E键）
- test_*.txt - 诊断测试脚本
- extension_point_properties.json - 扩展点配置

### 发布目录
`D:\Dev\auto-sl\publish\DirectorySnapshot-Release\`
- DirectorySnapshot.App.exe (71MB, 2025-10-10 03:12)
- README.txt

---

## Git提交记录
- Commit: 60d5142
- Message: "feat: 添加后置扩展点和双模式按键支持"
- Date: 2025-10-10
- Branch: 001-windows-directory-snapshot

---

## 下次继续工作时

1. **首先**: 在另一台机器上测试关键脚本
   - test_e_long_press.txt
   - test_space_short.txt

2. **根据结果**: 确定最终解决方案

3. **如果需要**: 修改代码实现可配置的按键持续时间

4. **最后**: 更新文档和README

---

## 备注

- 所有修改已提交到 Git
- 新版本已发布到 publish/DirectorySnapshot-Release/
- 测试脚本位于 D:\hh\test-asl\
- 待测试环境: 另一台机器（实际游戏环境）
