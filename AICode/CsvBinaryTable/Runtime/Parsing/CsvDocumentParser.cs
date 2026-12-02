using System;
using System.Collections.Generic;
using System.Text;

namespace PowerUtilities.AICode.CsvBinaryTable.Parsing
{
    /// <summary>
    /// 遵循 RFC-4180 的 Excel 兼容 CSV 解析器。
    /// 显式剥离 UTF-8 BOM，正确处理双引号包裹的逗号、转义双引号（""）及 Windows/Unix 混合换行符。
    /// </summary>
    public static class CsvDocumentParser
    {
        public static List<string[]> ParseRows(string rawCsvText)
        {
            if (rawCsvText == null)
            {
                throw new ArgumentNullException(nameof(rawCsvText));
            }

            string normalizedText = StripUtf8Bom(rawCsvText);
            List<string[]> parsedRows = new List<string[]>();
            List<string> currentRowCells = new List<string>();
            StringBuilder cellBuilder = new StringBuilder(64);

            bool insideQuotes = false;
            int characterIndex = 0;
            int totalLength = normalizedText.Length;

            while (characterIndex < totalLength)
            {
                char currentCharacter = normalizedText[characterIndex];

                if (insideQuotes)
                {
                    if (currentCharacter == '"')
                    {
                        bool hasEscapedQuote =
                            characterIndex + 1 < totalLength && normalizedText[characterIndex + 1] == '"';
                        if (hasEscapedQuote)
                        {
                            cellBuilder.Append('"');
                            characterIndex += 2;
                            continue;
                        }

                        insideQuotes = false;
                        characterIndex++;
                        continue;
                    }

                    cellBuilder.Append(currentCharacter);
                    characterIndex++;
                    continue;
                }

                if (currentCharacter == '"')
                {
                    insideQuotes = true;
                    characterIndex++;
                    continue;
                }

                if (currentCharacter == ',')
                {
                    currentRowCells.Add(cellBuilder.ToString());
                    cellBuilder.Clear();
                    characterIndex++;
                    continue;
                }

                if (currentCharacter == '\r' || currentCharacter == '\n')
                {
                    currentRowCells.Add(cellBuilder.ToString());
                    cellBuilder.Clear();
                    CommitRowIfNotEmpty(currentRowCells, parsedRows);
                    currentRowCells.Clear();

                    if (currentCharacter == '\r' &&
                        characterIndex + 1 < totalLength &&
                        normalizedText[characterIndex + 1] == '\n')
                    {
                        characterIndex += 2;
                    }
                    else
                    {
                        characterIndex++;
                    }

                    continue;
                }

                cellBuilder.Append(currentCharacter);
                characterIndex++;
            }

            if (insideQuotes)
            {
                throw new FormatException("CSV 文本中存在未闭合的双引号。");
            }

            if (cellBuilder.Length > 0 || currentRowCells.Count > 0)
            {
                currentRowCells.Add(cellBuilder.ToString());
                CommitRowIfNotEmpty(currentRowCells, parsedRows);
            }

            return parsedRows;
        }

        private static void CommitRowIfNotEmpty(List<string> rowCells, List<string[]> parsedRows)
        {
            bool hasNonWhitespaceCell = false;
            for (int cellIndex = 0; cellIndex < rowCells.Count; cellIndex++)
            {
                if (!string.IsNullOrWhiteSpace(rowCells[cellIndex]))
                {
                    hasNonWhitespaceCell = true;
                    break;
                }
            }

            if (!hasNonWhitespaceCell)
            {
                return;
            }

            parsedRows.Add(rowCells.ToArray());
        }

        private static string StripUtf8Bom(string rawText)
        {
            if (rawText.Length > 0 && rawText[0] == '\uFEFF')
            {
                return rawText.Substring(1);
            }

            return rawText;
        }
    }
}
