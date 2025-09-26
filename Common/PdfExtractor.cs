using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UglyToad.PdfPig;

namespace BedrockMvcApp.Common
{
    public static class PdfExtractor
    {
        public static string ExtractTextFromPdf(byte[] fileBytes)
        {
            using var doc = PdfDocument.Open(fileBytes);
            var sb = new StringBuilder();

            foreach (var page in doc.GetPages())
            {
                sb.AppendLine(page.Text);
            }

            return sb.ToString();
        }
    }
}