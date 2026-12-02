using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using PowerUtilities.AICode.CsvBinaryTable.Schema;

namespace PowerUtilities.AICode.CsvBinaryTable.Serialization
{
    /// <summary>
    /// 将已解析的三行表头 CSV 行集合编码为紧凑的强类型二进制字节数组。
    /// 在构建期严格校验每个单元格的类型与格式，杜绝错误数据流入运行期。
    /// </summary>
    public static class BinaryTableSerializer
    {
        public static byte[] SerializeFromCsvRows(IReadOnlyList<string[]> csvRows)
        {
            if (csvRows == null || csvRows.Count < BinaryTableFormatConstants.RequiredHeaderRowCount)
            {
                throw new FormatException(
                    $"CSV 至少需要 {BinaryTableFormatConstants.RequiredHeaderRowCount} 行表头（第1行注释、第2行字段名、第3行类型）。");
            }

            BinaryTableSchema schema = BuildSchemaFromHeaderRows(csvRows[0], csvRows[1], csvRows[2]);
            List<string[]> validDataRows = CollectValidDataRows(csvRows);

            using (MemoryStream memoryStream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(memoryStream, Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(BinaryTableFormatConstants.MagicHeader);
                writer.Write(BinaryTableFormatConstants.FormatVersion);
                writer.Write(schema.ColumnCount);

                for (int columnIndex = 0; columnIndex < schema.ColumnCount; columnIndex++)
                {
                    TableColumnDefinition column = schema.Columns[columnIndex];
                    writer.Write(column.FieldName);
                    writer.Write((byte)column.ColumnType);
                }

                writer.Write(validDataRows.Count);

                for (int dataRowIndex = 0; dataRowIndex < validDataRows.Count; dataRowIndex++)
                {
                    WriteTypedDataRow(writer, schema, validDataRows[dataRowIndex], dataRowIndex);
                }

                writer.Flush();
                return memoryStream.ToArray();
            }
        }

        private static BinaryTableSchema BuildSchemaFromHeaderRows(
            string[] commentRow,
            string[] fieldNameRow,
            string[] typeRow)
        {
            int columnCount = fieldNameRow.Length;
            if (columnCount == 0)
            {
                throw new FormatException("CSV 第 2 行字段名不能为空。");
            }

            if (typeRow.Length < columnCount)
            {
                throw new FormatException(
                    $"CSV 第 3 行类型声明列数（{typeRow.Length}）少于字段数列数（{columnCount}）。");
            }

            TableColumnDefinition[] definitions = new TableColumnDefinition[columnCount];
            for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                string commentText = columnIndex < commentRow.Length ? commentRow[columnIndex] : string.Empty;
                TableColumnType parsedType = TableColumnTypeParser.ParseTypeName(typeRow[columnIndex], columnIndex);
                definitions[columnIndex] = new TableColumnDefinition(
                    columnIndex,
                    fieldNameRow[columnIndex],
                    commentText,
                    parsedType);
            }

            return new BinaryTableSchema(definitions);
        }

        private static List<string[]> CollectValidDataRows(IReadOnlyList<string[]> csvRows)
        {
            List<string[]> dataRows = new List<string[]>(Math.Max(0, csvRows.Count - 3));
            for (int rowIndex = BinaryTableFormatConstants.RequiredHeaderRowCount; rowIndex < csvRows.Count; rowIndex++)
            {
                string[] row = csvRows[rowIndex];
                if (row.Length == 0)
                {
                    continue;
                }

                // 允许策划在表格中用 # 开头写临时备注行，编译期自动跳过。
                if (row[0].TrimStart().StartsWith(BinaryTableFormatConstants.CommentLinePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                dataRows.Add(row);
            }

            return dataRows;
        }

        private static void WriteTypedDataRow(
            BinaryWriter writer,
            BinaryTableSchema schema,
            string[] rawRowCells,
            int dataRowIndex)
        {
            for (int columnIndex = 0; columnIndex < schema.ColumnCount; columnIndex++)
            {
                TableColumnDefinition column = schema.Columns[columnIndex];
                string rawCellText = columnIndex < rawRowCells.Length ? rawRowCells[columnIndex] : string.Empty;
                WriteTypedCell(writer, column, rawCellText, dataRowIndex);
            }
        }

        private static void WriteTypedCell(
            BinaryWriter writer,
            TableColumnDefinition column,
            string rawCellText,
            int dataRowIndex)
        {
            string trimmedText = rawCellText != null ? rawCellText.Trim() : string.Empty;
            int displayRowNumber = dataRowIndex + BinaryTableFormatConstants.RequiredHeaderRowCount + 1;

            switch (column.ColumnType)
            {
                case TableColumnType.Int32:
                    if (!int.TryParse(trimmedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
                    {
                        throw new FormatException(
                            $"第 {displayRowNumber} 行字段 \"{column.FieldName}\" 期望整数，实际值：\"{rawCellText}\"。");
                    }

                    writer.Write(intValue);
                    break;

                case TableColumnType.Float32:
                    if (!float.TryParse(trimmedText, NumberStyles.Float, CultureInfo.InvariantCulture, out float floatValue))
                    {
                        throw new FormatException(
                            $"第 {displayRowNumber} 行字段 \"{column.FieldName}\" 期望浮点数，实际值：\"{rawCellText}\"。");
                    }

                    writer.Write(floatValue);
                    break;

                case TableColumnType.String:
                    writer.Write(rawCellText ?? string.Empty);
                    break;

                case TableColumnType.Boolean:
                    writer.Write(ParseBooleanCell(trimmedText, column.FieldName, displayRowNumber));
                    break;

                case TableColumnType.Int32Array:
                    WriteInt32ArrayCell(writer, trimmedText, column.FieldName, displayRowNumber);
                    break;

                case TableColumnType.Float32Array:
                    WriteFloat32ArrayCell(writer, trimmedText, column.FieldName, displayRowNumber);
                    break;

                case TableColumnType.StringArray:
                    WriteStringArrayCell(writer, rawCellText);
                    break;

                default:
                    throw new NotSupportedException($"未支持的序列化列类型：{column.ColumnType}");
            }
        }

        private static bool ParseBooleanCell(string trimmedText, string fieldName, int displayRowNumber)
        {
            if (trimmedText.Equals("true", StringComparison.OrdinalIgnoreCase) || trimmedText == "1")
            {
                return true;
            }

            if (trimmedText.Equals("false", StringComparison.OrdinalIgnoreCase) || trimmedText == "0" || trimmedText.Length == 0)
            {
                return false;
            }

            throw new FormatException(
                $"第 {displayRowNumber} 行字段 \"{fieldName}\" 期望布尔值（true/false/1/0），实际值：\"{trimmedText}\"。");
        }

        private static void WriteInt32ArrayCell(
            BinaryWriter writer,
            string trimmedText,
            string fieldName,
            int displayRowNumber)
        {
            if (string.IsNullOrEmpty(trimmedText))
            {
                writer.Write(0);
                return;
            }

            string[] tokens = trimmedText.Split(BinaryTableFormatConstants.ArrayElementDelimiter);
            writer.Write(tokens.Length);
            for (int tokenIndex = 0; tokenIndex < tokens.Length; tokenIndex++)
            {
                if (!int.TryParse(tokens[tokenIndex].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int elementValue))
                {
                    throw new FormatException(
                        $"第 {displayRowNumber} 行数组字段 \"{fieldName}\" 第 {tokenIndex + 1} 项期望整数，实际值：\"{tokens[tokenIndex]}\"。");
                }

                writer.Write(elementValue);
            }
        }

        private static void WriteFloat32ArrayCell(
            BinaryWriter writer,
            string trimmedText,
            string fieldName,
            int displayRowNumber)
        {
            if (string.IsNullOrEmpty(trimmedText))
            {
                writer.Write(0);
                return;
            }

            string[] tokens = trimmedText.Split(BinaryTableFormatConstants.ArrayElementDelimiter);
            writer.Write(tokens.Length);
            for (int tokenIndex = 0; tokenIndex < tokens.Length; tokenIndex++)
            {
                if (!float.TryParse(tokens[tokenIndex].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float elementValue))
                {
                    throw new FormatException(
                        $"第 {displayRowNumber} 行数组字段 \"{fieldName}\" 第 {tokenIndex + 1} 项期望浮点数，实际值：\"{tokens[tokenIndex]}\"。");
                }

                writer.Write(elementValue);
            }
        }

        private static void WriteStringArrayCell(BinaryWriter writer, string rawCellText)
        {
            if (string.IsNullOrEmpty(rawCellText))
            {
                writer.Write(0);
                return;
            }

            string[] tokens = rawCellText.Split(BinaryTableFormatConstants.ArrayElementDelimiter);
            writer.Write(tokens.Length);
            for (int tokenIndex = 0; tokenIndex < tokens.Length; tokenIndex++)
            {
                writer.Write(tokens[tokenIndex].Trim());
            }
        }
    }
}
