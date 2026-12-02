using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using UglyToad.PdfPig;

namespace InterviewPrep.Api.Services;

/// <summary>Thrown with a message that is safe to show to the user.</summary>
public class ResumeReadException(string message) : Exception(message);

/// <summary>
/// Turns an uploaded resume (PDF, DOCX or TXT) into plain text.
/// The file itself is never saved: we read it in memory, keep only the text for one request, then forget it.
/// </summary>
public class ResumeTextExtractor
{
    public const long MaxBytes = 5 * 1024 * 1024;   // 5 MB
    private const int MaxChars = 12_000;            // enough for a resume; keeps the AI prompt small
    private const int MinChars = 80;                // below this the file is probably empty or a scan
    private const int MaxPdfPages = 10;

    public async Task<string> ExtractAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0) throw new ResumeReadException("The file is empty.");
        if (file.Length > MaxBytes) throw new ResumeReadException("The file is too large. Please upload a resume under 5 MB.");

        // Copy to memory (PDF and ZIP readers need a seekable stream).
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        string text;

        try
        {
            text = extension switch
            {
                ".pdf" when IsPdf(bytes) => ReadPdf(bytes),
                ".docx" when IsZip(bytes) => ReadDocx(bytes),
                ".txt" => Encoding.UTF8.GetString(bytes),
                _ => throw new ResumeReadException("Unsupported file. Please upload a PDF, DOCX or TXT resume.")
            };
        }
        catch (ResumeReadException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new ResumeReadException("We couldn't read that file. Try saving it again as a PDF or DOCX, or upload a TXT version.");
        }

        text = Regex.Replace(text, @"[ \t]+", " ");          // collapse spaces and tabs
        text = Regex.Replace(text, @"(\r?\n\s*){3,}", "\n\n"); // collapse blank-line runs
        text = text.Trim();

        if (text.Length < MinChars)
            throw new ResumeReadException(
                "We couldn't find enough text in that file. If it is a scanned image, upload a text-based PDF, a DOCX or a TXT file.");

        return text.Length > MaxChars ? text[..MaxChars] : text;
    }

    // Check the file's real "magic bytes", not only its name, so a renamed file is rejected.
    private static bool IsPdf(byte[] b) => b.Length > 4 && b[0] == '%' && b[1] == 'P' && b[2] == 'D' && b[3] == 'F';
    private static bool IsZip(byte[] b) => b.Length > 4 && b[0] == 'P' && b[1] == 'K';

    private static string ReadPdf(byte[] bytes)
    {
        using var pdf = PdfDocument.Open(bytes);
        var sb = new StringBuilder();
        foreach (var page in pdf.GetPages().Take(MaxPdfPages))
        {
            sb.AppendLine(page.Text);
        }
        return sb.ToString();
    }

    // A .docx is a ZIP file; the text lives in word/document.xml inside <w:t> elements grouped by <w:p> paragraphs.
    private static string ReadDocx(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var entry = zip.GetEntry("word/document.xml")
                    ?? throw new ResumeReadException("That doesn't look like a valid Word document.");

        // Guard against "zip bombs": refuse to inflate an unreasonably large XML part.
        if (entry.Length > 20 * 1024 * 1024)
            throw new ResumeReadException("That document is too large to read.");

        // Uploaded files are untrusted: forbid DTDs (blocks "billion laughs" / external-entity tricks) and cap the size.
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 20_000_000
        };
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, settings);
        var doc = XDocument.Load(reader);
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        var sb = new StringBuilder();
        foreach (var paragraph in doc.Descendants(w + "p"))
        {
            foreach (var t in paragraph.Descendants(w + "t")) sb.Append(t.Value);
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
