# Acceptance

## Acceptance criteria

<!-- Checked when verified. -->

- [x] `dotnet build VyatStat.slnx` passes with zero warnings; `dotnet format` reports no changes.
- [x] `Kernel.Application` does not reference ASP.NET Core; `Kernel.Api` is the only Kernel
      project that does.
- [x] A handler resolved from DI is wrapped: logging outside, validation inside.
- [x] A request with validation failures does not reach the handler and returns all failures as
      `Error.Validation` with the rule's code, `field` in camelCase and params without the
      property value.
- [x] Logging writes `Information` on success, `Warning` with codes on errors, `Error` on an
      exception, and never the request contents.
- [x] `ToProblem()` gives the status and body from the API conventions for every error type,
      including the `400` validation body.
- [x] Every error response has `code` and `traceId`; an unknown route gives `404` with
      `Common.NotFound`.
- [x] An unhandled exception gives `500` with `Common.Unexpected` and no details outside
      Development.
- [x] ADR-010 describes the pipeline.
- [x] Unit tests pass.

## Test cases

<!-- Filled in step 4. C# names: <Condition>_<Action>_<Result>. -->

Project `tests/backend/UnitTests/`, folders `Kernel/Application/` and `Kernel/Api/`. All unit
level. Pipeline tests resolve handlers from a real DI container after `AddHandlers`, with
`FakeTimeProvider` and fake logging; Kernel.Api tests execute results against a
`DefaultHttpContext` with the services of `AddKernelApi()` and read the JSON back.

| Test | Covers |
|---|---|
| `ValidationErrorsTests.PropertyName_ConvertingToFieldPath_ReturnsCamelCasePath` (5 cases) | `field` paths: nested, indexed, empty, `null` |
| `ValidationErrorsTests.FailedLengthRule_Validating_ReturnsValidationErrorWithRuleCodeAndField` | Rule code, `Validation` type, `field`, `minLength` |
| `ValidationErrorsTests.FailedLengthRule_Validating_ParamsDoNotRevealTheValue` | No `propertyValue`, `propertyName`, `propertyPath`, `totalLength` |
| `ValidationErrorsTests.FailedNestedRule_Validating_FieldIsCamelCasePath` | `schedule.hours` |
| `ValidationErrorsTests.SeveralValidatorsWithFailures_Validating_ReturnsAllFailuresInOrder` | All failures of all validators |
| `ValidationErrorsTests.ValidRequest_Validating_ReturnsNoErrors` | No false failures |
| `PipelineTests.ValidCommand_Handling_CallsHandlerAndReturnsItsResult` | Handler called once, value returned |
| `PipelineTests.InvalidCommand_Handling_ReturnsAllValidationErrorsWithoutCallingHandler` | Validation step stops the request |
| `PipelineTests.CommandWithoutValidators_Handling_CallsHandler` | Query without validators |
| `PipelineTests.CommandWithoutResult_ResolvingShortForm_RunsSamePipeline` | `ICommandHandler<TCommand>` adapter |
| `PipelineTests.CommandWithoutResult_ResolvingLongForm_RunsSamePipeline` | `ICommandHandler<TCommand, Success>` |
| `PipelineTests.SuccessfulCommand_Handling_LogsInformationWithNameAndDuration` | `Information`, category, duration from `TimeProvider` |
| `PipelineTests.CommandWithErrors_Handling_LogsWarningWithErrorCodes` | `Warning` with codes |
| `PipelineTests.CommandWithSecret_Handling_DoesNotLogCommandContents` | No request contents in logs |
| `PipelineTests.ThrowingHandler_Handling_LogsErrorAndRethrowsSameException` | `Error` with the exception, rethrown |
| `PipelineTests.CancelledRequest_Handling_DoesNotLogError` | Cancellation is not an error |
| `PipelineTests.SecondHandlerForSameCommand_AddingHandlers_Throws` | Duplicate handler fails at startup |
| `PipelineTests.NoTimeProvider_AddingHandlers_RegistersSystemTimeProvider` | `TimeProvider.System` default |
| `PipelineTests.RegisteredTimeProvider_AddingHandlers_KeepsIt` | Existing `TimeProvider` kept |
| `PipelineTests.InternalValidator_AddingHandlers_IsRegisteredAsScoped` | Validator scan |
| `ErrorOrResultExtensionsTests.Value_ConvertingToOk_Returns200WithValue` | `ToOk` |
| `ErrorOrResultExtensionsTests.Id_ConvertingToCreated_Returns201WithLocationAndId` | `ToCreated`: `Location`, `{ id }` |
| `ErrorOrResultExtensionsTests.Success_ConvertingToNoContent_Returns204WithoutBody` | `ToNoContent` |
| `ErrorOrResultExtensionsTests.ErrorResult_ConvertingToOk_ReturnsProblem` | Error path of the helpers |
| `ErrorOrResultExtensionsTests.ValidationErrors_ConvertingToProblem_Returns400WithEveryError` | `400` body: `Common.Validation`, `errors`, `field`, `params` |
| `ErrorOrResultExtensionsTests.ModuleError_ConvertingToProblem_ReturnsStatusCodeAndParams` (4 cases) | 401, 403, 404, 409 with `code`, `params`, `traceId` |
| `ErrorOrResultExtensionsTests.ModuleErrorWithoutMetadata_ConvertingToProblem_ParamsIsEmptyObject` | `params` is `{}` |
| `ErrorOrResultExtensionsTests.UnexpectedError_ConvertingToProblem_Returns500WithoutDetails` (3 cases) | `Failure`, `Unexpected`, unknown type → `500`, nothing leaked |
| `ErrorOrResultExtensionsTests.ValidationAndOtherErrors_ConvertingToProblem_FirstNonValidationErrorWins` | Mixed errors |
| `ErrorOrResultExtensionsTests.MomentInParams_ConvertingToProblem_IsWrittenInUtcWithZ` | `Z` dates in `params` |
| `ErrorOrResultExtensionsTests.NoErrors_ConvertingToProblem_Throws` | Programming error |
| `ProblemDetailsTests.Status_GettingCommonCode_ReturnsCodeForStatus` (8 cases) | `CommonErrorCodes.ForStatus` |
| `ProblemDetailsTests.ProblemWithoutCode_Writing_GetsCommonCodeByStatusAndTraceId` | Default `code`, `traceId` |
| `ProblemDetailsTests.ProblemWithoutStatus_Writing_GetsCodeByResponseStatus` | Code from the response status |
| `ProblemDetailsTests.ProblemWithCode_Writing_KeepsItsCode` | Own code is not replaced |
| `UnexpectedExceptionHandlerTests.ExceptionInProduction_Handling_Returns500WithoutDetailAndLogsError` | `500`, no `detail`, `Error` log |
| `UnexpectedExceptionHandlerTests.ExceptionInDevelopment_Handling_DetailHasMessage` | `detail` in Development |
| `UnexpectedExceptionHandlerTests.UnreadableRequest_Handling_ReturnsItsStatusWithBadRequestCodeWithoutErrorLog` | `BadHttpRequestException` → `400` |
| `UnexpectedExceptionHandlerTests.RequestAbortedByClient_Handling_IsNotHandled` | Aborted request |
| `UtcDateTimeOffsetJsonConverterTests.MomentWithOffset_Writing_WritesUtcWithZ` | `Z`, `null` |
| `UtcDateTimeOffsetJsonConverterTests.MomentWithFraction_Writing_KeepsFraction` | Fractions of a second |
| `UtcDateTimeOffsetJsonConverterTests.MomentWithOffset_Reading_KeepsInstant` | Reading with an offset |

Not unit-tested: `UseKernelApi()` (middleware order) — checked with curl against the running host
(item 5); functional tests through HTTP come in #10.

## How to verify

1. `dotnet build VyatStat.slnx` → 0 warnings, 0 errors.
2. `dotnet format VyatStat.slnx --verify-no-changes` → exit code 0.
3. `dotnet test --solution VyatStat.slnx` → 73 tests, all passed.
4. Run the host (`dotnet run --project src/backend/Api --launch-profile http`) and
   `curl -i http://localhost:5168/api/nothing` → `404`, `application/problem+json`,
   `"code":"Common.NotFound"`, W3C `traceId`.

## Result

<!-- What was delivered, deviations from the plan, follow-ups (with BACKLOG links), PR link. -->

- Verified on 2026-12-20: build 0 warnings, format clean, 73 of 73 tests passed (58 new).
- Mutation check by hand: excluding `TotalLength` removed, mixed errors taking the first error,
  validation step skipped, `detail` shown outside Development — each makes tests fail.
- The static source-to-test pairing tool reports the Kernel.Application and Kernel.Api sources
  as unpaired because the test folders (`Kernel/Application`, `Kernel/Api`) do not mirror the
  project folders; it is a name heuristic, the tests above cover them.
- Deviations from the plan: queries merged into `ICommand`/`ICommandHandler` (user, item 2);
  folder layout by the user (item 3); `TotalLength` excluded from params (item 3); UTC `Z` JSON
  converter added here (user, item 5); `BadHttpRequestException` answered with its own status.
- Follow-ups written in issues: #8 transaction step, #9 enums as camelCase strings, #16
  `AntiforgeryFilter`, #25 `PagedResponse<T>`.
- **Pull request:** #<number>
