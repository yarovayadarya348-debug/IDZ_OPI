namespace IDZ;

public interface IDocumentObserver
{
    void OnDocumentOpened(string? path) { }
    void OnParagraphAdded() { }
    void OnParagraphsDeleted(int count) { }
    void OnDocumentSaved(string path) { }
}

public class DocumentSubject
{
    private readonly List<IDocumentObserver> observers = new();
    private int paragraphCount;
    private int savedParagraphCount;
    private int lineBreakCount;

    public void Attach(IDocumentObserver observer) => observers.Add(observer);

    public void Detach(IDocumentObserver observer) => observers.Remove(observer);

    public void Open(string? path, string text)
    {
        paragraphCount = CountParagraphs(text);
        savedParagraphCount = paragraphCount;
        lineBreakCount = CountLineBreaks(text);
        Notify(o => o.OnDocumentOpened(path));
    }

    public void ChangeText(string text)
    {
        int paragraphs = CountParagraphs(text);
        int lineBreaks = CountLineBreaks(text);
        int deleted = paragraphCount - paragraphs;
        bool lineBreakAdded = lineBreaks > lineBreakCount;

        paragraphCount = paragraphs;
        lineBreakCount = lineBreaks;

        if (deleted > 0)
        {
            savedParagraphCount = Math.Min(savedParagraphCount, paragraphs);
            Notify(o => o.OnParagraphsDeleted(deleted));
        }

        if (lineBreakAdded && paragraphs > savedParagraphCount)
        {
            Notify(o => o.OnParagraphAdded());
        }
    }

    public void Save(string path)
    {
        savedParagraphCount = paragraphCount;
        Notify(o => o.OnDocumentSaved(path));
    }

    private void Notify(Action<IDocumentObserver> action)
    {
        foreach (var observer in observers.ToArray())
        {
            action(observer);
        }
    }

    private static int CountParagraphs(string text) =>
        text.Split('\n').Count(line => !string.IsNullOrWhiteSpace(line));

    private static int CountLineBreaks(string text) => text.Count(c => c == '\n');
}

public class TitleObserver : IDocumentObserver
{
    private readonly Form form;
    private string baseTitle = "Notepad";

    public TitleObserver(Form form) => this.form = form;

    public void OnDocumentOpened(string? path)
    {
        SetBaseTitle(path);
        form.Text = baseTitle;
    }

    public void OnParagraphsDeleted(int count) =>
        form.Text = $"{baseTitle} | Видалено абзаців: {count}";

    public void OnDocumentSaved(string path)
    {
        SetBaseTitle(path);
        form.Text = $"{baseTitle} | Дані у файлі оновлено ({DateTime.Now:HH:mm:ss})";
    }

    private void SetBaseTitle(string? path) =>
        baseTitle = path == null ? "Notepad" : "Notepad - " + Path.GetFileName(path);
}

public class AutoSaveObserver : IDocumentObserver
{
    private readonly Form form;
    private readonly Action save;
    private string? currentPath;

    public AutoSaveObserver(Form form, Action save)
    {
        this.form = form;
        this.save = save;
    }

    public void OnDocumentOpened(string? path) => currentPath = path;

    public void OnDocumentSaved(string path) => currentPath = path;

    public void OnParagraphAdded()
    {
        if (currentPath == null)
        {
            form.Text = "Notepad | Для автозбереження спочатку збережіть файл";
            return;
        }
        save();
    }
}