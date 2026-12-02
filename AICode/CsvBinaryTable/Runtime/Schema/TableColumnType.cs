using System;

namespace PowerUtilities.AICode.CsvBinaryTable.Schema
{
    /// <summary>
    /// 二进制数据表支持的列字段类型。
    /// 使用固定字节编码写入二进制流，确保版本向后可校验。
    /// </summary>
    public enum TableColumnType : byte
    {
        Int32 = 1,
        Float32 = 2,
        String = 3,
        Boolean = 4,
        Int32Array = 5,
        Float32Array = 6,
        StringArray = 7
    }

    public static class TableColumnTypeParser
    {
        public static TableColumnType ParseTypeName(string rawTypeName, int columnIndex)
        {
            if (string.IsNullOrWhiteSpace(rawTypeName))
            {
                throw new FormatException($"第 {columnIndex + 1} 列缺少类型声明。");
            }

            string normalizedTypeName = rawTypeName.Trim().ToLowerInvariant();
            switch (normalizedTypeName)
            {
                case "int":
                case "int32":
                    return TableColumnType.Int32;

                case "float":
                case "float32":
                case "single":
                    return TableColumnType.Float32;

                case "string":
                case "text":
                    return TableColumnType.String;

                case "bool":
                case "boolean":
                    return TableColumnType.Boolean;

                case "int[]":
                case "int32[]":
                    return TableColumnType.Int32Array;

                case "float[]":
                case "float32[]":
                    return TableColumnType.Float32Array;

                case "string[]":
                    return TableColumnType.StringArray;

                default:
                    throw new FormatException(
                        $"第 {columnIndex + 1} 列包含不支持的类型声明 \"{rawTypeName}\"。");
            }
        }
    }
}
