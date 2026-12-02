using System;
using PowerUtilities.AICode.CsvBinaryTable.Schema;

namespace PowerUtilities.AICode.CsvBinaryTable.Table
{
    /// <summary>
    /// 单行强类型二进制数据记录。
    /// 所有字段在加载二进制表时已完成强类型解码，运行期读取零字符串解析。
    /// </summary>
    public sealed class BinaryDataRow
    {
        private readonly BinaryTableSchema schema;
        private readonly object[] typedValues;

        public int RowIndex { get; }

        public BinaryDataRow(int rowIndex, BinaryTableSchema schema, object[] typedValues)
        {
            RowIndex = rowIndex;
            this.schema = schema;
            this.typedValues = typedValues;
        }

        public int GetInt32(string fieldName)
        {
            TableColumnDefinition column = ValidateColumnType(fieldName, TableColumnType.Int32);
            return (int)typedValues[column.ColumnIndex];
        }

        public float GetFloat32(string fieldName)
        {
            TableColumnDefinition column = ValidateColumnType(fieldName, TableColumnType.Float32);
            return (float)typedValues[column.ColumnIndex];
        }

        public string GetString(string fieldName)
        {
            TableColumnDefinition column = ValidateColumnType(fieldName, TableColumnType.String);
            return (string)typedValues[column.ColumnIndex];
        }

        public bool GetBoolean(string fieldName)
        {
            TableColumnDefinition column = ValidateColumnType(fieldName, TableColumnType.Boolean);
            return (bool)typedValues[column.ColumnIndex];
        }

        public int[] GetInt32Array(string fieldName)
        {
            TableColumnDefinition column = ValidateColumnType(fieldName, TableColumnType.Int32Array);
            return (int[])typedValues[column.ColumnIndex];
        }

        public float[] GetFloat32Array(string fieldName)
        {
            TableColumnDefinition column = ValidateColumnType(fieldName, TableColumnType.Float32Array);
            return (float[])typedValues[column.ColumnIndex];
        }

        public string[] GetStringArray(string fieldName)
        {
            TableColumnDefinition column = ValidateColumnType(fieldName, TableColumnType.StringArray);
            return (string[])typedValues[column.ColumnIndex];
        }

        public object GetRawValueByColumnIndex(int columnIndex)
        {
            return typedValues[columnIndex];
        }

        private TableColumnDefinition ValidateColumnType(string fieldName, TableColumnType expectedType)
        {
            TableColumnDefinition column = schema.GetRequiredColumn(fieldName);
            if (column.ColumnType != expectedType)
            {
                throw new InvalidOperationException(
                    $"字段 \"{fieldName}\" 实际类型为 {column.ColumnType}，不能按 {expectedType} 读取。");
            }

            return column;
        }
    }
}
