# Accessible and Archival PDF Export in WinForms

Inspect the onboarding guide, then use PDF export and the native TX sidebar to choose tagged PDF or PDF/A-3a and set metadata. Export selected PDF prompts for a destination. Open generated PDF launches the actual file in the system viewer. Validate selected PDF shows the actual TX validator findings and writes JSON. PDF export does not by itself establish conformance.

## Requirements

- Windows x64 and .NET 10 SDK (developed with SDK 10.0.303).
- TX Text Control .NET for Windows Forms SDK **34.0.5** from the official Text Control NuGet feed. Native runtime assembly: **34.0.1900.500**.
- An installed, valid development/trial license. The SDK and proprietary runtime are restored separately and are not distributed in this repository.
- Enterprise-capable licensing for PDF/A and PDF/UA export.

## Restore and run

Configure the official Text Control source and its authentication using your existing Visual Studio/NuGet setup. The included NuGet.Config contains only the non-secret source address and package mapping. Do not put credentials in the repository.

```powershell
dotnet restore
dotnet build -c Release --no-restore
dotnet run -c Release --no-build
```

The application uses a standard STA entry point. All sample documents and business records are fictional and original. Assets are copied relative to AppContext.BaseDirectory; no development-machine paths are required. Runtime output goes to LocalApplicationData/TextControlSamples unless a workflow offers a different destination.

## Workflow check

```powershell
dotnet run -c Release -- --self-test
```

Run this on an interactive Windows desktop with the licensed runtime. The check drives the actual form and native document engine on the UI STA, writes output documents, and records PASS or an exception in test-result.txt in the sample output folder. It exits with code 0 on success. A successful build alone is not a workflow check.

## Source layout

- Program.cs: STA startup and repeatable workflow check.
- SampleForm.cs: scenario UI and document actions.
- Common/EditorWindow.cs: native TX ribbon, application menu, sidebars and file dialogs.
- Common/DocumentFactory.cs: original DOCX source creation using standard Open XML parts.
- Assets/: editable source documents.
- SampleOutput/: example output from the actual TX engine.

## Boundaries

TXTextControl.PDF.Validation checks PDF/UA characteristics; its PDF/A finding only identifies the metadata declaration. Independent veraPDF 1.30.4 reports are included for PDF/UA-1 and PDF/A-3a. Human inspection of reading order and description quality remains required. Validator binaries are not bundled.

Documentation: https://docs.textcontrol.com/tx-text-control-dotnet-winforms/
