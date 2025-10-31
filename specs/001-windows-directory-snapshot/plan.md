
# Implementation Plan: Windows Directory Snapshot Tool

**Branch**: `001-windows-directory-snapshot` | **Date**: 2025-09-28 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/001-windows-directory-snapshot/spec.md`

## Execution Flow (/plan command scope)
```
1. Load feature spec from Input path
   → If not found: ERROR "No feature spec at {path}"
2. Fill Technical Context (scan for NEEDS CLARIFICATION)
   → Detect Project Type from file system structure or context (web=frontend+backend, mobile=app+api)
   → Set Structure Decision based on project type
3. Fill the Constitution Check section based on the content of the constitution document.
4. Evaluate Constitution Check section below
   → If violations exist: Document in Complexity Tracking
   → If no justification possible: ERROR "Simplify approach first"
   → Update Progress Tracking: Initial Constitution Check
5. Execute Phase 0 → research.md
   → If NEEDS CLARIFICATION remain: ERROR "Resolve unknowns"
6. Execute Phase 1 → contracts, data-model.md, quickstart.md, agent-specific template file (e.g., `CLAUDE.md` for Claude Code, `.github/copilot-instructions.md` for GitHub Copilot, `GEMINI.md` for Gemini CLI, `QWEN.md` for Qwen Code or `AGENTS.md` for opencode).
7. Re-evaluate Constitution Check section
   → If new violations: Refactor design, return to Phase 1
   → Update Progress Tracking: Post-Design Constitution Check
8. Plan Phase 2 → Describe task generation approach (DO NOT create tasks.md)
9. STOP - Ready for /tasks command
```

**IMPORTANT**: The /plan command STOPS at step 7. Phases 2-4 are executed by other commands:
- Phase 2: /tasks command creates tasks.md
- Phase 3-4: Implementation execution (manual or via tools)

## Summary
Primary requirement: Create a Windows desktop application providing "snapshot save & restore" functionality for specified directories, triggered by hotkeys, supporting multi-version management with integrated screenshots and annotations for easy rollback and version selection.

Technical approach: .NET-based Windows desktop application with WPF/WinUI 3 UI, Win32 API integration for global hotkeys and screen capture, full directory copying for snapshots, JSON metadata storage, and system tray integration.

## Technical Context
**Language/Version**: C# .NET 8/7
**Primary Dependencies**: WPF or WinUI 3, System.IO for file operations, Win32 API (RegisterHotKey), Windows.Graphics.Capture for screenshots
**Storage**: File system-based (full directory copies + JSON metadata), configurable storage location
**Testing**: MSTest or xUnit for unit testing, manual testing for UI and hotkey functionality
**Target Platform**: Windows 10+ desktop application
**Project Type**: single (desktop application)
**Performance Goals**: UI response <200ms, handle large directories >100k files reliably, efficient file copying with progress feedback
**Constraints**: Normal user permissions (request UAC when needed), desktop-only (no web/mobile), offline-capable
**Scale/Scope**: Single-user desktop application, support multiple directory configurations, snapshot version management

## Constitution Check
*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

**Library-First Principle**: ✅ PASS - Core snapshot operations will be designed as reusable libraries (file operations, metadata management, screenshot capture)

**Test-First Principle**: ✅ PASS - Will implement TDD approach with contract tests before implementation

**Simplicity Principle**: ✅ PASS - Single desktop application, direct file system storage, no complex distributed systems

**Platform Constraints**: ✅ PASS - Windows-specific application using standard .NET technologies

**Performance Requirements**: ✅ PASS - Clear performance targets specified (<200ms UI, >100k files support)

## Project Structure

### Documentation (this feature)
```
specs/[###-feature]/
├── plan.md              # This file (/plan command output)
├── research.md          # Phase 0 output (/plan command)
├── data-model.md        # Phase 1 output (/plan command)
├── quickstart.md        # Phase 1 output (/plan command)
├── contracts/           # Phase 1 output (/plan command)
└── tasks.md             # Phase 2 output (/tasks command - NOT created by /plan)
```

### Source Code (repository root)
```
src/
├── DirectorySnapshot.Core/          # Core business logic library
│   ├── Models/                      # Domain entities (Snapshot, Directory, Metadata)
│   ├── Services/                    # Business services (SnapshotService, DirectoryManager)
│   └── Interfaces/                  # Abstractions and contracts
├── DirectorySnapshot.Infrastructure/ # Platform-specific implementations
│   ├── FileSystem/                  # File operations, directory management
│   ├── Screenshots/                 # Screenshot capture using Win32/Windows.Graphics
│   └── Storage/                     # JSON metadata persistence
├── DirectorySnapshot.UI/            # WPF/WinUI3 user interface
│   ├── Views/                       # Main window, save/restore dialogs
│   ├── ViewModels/                  # MVVM view models
│   └── Controls/                    # Custom UI controls
├── DirectorySnapshot.Hotkeys/       # Global hotkey management library
│   └── Win32/                       # RegisterHotKey Win32 API integration
└── DirectorySnapshot.App/           # Main application entry point
    ├── Program.cs                   # Application startup
    └── App.config                   # Configuration

tests/
├── DirectorySnapshot.Core.Tests/    # Unit tests for core business logic
├── DirectorySnapshot.Integration.Tests/ # Integration tests for file operations
└── DirectorySnapshot.UI.Tests/     # UI automation tests
```

**Structure Decision**: Single desktop application with modular library design. Core business logic separated into libraries for testability and potential reuse. Platform-specific code isolated in Infrastructure layer. UI follows MVVM pattern with WPF/WinUI3.

## Phase 0: Outline & Research
1. **Extract unknowns from Technical Context** above:
   - For each NEEDS CLARIFICATION → research task
   - For each dependency → best practices task
   - For each integration → patterns task

2. **Generate and dispatch research agents**:
   ```
   For each unknown in Technical Context:
     Task: "Research {unknown} for {feature context}"
   For each technology choice:
     Task: "Find best practices for {tech} in {domain}"
   ```

3. **Consolidate findings** in `research.md` using format:
   - Decision: [what was chosen]
   - Rationale: [why chosen]
   - Alternatives considered: [what else evaluated]

**Output**: research.md with all NEEDS CLARIFICATION resolved

## Phase 1: Design & Contracts
*Prerequisites: research.md complete*

1. **Extract entities from feature spec** → `data-model.md`:
   - Entity name, fields, relationships
   - Validation rules from requirements
   - State transitions if applicable

2. **Generate API contracts** from functional requirements:
   - For each user action → endpoint
   - Use standard REST/GraphQL patterns
   - Output OpenAPI/GraphQL schema to `/contracts/`

3. **Generate contract tests** from contracts:
   - One test file per endpoint
   - Assert request/response schemas
   - Tests must fail (no implementation yet)

4. **Extract test scenarios** from user stories:
   - Each story → integration test scenario
   - Quickstart test = story validation steps

5. **Update agent file incrementally** (O(1) operation):
   - Run `.specify/scripts/powershell/update-agent-context.ps1 -AgentType claude`
     **IMPORTANT**: Execute it exactly as specified above. Do not add or remove any arguments.
   - If exists: Add only NEW tech from current plan
   - Preserve manual additions between markers
   - Update recent changes (keep last 3)
   - Keep under 150 lines for token efficiency
   - Output to repository root

**Output**: data-model.md, /contracts/*, failing tests, quickstart.md, agent-specific file

## Phase 2: Task Planning Approach
*This section describes what the /tasks command will do - DO NOT execute during /plan*

**Task Generation Strategy**:
- Load `.specify/templates/tasks-template.md` as base
- Generate tasks from Phase 1 design docs (contracts, data model, quickstart)
- Each contract → contract test task [P]
- Each entity → model creation task [P] 
- Each user story → integration test task
- Implementation tasks to make tests pass

**Ordering Strategy**:
- TDD order: Tests before implementation 
- Dependency order: Models before services before UI
- Mark [P] for parallel execution (independent files)

**Estimated Output**: 25-30 numbered, ordered tasks in tasks.md

**IMPORTANT**: This phase is executed by the /tasks command, NOT by /plan

## Phase 3+: Future Implementation
*These phases are beyond the scope of the /plan command*

**Phase 3**: Task execution (/tasks command creates tasks.md)  
**Phase 4**: Implementation (execute tasks.md following constitutional principles)  
**Phase 5**: Validation (run tests, execute quickstart.md, performance validation)

## Complexity Tracking
*Fill ONLY if Constitution Check has violations that must be justified*

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| [e.g., 4th project] | [current need] | [why 3 projects insufficient] |
| [e.g., Repository pattern] | [specific problem] | [why direct DB access insufficient] |


## Progress Tracking
*This checklist is updated during execution flow*

**Phase Status**:
- [x] Phase 0: Research complete (/plan command)
- [x] Phase 1: Design complete (/plan command)
- [x] Phase 2: Task planning complete (/plan command - describe approach only)
- [ ] Phase 3: Tasks generated (/tasks command)
- [ ] Phase 4: Implementation complete
- [ ] Phase 5: Validation passed

**Gate Status**:
- [x] Initial Constitution Check: PASS
- [x] Post-Design Constitution Check: PASS
- [x] All NEEDS CLARIFICATION resolved
- [ ] Complexity deviations documented

---
*Based on Constitution v2.1.1 - See `/memory/constitution.md`*
