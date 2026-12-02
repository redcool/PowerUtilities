using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using PowerUtilities.AICode.CsvBinaryTable.Parsing;
using PowerUtilities.AICode.CsvBinaryTable.Serialization;
using PowerUtilities.AICode.CsvBinaryTable.Table;

namespace PowerUtilities.AICode.CsvBinaryTable
{
    /// <summary>
    /// 单表转换结果摘要。
    /// </summary>
    public readonly struct CsvConversionSummary
    {
        public string SourceCsvPath { get; }
        public string OutputBinaryPath { get; }
        public int ColumnCount { get; }
        public int RowCount { get; }
        public int BinaryByteLength { get; }

        public CsvConversionSummary(
            string sourceCsvPath,
            string outputBinaryPath,
            int columnCount,
            int rowCount,
            int binaryByteLength)
        {
            SourceCsvPath = sourceCsvPath;
            OutputBinaryPath = outputBinaryPath;
            ColumnCount = columnCount;
            RowCount = rowCount;
            BinaryByteLength = binaryByteLength;
        }
    }

    /// <summary>
    /// CSV → 二进制数据表集中转换编排器（Orchestrator）。
    /// 统一调度解析、强类型序列化、可选往返校验（含主键唯一性校验）以及文件落盘。
    /// </summary>
    public static class CsvToBinaryConversionOrchestrator
    {
        /// <summary>
        /// 在内存中完成 CSV 字符串到二进制字节数组的转换与往返校验。
        /// </summary>
        public static byte[] ConvertCsvTextToBinaryBytes(string rawCsvText, bool verifyRoundTrip = true)
        {
            List<string[]> parsedRows = CsvDocumentParser.ParseRows(rawCsvText);
            byte[] binaryBytes = BinaryTableSerializer.SerializeFromCsvRows(parsedRows);

            if (verifyRoundTrip)
            {
                // 往返反序列化可提前捕获重复主键、列错位或编码截断问题，防止坏表进入打包流程。
                BinaryTableDeserializer.Deserialize(binaryBytes);
            }

            return binaryBytes;
        }

        /// <summary>
        /// 将单个磁盘 CSV 文件编译为目标 .bytes 二进制文件。
        /// </summary>
        public static CsvConversionSummary ConvertCsvFileToBinaryFile(
            string sourceCsvFilePath,
            string outputBinaryFilePath,
            bool verifyRoundTrip = true)
        {
            if (string.IsNullOrWhiteSpace(sourceCsvFilePath) || !File.Exists(sourceCsvFilePath))
            {
                throw new FileNotFoundException($"找不到源 CSV 文件：{sourceCsvFilePath}", sourceCsvFilePath);
            }

            string rawCsvText = File.ReadAllText(sourceCsvFilePath, Encoding.UTF8);
            byte[] binaryBytes = ConvertCsvTextToBinaryBytes(rawCsvText, verifyRoundTrip);
            BinaryDataTable verifiedTable = BinaryTableDeserializer.Deserialize(binaryBytes);

            string outputDirectory = Path.GetDirectoryName(outputBinaryFilePath);
            if (!string.IsNullOrEmpty(outputDirectory) && !Directory.Exists(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            File.WriteAllBytes(outputBinaryFilePath, binaryBytes);

            return new CsvConversionSummary(
                sourceCsvPath: sourceCsvFilePath,
                outputBinaryPath: outputBinaryFilePath,
                columnCount: verifiedTable.Schema.ColumnCount,
                rowCount: verifiedTable.RowCount,
                binaryByteLength: binaryBytes.Length);
        }
    }
}
