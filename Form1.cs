using System.Text.RegularExpressions;

namespace IDZ;

public partial class Form1 : Form
{
    private TextBox editorTextBox;
    private MenuStrip menuStrip;
    private string? currentFilePath = null;

    // Фільтри для діалогів відкриття та збереження
    private const string TxtFilter = "Text files (*.txt)|*.txt";
    private const string HtmlFilter = "HTML files (*.html;*.htm)|*.html;*.htm";
    private const string BinFilter = "Binary files (*.bin)|*.bin";

    public Form1()
    {
        this.Text = "Notepad";
        this.ClientSize = new Size(800, 450);

        // Поле редагування тексту
        editorTextBox = new TextBox();
        editorTextBox.Multiline = true;
        editorTextBox.ScrollBars = ScrollBars.Vertical;
        editorTextBox.AcceptsTab = true;
        editorTextBox.Dock = DockStyle.Fill;
        editorTextBox.HideSelection = false;

        // Меню
        menuStrip = new MenuStrip();

        // File
        var fileMenu = new ToolStripMenuItem("File");
        fileMenu.DropDownItems.Add("New", null, (s, e) => NewFile());
        fileMenu.DropDownItems.Add("Open...", null, (s, e) => OpenFile());
        fileMenu.DropDownItems.Add("Save", null, (s, e) => SaveFile());
        fileMenu.DropDownItems.Add("Save As...", null, (s, e) => SaveFileAs());
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("Exit", null, (s, e) => Close());

        // Edit
        var editMenu = new ToolStripMenuItem("Edit");
        editMenu.DropDownItems.Add("Undo", null, (s, e) => editorTextBox.Undo());
        editMenu.DropDownItems.Add(new ToolStripSeparator());
        editMenu.DropDownItems.Add("Cut", null, (s, e) => editorTextBox.Cut());
        editMenu.DropDownItems.Add("Copy", null, (s, e) => editorTextBox.Copy());
        editMenu.DropDownItems.Add("Paste", null, (s, e) => editorTextBox.Paste());
        editMenu.DropDownItems.Add("Select All", null, (s, e) => editorTextBox.SelectAll());
        editMenu.DropDownItems.Add(new ToolStripSeparator());
        editMenu.DropDownItems.Add("Replace...", null, (s, e) => ReplaceText());
        editMenu.DropDownItems.Add("Remove extra spaces/tabs", null, (s, e) => CleanWhitespace());

        // Search
        var searchMenu = new ToolStripMenuItem("Search");
        searchMenu.DropDownItems.Add("First Name Surname", null, (s, e) => FindName());
        searchMenu.DropDownItems.Add("First Surname with initials", null, (s, e) => FindInitials());
        searchMenu.DropDownItems.Add("C# keywords check", null, (s, e) => CheckKeywords());

        // Format (регістр виділеного фрагмента)
        var formatMenu = new ToolStripMenuItem("Format");
        formatMenu.DropDownItems.Add("UPPERCASE", null, (s, e) => ChangeCase(CaseMode.Upper));
        formatMenu.DropDownItems.Add("lowercase", null, (s, e) => ChangeCase(CaseMode.Lower));
        formatMenu.DropDownItems.Add("iNVERT cASE", null, (s, e) => ChangeCase(CaseMode.Invert));

        // Statistics
        var statsMenu = new ToolStripMenuItem("Statistics");
        statsMenu.Click += (s, e) => ShowStatistics();

        // About
        var aboutMenu = new ToolStripMenuItem("About");
        aboutMenu.Click += (s, e) => MessageBox.Show(
            "Notepad\nЛабораторна робота IDZ",
            "About", MessageBoxButtons.OK, MessageBoxIcon.Information);

        menuStrip.Items.AddRange(new ToolStripItem[] { fileMenu, editMenu, searchMenu, formatMenu, statsMenu, aboutMenu });

        this.Controls.Add(editorTextBox);
        this.Controls.Add(menuStrip);
        this.MainMenuStrip = menuStrip;

        InitializeComponent();
    }

    // File 

    private void NewFile()
    {
        editorTextBox.Clear();
        currentFilePath = null;
        this.Text = "Notepad";
    }

    private void OpenFile()
    {
        using var dialog = new OpenFileDialog();
        dialog.Filter = "All supported (*.txt;*.html;*.htm;*.bin)|*.txt;*.html;*.htm;*.bin|"
            + $"{TxtFilter}|{HtmlFilter}|{BinFilter}";
        dialog.Title = "Select a file";

        if (dialog.ShowDialog() != DialogResult.OK) return;

        try
        {
            ILoader loader = FactoryProvider.GetFactory(dialog.FileName).CreateLoader();
            editorTextBox.Text = loader.Load(dialog.FileName);
            currentFilePath = dialog.FileName;
            this.Text = "Notepad - " + Path.GetFileName(currentFilePath);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error reading file: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveFile()
    {
        if (currentFilePath == null)
        {
            SaveFileAs();
            return;
        }
        WriteToFile(currentFilePath);
    }

    private void SaveFileAs()
    {
        using var dialog = new SaveFileDialog();
        dialog.Filter = $"{TxtFilter}|{HtmlFilter}|{BinFilter}";
        dialog.Title = "Save file";
        if (currentFilePath != null)
        {
            // Пропонуємо поточну назву та формат
            dialog.FileName = Path.GetFileName(currentFilePath);
            dialog.FilterIndex = Path.GetExtension(currentFilePath).ToLowerInvariant() switch
            {
                ".html" or ".htm" => 2,
                ".bin" => 3,
                _ => 1
            };
        }

        if (dialog.ShowDialog() != DialogResult.OK) return;

        if (WriteToFile(dialog.FileName))
        {
            currentFilePath = dialog.FileName;
            this.Text = "Notepad - " + Path.GetFileName(currentFilePath);
        }
    }

    private bool WriteToFile(string path)
    {
        try
        {
            ISaver saver = FactoryProvider.GetFactory(path).CreateSaver();
            saver.Save(path, editorTextBox.Text);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving file: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    // Search 

    private void SelectMatch(Match m, string notFoundMessage)
    {
        if (!m.Success)
        {
            MessageBox.Show(notFoundMessage, "Search", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        editorTextBox.Focus();
        editorTextBox.Select(m.Index, m.Length);
        editorTextBox.ScrollToCaret();
    }

    // 1) Два слова з великої літери, розділені рівно одним пробілом
    private void FindName()
    {
        var m = Regex.Match(editorTextBox.Text, @"(?<![\p{L} ])\p{Lu}\p{Ll}+ \p{Lu}\p{Ll}+(?![\p{L} ])");
        SelectMatch(m, "Ім'я та прізвище не знайдено.");
    }

    // 2) Прізвище з ініціалами
    private void FindInitials()
    {
        var m = Regex.Match(editorTextBox.Text, @"\p{Lu}\p{Ll}+ \p{Lu}\.\p{Lu}\.");
        SelectMatch(m, "Прізвище з ініціалами не знайдено.");
    }

    // 3) Ключові слова C#
    private static readonly string[] CSharpKeywords =
    {
        "bool","break","byte","case","catch","char","class","const", "double","else"
    };

    private void CheckKeywords()
    {
        var regex = new Regex(@"\b(" + string.Join("|", CSharpKeywords) + @")\b");
        var m = regex.Match(editorTextBox.Text);
        if (m.Success)
        {
            SelectMatch(m, "");
            MessageBox.Show($"Знайдено ключове слово C#: \"{m.Value}\" (виділено перше входження).",
                "Search", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show("Ключових слів C# у тексті немає.", "Search",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    // Edit

    // 6) Заміна однієї послідовності літер іншою
    private void ReplaceText()
    {
        using var dlg = new Form
        {
            Text = "Replace", ClientSize = new Size(300, 130),
            FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false
        };
        var findBox = new TextBox { Location = new Point(80, 15), Width = 200 };
        var replBox = new TextBox { Location = new Point(80, 50), Width = 200 };
        var ok = new Button { Text = "Replace all", Location = new Point(180, 90), DialogResult = DialogResult.OK };
        dlg.Controls.Add(new Label { Text = "Find:", Location = new Point(15, 18), AutoSize = true });
        dlg.Controls.Add(new Label { Text = "Replace:", Location = new Point(15, 53), AutoSize = true });
        dlg.Controls.AddRange(new Control[] { findBox, replBox, ok });
        dlg.AcceptButton = ok;

        if (dlg.ShowDialog(this) != DialogResult.OK || findBox.Text.Length == 0) return;

        editorTextBox.Text = editorTextBox.Text.Replace(findBox.Text, replBox.Text);
    }

    // 10) Прибрати зайві пробіли/табуляції та рядки, що складаються лише з них
    private void CleanWhitespace()
    {
        var lines = editorTextBox.Text.Split(new[] { "\r\n" }, StringSplitOptions.None);
        var result = new List<string>();

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;           
            string cleaned = Regex.Replace(line, @"[ \t]+", " ").Trim(' ');
            result.Add(cleaned);
        }

        editorTextBox.Text = string.Join("\r\n", result);
    }

    //Format

    private enum CaseMode { Upper, Lower, Invert }

    // 7) Зміна регістру виділеного фрагмента
    private void ChangeCase(CaseMode mode)
    {
        if (editorTextBox.SelectionLength == 0)
        {
            MessageBox.Show("Спочатку виділіть фрагмент тексту.", "Warning",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string selected = editorTextBox.SelectedText;
        string changed = mode switch
        {
            CaseMode.Upper => selected.ToUpper(),
            CaseMode.Lower => selected.ToLower(),
            _ => new string(selected.Select(c =>
                    char.IsUpper(c) ? char.ToLower(c) :
                    char.IsLower(c) ? char.ToUpper(c) : c).ToArray())
        };

        int start = editorTextBox.SelectionStart;
        editorTextBox.SelectedText = changed;
        editorTextBox.Select(start, changed.Length);
    }

    // Statistics

    private void ShowStatistics()
    {
        string text = editorTextBox.Text;

        double fileSizeKb = System.Text.Encoding.UTF8.GetByteCount(text) / 1024.0;
        int totalChars = text.Length;

        string[] lines = text.Split(new[] { "\r\n" }, StringSplitOptions.None);
        int emptyLinesCount = lines.Count(l => string.IsNullOrWhiteSpace(l));
        int paragraphsCount = lines.Count(l => !string.IsNullOrWhiteSpace(l));

        double authorPages = totalChars / 1800.0;

        int cyrillicLetters = 0, latinLetters = 0, digits = 0, punctuationMarks = 0, specialChars = 0;
        int cyrillicVowels = 0, cyrillicConsonants = 0, latinVowels = 0, latinConsonants = 0;

        string cyrillicVowelChars = "аеєиіїоуюяАЕЄИІЇОУЮЯ";
        string latinVowelChars = "aeiouyAEIOUY";

        foreach (char c in text)
        {
            if (char.IsDigit(c))
            {
                digits++;
            }
            else if (char.IsPunctuation(c))
            {
                punctuationMarks++;
            }
            else if ((c >= 'а' && c <= 'я') || (c >= 'А' && c <= 'Я') || "єЄіІїЇґҐ".Contains(c))
            {
                cyrillicLetters++;
                if (cyrillicVowelChars.Contains(c)) cyrillicVowels++;
                else cyrillicConsonants++;
            }
            else if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
            {
                latinLetters++;
                if (latinVowelChars.Contains(c)) latinVowels++;
                else latinConsonants++;
            }
            else if (!char.IsWhiteSpace(c))
            {
                specialChars++;
            }
        }

        string statsMessage = "Text statistics:\n\n" +
            $"• Size: {fileSizeKb:F2} KB\n" +
            $"• Number of characters: {totalChars}\n" +
            $"• Number of paragraphs: {paragraphsCount}\n" +
            $"• Empty lines: {emptyLinesCount}\n" +
            $"• Author pages (1800 chars): {authorPages:F2}\n\n" +
            $"• Cyrillic letters: {cyrillicLetters} (Vowels: {cyrillicVowels}, Consonants: {cyrillicConsonants})\n" +
            $"• Latin letters: {latinLetters} (Vowels: {latinVowels}, Consonants: {latinConsonants})\n" +
            $"• Digits: {digits}\n" +
            $"• Punctuation marks: {punctuationMarks}\n" +
            $"• Special characters: {specialChars}";

        MessageBox.Show(statsMessage, "Statistics", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}