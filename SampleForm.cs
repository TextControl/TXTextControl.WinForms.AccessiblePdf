using System.Globalization;
using SampleInfrastructure;
using TXTextControl;
using TXTextControl.PDF.Validation;

namespace WinFormsAccessiblePdfExport;
public sealed class SampleForm : EditorWindow
{
    private readonly ComboBox profile = new()
    {
        Width = 254,
        DropDownStyle = ComboBoxStyle.DropDownList
    };
    private readonly TextBox title = new()
    {
        Width = 254,
        Text = "Northwind employee onboarding guide"
    };
    private readonly TextBox author = new()
    {
        Width = 254,
        Text = "Northwind Studio"
    };
    private readonly ListBox outputs = new()
    {
        Width = 254,
        Height = 130
    };
    private readonly List<string> files = [];
    public SampleForm() : base("Accessible PDF export · TX Text Control", "AccessiblePdf")
    {
        Action("Open DOCX", OpenSource, true);
        Action("Reset source", Reset, true);
        Action("Save source DOCX", SaveSource, true);
        Action("Output folder", PickFolder, true);
        Workflow.Text = "PDF export";
        CommandGroup("Output");
        Note("Format");
        profile.Items.AddRange(["Tagged PDF (PDF/UA workflow)", "PDF/A-3a (archival)"]);
        profile.SelectedIndex = 0;
        Tools.Controls.Add(profile);
        Note("Document title");
        Tools.Controls.Add(title);
        Note("Author");
        Tools.Controls.Add(author);
        Action("Export selected PDF", () => Export(false));
        Action("Open generated PDF", OpenPdf);
        Tools.Controls.Add(outputs);
        Action("Validate selected PDF", ValidateSelected);
        Action("Show export settings", () => ShowWorkflowPanel("PDF export"));
        Shown += (_, _) =>
        {
            Reset();
            ShowWorkflowPanel("PDF export");
        };
    }

    public static byte[] Source() => DocumentFactory.Build("Northwind employee onboarding guide", [DocumentFactory.P("Employee onboarding guide", "Heading1"), DocumentFactory.P("Northwind Studio · Welcome to the team"), DocumentFactory.P("Your first week", "Heading2"), DocumentFactory.P("Start with a short introduction to your team and the tools you will use. Your mentor will help you prepare the workspace, review your first assignment, and publish an approved document."), DocumentFactory.Table(["Day", "Activity", "Contact"], ["Monday", "Workspace and account setup", "Team mentor"], ["Tuesday", "Document workflow training", "Operations"], ["Wednesday", "First assignment review", "Project lead"]), DocumentFactory.P("Document workflow", "Heading2"), DocumentFactory.P("Prepare your source content with clear headings. Ask a colleague to review the text and the table before distributing a final PDF. Keep the editable source for future updates."), System.Xml.Linq.XElement.Parse("""
        <w:p xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:hyperlink xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" r:id="link"><w:r><w:rPr><w:color w:val="5F3299"/><w:u w:val="single"/></w:rPr><w:t>Visit the Text Control product website</w:t></w:r></w:hyperlink></w:p>
        """), DocumentFactory.P("Before you publish", "Heading2"), DocumentFactory.P("Check that headings follow a logical order, the table is understandable row by row, and the workflow illustration has a meaningful description. Read the exported document in its intended order before sharing it.")], true);
    private void Reset()
    {
        Editor.Load(Source(), BinaryStreamType.WordprocessingML);
        ApplySemantics();
        Status.Text = "Structured source loaded · headings, table header, image description and link";
    }

    private void ApplySemantics()
    {
        Editor.Select(0, Editor.Text.Length);
        Editor.Selection.Culture = CultureInfo.GetCultureInfo("en-US");
        Editor.DocumentSettings.DocumentTitle = title.Text;
        foreach (var heading in new[]
        {
            ("Employee onboarding guide", 1),
            ("Your first week", 2),
            ("Document workflow", 2),
            ("Before you publish", 2)
        }

        )
        {
            int index = Editor.Find(heading.Item1, 0, FindOptions.NoMessageBox);
            if (index >= 0)
            {
                Editor.Select(index, heading.Item1.Length);
                Editor.Selection.ParagraphFormat.StructureLevel = heading.Item2;
            }
        }

        foreach (TXTextControl.Table table in Editor.Tables)
        {
            table.DescriptiveText = "First-week onboarding schedule with day, activity and contact columns.";
            table.Rows[1].IsHeader = true;
        }

        foreach (TXTextControl.Image image in Editor.Images)
            image.DescriptiveText = "A three-stage document workflow: prepare the source, review the content, then publish the document.";
        foreach (HypertextLink link in Editor.HypertextLinks)
            link.DescriptiveText = "Text Control product website";
        Editor.Select(0, 0);
    }

    private void OpenSource()
    {
        var path = ChooseInput("Word document (*.docx)|*.docx");
        if (path != null)
        {
            Editor.Load(path, StreamType.WordprocessingML);
            title.Text = Editor.DocumentSettings.DocumentTitle;
            Status.Text = "Source opened · inspect its structure and alternative descriptions before export";
        }
    }

    private void SaveSource()
    {
        var path = ChooseOutput("onboarding-guide.docx", "Word document (*.docx)|*.docx");
        if (path != null)
        {
            Editor.DocumentSettings.DocumentTitle = title.Text;
            Editor.Save(path, StreamType.WordprocessingML);
            Status.Text = "Editable source saved.";
        }
    }

    private void Export(bool useDefault)
    {
        if (string.IsNullOrWhiteSpace(title.Text))
            throw new InvalidOperationException("Enter a meaningful document title.");
        bool archival = profile.SelectedIndex == 1;
        string name = archival ? "onboarding-pdfa-3a.pdf" : "onboarding-tagged.pdf";
        string? path = useDefault ? Path.Combine(OutputFolder, name) : ChooseOutput(name, "PDF (*.pdf)|*.pdf");
        if (path == null)
            return;
        Editor.DocumentSettings.DocumentTitle = title.Text;
        var settings = new SaveSettings
        {
            DocumentTitle = title.Text,
            Author = author.Text,
            CreatorApplication = "TX Text Control WinForms onboarding sample"
        };
        Editor.Save(path, archival ? StreamType.AdobePDFA : StreamType.AdobePDF, settings);
        files.Add(path);
        outputs.Items.Add(Path.GetFileName(path));
        outputs.SelectedIndex = outputs.Items.Count - 1;
        Status.Text = "PDF exported · select Validate selected PDF to inspect accessibility findings";
    }

    private void OpenPdf()
    {
        if (outputs.SelectedIndex >= 0)
            ShowFile(files[outputs.SelectedIndex]);
    }

    private void ValidateSelected()
    {
        if (outputs.SelectedIndex < 0)
        {
            Status.Text = "Export or select a PDF first.";
            return;
        }

        string path = files[outputs.SelectedIndex];
        var report = PdfUaValidator.Validate(File.ReadAllBytes(path));
        File.WriteAllText(Path.ChangeExtension(path, "validation.json"), PdfUaValidator.ToJson(report, true));
        using var dialog = new Form
        {
            Text = "PDF/UA validation · " + Path.GetFileName(path),
            Width = 1150,
            Height = 800,
            StartPosition = FormStartPosition.CenterParent
        };
        var summary = new Label
        {
            Dock = DockStyle.Top,
            Height = 80,
            Padding = new Padding(12),
            Text = $"Status: {report.Status}\nTitle: {report.DocumentTitle} · Language: {report.DocumentLanguage}\nPDF/A conformance is outside this validator's scope. Reading order and description quality also require human review."};
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoGenerateColumns = true,
            AllowUserToAddRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            DataSource = report.Findings.Select(f => new { f.Passed, f.Severity, f.RuleId, f.Message }).ToList()
        };
        dialog.Controls.Add(grid);
        dialog.Controls.Add(summary);
        dialog.ShowDialog(this);
        Status.Text = "Accessibility validation: " + report.Status;
    }

    public override Task RunChecks()
    {
        Reset();
        Editor.Save(Asset("onboarding-guide.docx"), StreamType.WordprocessingML);
        foreach (int index in new[]
        {
            0,
            1
        }

        )
        {
            profile.SelectedIndex = index;
            Export(true);
            var path = files[^1];
            VerifyPdf(path);
            var report = PdfUaValidator.Validate(File.ReadAllBytes(path));
            File.WriteAllText(Path.ChangeExtension(path, "validation.json"), PdfUaValidator.ToJson(report, true));
            Check(report.DocumentTitle == title.Text, "PDF title");
            Check(!string.IsNullOrWhiteSpace(report.DocumentLanguage), "PDF language");
        }

        Check(Editor.Images.Count == 1 && Editor.Tables.Count == 1, "Structured source image and table");
        return Task.CompletedTask;
    }
}
