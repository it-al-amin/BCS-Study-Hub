using BCSStudyHub.Application.Admin;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Writer;

namespace BCSStudyHub.Infrastructure.Books;

internal sealed record OutlineEntry(string Title, int Page);

/// <summary>
/// Local, offline reading of an uploaded PDF (text layer, bookmarks, single-page extracts). Nothing leaves the server here.
/// Untrusted file: parsing is lenient, every call is guarded, and callers cap the page count first.
/// </summary>
internal sealed class PdfBookReader : IDisposable
{
    private readonly PdfDocument document;

    private PdfBookReader(PdfDocument document) => this.document = document;

    public static PdfBookReader Open(byte[] bytes)
    {
        try
        {
            return new PdfBookReader(PdfDocument.Open(bytes, new ParsingOptions { UseLenientParsing = true, SkipMissingFonts = true }));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new AdminException(422, "Unreadable PDF", "The PDF could not be read. It may be damaged or password protected.");
        }
    }

    public int PageCount => document.NumberOfPages;

    public string PageText(int page)
    {
        try
        {
            return document.GetPage(page).Text.Trim();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return string.Empty; // an unreadable page counts as "no text"
        }
    }

    /// <summary>Top-level bookmarks with a valid destination page, in page order.</summary>
    public List<OutlineEntry> Outline()
    {
        var entries = new List<OutlineEntry>();
        try
        {
            if (document.TryGetBookmarks(out var bookmarks))
            {
                foreach (var node in bookmarks.Roots)
                {
                    if (node is UglyToad.PdfPig.Outline.DocumentBookmarkNode target && target.PageNumber >= 1 && target.PageNumber <= PageCount && !string.IsNullOrWhiteSpace(node.Title))
                    {
                        entries.Add(new OutlineEntry(node.Title.Trim(), target.PageNumber));
                    }
                }
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return [];
        }

        return entries.OrderBy(entry => entry.Page).ToList();
    }

    /// <summary>A one-page PDF containing just <paramref name="page"/>, for OCR.</summary>
    public byte[] SinglePage(int page)
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(document, page);
        return builder.Build();
    }

    public void Dispose() => document.Dispose();
}
