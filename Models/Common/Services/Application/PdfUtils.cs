using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace EbWeb.Models.Common.Services.Application;

public static class PdfUtils
{
    public static byte[] UnisciPdf(params byte[][] pdfFiles)
    {
        using var outputDocument = new PdfDocument();

        foreach (var pdf in pdfFiles)
        {
            using var inputStream = new MemoryStream(pdf);
            using var inputDocument = PdfReader.Open(inputStream, PdfDocumentOpenMode.Import);
            for (int i = 0; i < inputDocument.PageCount; i++)
                outputDocument.AddPage(inputDocument.Pages[i]);
        }

        using var outputStream = new MemoryStream();
        outputDocument.Save(outputStream);
        return outputStream.ToArray();
    }
}