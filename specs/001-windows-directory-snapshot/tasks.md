# Tasks: Windows Directory Snapshot Tool

**Input**: Design documents from `/specs/001-windows-directory-snapshot/`
**Prerequisites**: plan.md (required), research.md, data-model.md, contracts/

## Execution Flow (main)
```
1. Load plan.md from feature directory
   → Extract: tech stack (C# .NET 8, WPF, Win32 API), libraries, structure
2. Load optional design documents:
   → data-model.md: Extract entities (Snapshot, DirectoryConfiguration, etc.)
   → contracts/: 4 service interfaces → contract test tasks
   → research.md: Extract tech decisions → setup tasks
3. Generate tasks by category:
   → Setup: project init, dependencies, linting
   → Tests: contract tests, integration tests
   → Core: models, services, UI components
   → Integration: Win32 API, file operations, hotkeys
   → Polish: unit tests, performance, docs
4. Apply task rules:
   → Different files = mark [P] for parallel
   → Same file = sequential (no [P])
   → Tests before implementation (TDD)
5. Number tasks sequentially (T001, T002...)
6. Generate dependency graph
7. Create parallel execution examples
8. SUCCESS: 29 tasks ready for execution
```

## Format: `[ID] [P?] Description`
- **[P]**: Can run in parallel (different files, no dependencies)
- Include exact file paths in descriptions

## Path Conventions
- **Desktop project**: `src/DirectorySnapshot.[Module]/`, `tests/` at repository root
- Based on modular library design from plan.md

## Phase 3.1: Setup
- [ ] T001 Create .NET solution and project structure per implementation plan at src/
- [ ] T002 Initialize DirectorySnapshot.Core class library with .NET 8 target framework
- [ ] T003 [P] Configure EditorConfig and code analysis (StyleCop, FxCop) for consistent formatting
- [ ] T004 [P] Add NuGet package references: System.Text.Json, CommunityToolkit.Mvvm, Serilog
- [ ] T005 [P] Set up MSTest test projects for each module

## Phase 3.2: Tests First (TDD) ⚠️ MUST COMPLETE BEFORE 3.3
**CRITICAL: These tests MUST be written and MUST FAIL before ANY implementation**
- [ ] T006 [P] Contract test for ISnapshotService in tests/DirectorySnapshot.Core.Tests/Contracts/SnapshotServiceContractTests.cs
- [ ] T007 [P] Contract test for IDirectoryConfigService in tests/DirectorySnapshot.Core.Tests/Contracts/DirectoryConfigServiceContractTests.cs
- [ ] T008 [P] Contract test for IScreenshotService in tests/DirectorySnapshot.Core.Tests/Contracts/ScreenshotServiceContractTests.cs
- [ ] T009 [P] Contract test for IHotkeyService in tests/DirectorySnapshot.Core.Tests/Contracts/HotkeyServiceContractTests.cs
- [ ] T010 [P] Integration test for snapshot save workflow in tests/DirectorySnapshot.Integration.Tests/SnapshotWorkflowTests.cs
- [ ] T011 [P] Integration test for snapshot restore workflow in tests/DirectorySnapshot.Integration.Tests/RestoreWorkflowTests.cs
- [ ] T012 [P] Integration test for hotkey registration in tests/DirectorySnapshot.Integration.Tests/HotkeyIntegrationTests.cs

## Phase 3.3: Core Models (ONLY after tests are failing)
- [ ] T013 [P] Snapshot model with validation in src/DirectorySnapshot.Core/Models/Snapshot.cs
- [ ] T014 [P] DirectoryConfiguration model in src/DirectorySnapshot.Core/Models/DirectoryConfiguration.cs
- [ ] T015 [P] SnapshotMetadata model in src/DirectorySnapshot.Core/Models/SnapshotMetadata.cs
- [ ] T016 [P] ConfigurationSettings model in src/DirectorySnapshot.Core/Models/ConfigurationSettings.cs

## Phase 3.4: Service Interfaces and Results
- [ ] T017 Copy ISnapshotService interface to src/DirectorySnapshot.Core/Interfaces/ISnapshotService.cs
- [ ] T018 Copy IDirectoryConfigService interface to src/DirectorySnapshot.Core/Interfaces/IDirectoryConfigService.cs
- [ ] T019 Copy IScreenshotService interface to src/DirectorySnapshot.Core/Interfaces/IScreenshotService.cs
- [ ] T020 Copy IHotkeyService interface to src/DirectorySnapshot.Core/Interfaces/IHotkeyService.cs

## Phase 3.5: Service Implementations
- [ ] T021 SnapshotService implementation in src/DirectorySnapshot.Core/Services/SnapshotService.cs
- [ ] T022 DirectoryConfigService implementation in src/DirectorySnapshot.Core/Services/DirectoryConfigService.cs
- [ ] T023 File operations service in src/DirectorySnapshot.Infrastructure/FileSystem/FileOperationsService.cs
- [ ] T024 JSON storage service in src/DirectorySnapshot.Infrastructure/Storage/JsonStorageService.cs

## Phase 3.6: Platform-Specific Implementations
- [ ] T025 Screenshot capture service using Windows.Graphics.Capture in src/DirectorySnapshot.Infrastructure/Screenshots/ScreenshotCaptureService.cs
- [ ] T026 Global hotkey service using Win32 RegisterHotKey in src/DirectorySnapshot.Hotkeys/Win32/GlobalHotkeyService.cs

## Phase 3.7: UI Components (WPF)
- [ ] T027 Main application window with MVVM in src/DirectorySnapshot.UI/Views/MainWindow.xaml and MainWindow.xaml.cs
- [ ] T028 Save snapshot dialog in src/DirectorySnapshot.UI/Views/SaveSnapshotDialog.xaml
- [ ] T029 Restore snapshot dialog in src/DirectorySnapshot.UI/Views/RestoreSnapshotDialog.xaml

## Phase 3.8: Application Integration
- [ ] T030 System tray integration in src/DirectorySnapshot.App/TrayIcon/SystemTrayManager.cs
- [ ] T031 Dependency injection configuration in src/DirectorySnapshot.App/Program.cs
- [ ] T032 Application startup and configuration loading in src/DirectorySnapshot.App/App.xaml.cs

## Phase 3.9: Polish
- [ ] T033 [P] Unit tests for model validation in tests/DirectorySnapshot.Core.Tests/Models/
- [ ] T034 [P] Performance tests for large directory handling in tests/DirectorySnapshot.Integration.Tests/PerformanceTests.cs
- [ ] T035 [P] Error handling and logging throughout all services
- [ ] T036 Manual testing execution following quickstart.md scenarios
- [ ] T037 Code review and refactoring for maintainability

## Dependencies
- Setup (T001-T005) before everything
- Tests (T006-T012) before implementation (T013-T032)
- Models (T013-T016) before services (T021-T026)
- Interfaces (T017-T020) before implementations (T021-T026)
- Core services before UI components (T027-T029)
- All core components before application integration (T030-T032)
- Implementation before polish (T033-T037)

## Parallel Example
```
# Launch contract tests together after setup:
Task: "Contract test for ISnapshotService in tests/DirectorySnapshot.Core.Tests/Contracts/SnapshotServiceContractTests.cs"
Task: "Contract test for IDirectoryConfigService in tests/DirectorySnapshot.Core.Tests/Contracts/DirectoryConfigServiceContractTests.cs"
Task: "Contract test for IScreenshotService in tests/DirectorySnapshot.Core.Tests/Contracts/ScreenshotServiceContractTests.cs"
Task: "Contract test for IHotkeyService in tests/DirectorySnapshot.Core.Tests/Contracts/HotkeyServiceContractTests.cs"

# Launch model creation in parallel:
Task: "Snapshot model with validation in src/DirectorySnapshot.Core/Models/Snapshot.cs"
Task: "DirectoryConfiguration model in src/DirectorySnapshot.Core/Models/DirectoryConfiguration.cs"
Task: "SnapshotMetadata model in src/DirectorySnapshot.Core/Models/SnapshotMetadata.cs"
Task: "ConfigurationSettings model in src/DirectorySnapshot.Core/Models/ConfigurationSettings.cs"
```

## Notes
- [P] tasks = different files, no dependencies
- Verify contract tests fail before implementing services
- Follow TDD strictly: Red → Green → Refactor
- Each task should result in a git commit
- UI tasks require WPF/XAML knowledge
- Win32 API integration requires P/Invoke declarations

## Task Generation Rules
*Applied during main() execution*

1. **From Contracts**:
   - Each service interface → contract test task [P]
   - Each interface → implementation task

2. **From Data Model**:
   - Each entity → model creation task [P]
   - Relationships → service layer tasks

3. **From User Stories**:
   - Each quickstart scenario → integration test [P]
   - Save/restore workflows → workflow tests

4. **Ordering**:
   - Setup → Tests → Models → Services → UI → Integration → Polish
   - TDD ordering strictly enforced

## Validation Checklist
*GATE: Checked by main() before returning*

- [x] All contracts have corresponding tests (T006-T009)
- [x] All entities have model tasks (T013-T016)
- [x] All tests come before implementation (T006-T012 before T013+)
- [x] Parallel tasks truly independent (different files)
- [x] Each task specifies exact file path
- [x] No task modifies same file as another [P] task
- [x] TDD approach maintained (tests fail before implementation)
- [x] Dependency order respects technical constraints