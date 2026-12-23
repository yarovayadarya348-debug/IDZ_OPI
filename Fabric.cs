namespace IDZ;

using System.Net;
using System.Text;
using System.Text.RegularExpressions;

public interface ILoader
{
    string Load(string path);
}

public interface ISaver
{
    void Save(string path, string content);
}

public interface IFileFactory
{
    ILoader CreateLoader();
    ISaver CreateSaver();
}

public class TXTLoader : ILoader
{
    public string Load(string path)
    {
        string content = File.ReadAllText(path, Encoding.UTF8);
        return content.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
    }
}

public class TXTSaver : ISaver
{
    public void Save(string path, string content)
    {
        File.WriteAllText(path, content, Encoding.UTF8);
    }
}

public class HTMLLoader : ILoader
{
    public string Load(string path)
    {
        string content = File.ReadAllText(path, Encoding.UTF8);
        content = content.Replace("\r\n", "\n");

        // Службові блоки, вміст яких не є текстом документа
        content = Regex.Replace(content, @"<(head|script|style)\b[^>]*>.*?</\1\s*>\n?", string.Empty,
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        content = Regex.Replace(content, @"<!DOCTYPE[^>]*>\n?|</?(html|body)\b[^>]*>\n?", string.Empty,
            RegexOptions.IgnoreCase);

        // Перенос рядка після </p> та <br> "поглинається", щоб не було подвійних рядків
        content = Regex.Replace(content, @"<br\s*/?>\n?", "\n", RegexOptions.IgnoreCase);
        content = Regex.Replace(content, @"</p\s*>\n?", "\n", RegexOptions.IgnoreCase);
        content = Regex.Replace(content, @"<[^>]+>", string.Empty);
        content = WebUtility.HtmlDecode(content);

        // Прибираємо лише один кінцевий перенос, доданий останнім </p>
        if (content.EndsWith('\n')) content = content[..^1];

        return content.Replace("\n", Environment.NewLine);
    }
}

public class HTMLSaver : ISaver
{
    public void Save(string path, string content)
    {
        string[] paragraphs = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<html>");
        sb.AppendLine("<body>");
        foreach (string p in paragraphs)
        {
            sb.AppendLine($"<p>{WebUtility.HtmlEncode(p)}</p>");
        }
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }
}

public class BINLoader : ILoader
{
    public string Load(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        string content = Encoding.UTF8.GetString(bytes);
        return content.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
    }
}

public class BINSaver : ISaver
{
    public void Save(string path, string content)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        File.WriteAllBytes(path, bytes);
    }
}

public class TXTFactory : IFileFactory
{
    public ILoader CreateLoader() => new TXTLoader();
    public ISaver CreateSaver() => new TXTSaver();
}

public class HTMLFactory : IFileFactory
{
    public ILoader CreateLoader() => new HTMLLoader();
    public ISaver CreateSaver() => new HTMLSaver();
}

public class BINFactory : IFileFactory
{
    public ILoader CreateLoader() => new BINLoader();
    public ISaver CreateSaver() => new BINSaver();
}

public static class FactoryProvider
{
    public static IFileFactory GetFactory(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".html" or ".htm" => new HTMLFactory(),
            ".bin" => new BINFactory(),
            ".txt" => new TXTFactory(),
            _ => throw new NotSupportedException($"Формат файлу \"{extension}\" не підтримується.")
        };
    }
}