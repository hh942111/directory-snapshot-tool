#!/bin/bash

# Bash script to run all tests with coverage reporting
# Usage: ./run-tests.sh [options]

set -e

# Default values
CONFIGURATION="Release"
OUTPUT_DIRECTORY="TestResults"
COVERAGE=false
GENERATE_REPORT=false
OPEN_REPORT=false
FILTER=""
VERBOSE=false
PERFORMANCE=false

# Parse command line arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        -c|--configuration)
            CONFIGURATION="$2"
            shift 2
            ;;
        -o|--output)
            OUTPUT_DIRECTORY="$2"
            shift 2
            ;;
        --coverage)
            COVERAGE=true
            shift
            ;;
        --generate-report)
            GENERATE_REPORT=true
            shift
            ;;
        --open-report)
            OPEN_REPORT=true
            shift
            ;;
        -f|--filter)
            FILTER="$2"
            shift 2
            ;;
        -v|--verbose)
            VERBOSE=true
            shift
            ;;
        -p|--performance)
            PERFORMANCE=true
            shift
            ;;
        -h|--help)
            echo "Usage: $0 [options]"
            echo "Options:"
            echo "  -c, --configuration    Build configuration (Debug/Release, default: Release)"
            echo "  -o, --output          Output directory (default: TestResults)"
            echo "  --coverage            Collect code coverage"
            echo "  --generate-report     Generate HTML coverage report"
            echo "  --open-report         Open coverage report in browser"
            echo "  -f, --filter          Test filter expression"
            echo "  -v, --verbose         Verbose output"
            echo "  -p, --performance     Run performance tests"
            echo "  -h, --help            Show this help"
            exit 0
            ;;
        *)
            echo "Unknown option: $1"
            exit 1
            ;;
    esac
done

echo -e "\033[32mDirectory Snapshot Test Runner\033[0m"
echo -e "\033[32m==============================\033[0m"
echo ""

# Get script directory
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(dirname "$SCRIPT_DIR")"
TESTS_DIR="$SCRIPT_DIR"
OUTPUT_DIR="$TESTS_DIR/$OUTPUT_DIRECTORY"

# Ensure output directory exists
mkdir -p "$OUTPUT_DIR"

# Set verbosity
if [ "$VERBOSE" = true ]; then
    VERBOSITY_LEVEL="normal"
else
    VERBOSITY_LEVEL="minimal"
fi

# Test projects
TEST_PROJECTS=(
    "DirectorySnapshot.Core.Tests"
    "DirectorySnapshot.Infrastructure.Tests"
    "DirectorySnapshot.Desktop.Tests"
    "DirectorySnapshot.IntegrationTests"
)

echo -e "\033[36mConfiguration: $CONFIGURATION\033[0m"
echo -e "\033[36mOutput Directory: $OUTPUT_DIR\033[0m"
echo -e "\033[36mCoverage: $COVERAGE\033[0m"
echo -e "\033[36mGenerate Report: $GENERATE_REPORT\033[0m"
echo ""

# Run performance tests if requested
if [ "$PERFORMANCE" = true ]; then
    echo -e "\033[33mRunning Performance Tests...\033[0m"
    echo -e "\033[33m=============================\033[0m"

    PERF_PROJECT="$TESTS_DIR/DirectorySnapshot.PerformanceTests"
    if [ -d "$PERF_PROJECT" ]; then
        cd "$PERF_PROJECT"
        dotnet run --configuration "$CONFIGURATION"
        cd "$TESTS_DIR"
    else
        echo -e "\033[33mWarning: Performance test project not found: $PERF_PROJECT\033[0m"
    fi
    echo ""
fi

# Build solution first
echo -e "\033[33mBuilding solution...\033[0m"
dotnet build "$ROOT_DIR" --configuration "$CONFIGURATION" --verbosity "$VERBOSITY_LEVEL"
echo ""

# Run tests for each project
TOTAL_TESTS_PASSED=0
TOTAL_TESTS_FAILED=0
TOTAL_TESTS_SKIPPED=0

for PROJECT in "${TEST_PROJECTS[@]}"; do
    PROJECT_PATH="$TESTS_DIR/$PROJECT"

    if [ ! -d "$PROJECT_PATH" ]; then
        echo -e "\033[33mWarning: Test project not found: $PROJECT_PATH\033[0m"
        continue
    fi

    echo -e "\033[33mRunning tests for $PROJECT...\033[0m"
    SEPARATOR=$(printf '=%.0s' $(seq 1 $((30 + ${#PROJECT}))))
    echo -e "\033[33m$SEPARATOR\033[0m"

    # Build test arguments
    TEST_ARGS=(
        "test"
        "$PROJECT_PATH"
        "--configuration" "$CONFIGURATION"
        "--verbosity" "$VERBOSITY_LEVEL"
        "--logger" "trx;LogFileName=$PROJECT.trx"
        "--results-directory" "$OUTPUT_DIR"
        "--no-build"
    )

    # Add filter if specified
    if [ -n "$FILTER" ]; then
        TEST_ARGS+=("--filter" "$FILTER")
    fi

    # Add coverage collection if requested
    if [ "$COVERAGE" = true ]; then
        TEST_ARGS+=("--collect" "XPlat Code Coverage")
        TEST_ARGS+=("--settings" "$TESTS_DIR/coverlet.runsettings")
    fi

    # Run the tests
    set +e
    TEST_OUTPUT=$(dotnet "${TEST_ARGS[@]}" 2>&1)
    EXIT_CODE=$?
    set -e

    # Parse test results from output
    if [[ $TEST_OUTPUT =~ Passed![[:space:]]+-[[:space:]]+Failed:[[:space:]]+([0-9]+),[[:space:]]+Passed:[[:space:]]+([0-9]+),[[:space:]]+Skipped:[[:space:]]+([0-9]+) ]]; then
        FAILED=${BASH_REMATCH[1]}
        PASSED=${BASH_REMATCH[2]}
        SKIPPED=${BASH_REMATCH[3]}

        TOTAL_TESTS_FAILED=$((TOTAL_TESTS_FAILED + FAILED))
        TOTAL_TESTS_PASSED=$((TOTAL_TESTS_PASSED + PASSED))
        TOTAL_TESTS_SKIPPED=$((TOTAL_TESTS_SKIPPED + SKIPPED))

        if [ "$FAILED" -gt 0 ]; then
            echo -e "  \033[31mResults: $PASSED passed, $FAILED failed, $SKIPPED skipped\033[0m"
        else
            echo -e "  \033[32mResults: $PASSED passed, $FAILED failed, $SKIPPED skipped\033[0m"
        fi
    fi

    if [ $EXIT_CODE -ne 0 ]; then
        echo -e "\033[31mTests failed for $PROJECT!\033[0m"
    fi

    echo ""
done

# Generate coverage report if requested
if [ "$COVERAGE" = true ] && [ "$GENERATE_REPORT" = true ]; then
    echo -e "\033[33mGenerating Coverage Report...\033[0m"
    echo -e "\033[33m=============================\033[0m"

    # Find coverage files
    COVERAGE_FILES=$(find "$OUTPUT_DIR" -name "coverage.cobertura.xml" -type f)

    if [ -n "$COVERAGE_FILES" ]; then
        # Check if reportgenerator is installed
        if ! command -v reportgenerator &> /dev/null; then
            echo -e "\033[36mInstalling ReportGenerator tool...\033[0m"
            dotnet tool install --global dotnet-reportgenerator-globaltool
        fi

        REPORT_DIR="$OUTPUT_DIR/CoverageReport"
        COVERAGE_FILE_LIST=$(echo "$COVERAGE_FILES" | tr '\n' ';' | sed 's/;$//')

        reportgenerator "-reports:$COVERAGE_FILE_LIST" "-targetdir:$REPORT_DIR" "-reporttypes:Html;HtmlSummary"

        echo -e "\033[32mCoverage report generated in: $REPORT_DIR\033[0m"

        if [ "$OPEN_REPORT" = true ]; then
            INDEX_FILE="$REPORT_DIR/index.html"
            if [ -f "$INDEX_FILE" ]; then
                if command -v xdg-open &> /dev/null; then
                    xdg-open "$INDEX_FILE"
                elif command -v open &> /dev/null; then
                    open "$INDEX_FILE"
                else
                    echo -e "\033[33mCannot open report automatically. Open manually: $INDEX_FILE\033[0m"
                fi
            fi
        fi
    else
        echo -e "\033[33mWarning: No coverage files found in $OUTPUT_DIR\033[0m"
    fi

    echo ""
fi

# Summary
echo -e "\033[32mTest Execution Summary\033[0m"
echo -e "\033[32m======================\033[0m"
echo -e "\033[32mTotal Passed:  $TOTAL_TESTS_PASSED\033[0m"
if [ "$TOTAL_TESTS_FAILED" -gt 0 ]; then
    echo -e "\033[31mTotal Failed:  $TOTAL_TESTS_FAILED\033[0m"
else
    echo -e "\033[32mTotal Failed:  $TOTAL_TESTS_FAILED\033[0m"
fi
echo -e "\033[33mTotal Skipped: $TOTAL_TESTS_SKIPPED\033[0m"
echo ""

# Exit with appropriate code
if [ "$TOTAL_TESTS_FAILED" -gt 0 ]; then
    echo -e "\033[31mSome tests failed!\033[0m"
    exit 1
else
    echo -e "\033[32mAll tests passed!\033[0m"
    exit 0
fi