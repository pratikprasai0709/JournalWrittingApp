using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using JournalApp.Models;

namespace JournalApp.Services;

public class JournalPdfService
{
    private readonly JournalDatabase _db;

    public JournalPdfService(JournalDatabase db)
    {
        _db = db;
    }

    public async Task<byte[]> ExportEntriesRangeAsync(DateTime start, DateTime end)
    {
        var entries = await _db.GetEntriesByDateRangeAsync(start, end);
        if (entries == null || !entries.Any()) return Array.Empty<byte>();

        foreach (var entry in entries)
        {
            await _db.PopulateTagsAsync(entry);
        }

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1, QuestPDF.Infrastructure.Unit.Inch);
                page.PageColor(QuestPDF.Helpers.Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily(QuestPDF.Helpers.Fonts.Verdana));

                page.Header().PaddingBottom(20).Column(headerColumn =>
                {
                    headerColumn.Item().Text("Journal Export").FontSize(24).SemiBold().FontColor(QuestPDF.Helpers.Colors.Blue.Medium);
                    headerColumn.Item().Text($"{start:MMM dd, yyyy} - {end:MMM dd, yyyy}").FontSize(12).FontColor(QuestPDF.Helpers.Colors.Grey.Medium);
                });

                page.Content().Column(column =>
                {
                    column.Spacing(25);
                    foreach (var entry in entries)
                    {
                        column.Item().BorderBottom(1).BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten3).PaddingBottom(15).Column(entryColumn =>
                        {
                            entryColumn.Spacing(8);
                            entryColumn.Item().Row(row =>
                            {
                                row.RelativeItem().Text(string.IsNullOrWhiteSpace(entry.Title) ? "Untitled" : entry.Title).FontSize(16).Bold();
                                row.ConstantItem(120).Text(entry.EntryDate.ToString("ddd, MMM dd, yyyy")).AlignRight().FontSize(10).FontColor(QuestPDF.Helpers.Colors.Grey.Medium);
                            });

                            if (!string.IsNullOrEmpty(entry.Moods))
                            {
                                var mood = entry.Moods.Split(';')[0];
                                entryColumn.Item().Background(QuestPDF.Helpers.Colors.Grey.Lighten4).PaddingHorizontal(8).PaddingVertical(2).Text(mood).FontSize(9).Italic();
                            }

                            if (entry.Tags != null && entry.Tags.Any())
                            {
                                entryColumn.Item().Text($"Tags: {string.Join(", ", entry.Tags.Select(t => t.Name))}").FontSize(9).FontColor(QuestPDF.Helpers.Colors.Blue.Darken2);
                            }

                            entryColumn.Item().PaddingTop(5).Text(entry.Content ?? "");
                        });
                    }
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    public async Task<byte[]> ExportSingleEntryAsync(JournalEntry entry)
    {
        if (entry == null) return Array.Empty<byte>();
        await _db.PopulateTagsAsync(entry);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1, QuestPDF.Infrastructure.Unit.Inch);
                page.PageColor(QuestPDF.Helpers.Colors.White);
                page.DefaultTextStyle(x => x.FontSize(12).FontFamily(QuestPDF.Helpers.Fonts.Verdana));

                page.Content().PaddingVertical(20).Column(column =>
                {
                    column.Spacing(12);
                    
                    column.Item().Text(string.IsNullOrWhiteSpace(entry.Title) ? "Untitled Entry" : entry.Title).FontSize(24).Bold();
                    column.Item().Text(entry.EntryDate.ToLongDateString()).FontSize(14).FontColor(QuestPDF.Helpers.Colors.Grey.Medium);

                    if (!string.IsNullOrEmpty(entry.Moods))
                    {
                        var mood = entry.Moods.Split(';')[0];
                        column.Item().PaddingTop(5).Background(QuestPDF.Helpers.Colors.Grey.Lighten4).PaddingHorizontal(10).PaddingVertical(4).Text(mood).FontSize(11).SemiBold();
                    }

                    if (entry.Tags != null && entry.Tags.Any())
                    {
                        column.Item().Text($"Tags: {string.Join(", ", entry.Tags.Select(t => t.Name))}").FontSize(10).FontColor(QuestPDF.Helpers.Colors.Blue.Medium);
                    }

                    column.Item().PaddingTop(20).Text(entry.Content ?? "").LineHeight(1.5f);
                    
                    column.Item().PaddingTop(50).BorderTop(1).BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten2).PaddingTop(10).AlignCenter().Text("Generated by MyJournals").FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Lighten1);
                });
            });
        });

        return document.GeneratePdf();
    }
}
