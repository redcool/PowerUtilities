using System;
using System.Collections.Generic;
using PowerUtilities.AICode.CsvBinaryTable.Schema;

namespace PowerUtilities.AICode.CsvBinaryTable.Table
{
    /// <summary>
    /// 运行时内存只读二进制数据表。
    /// 自动基于第 0 列构建主键索引（支持 int 或 string 主键），提供 O(1) 快速查询。
    /// </summary>
    public sealed class BinaryDataTable
    {
        private readonly BinaryDataRow[] rows;
        private readonly Dictionary<int, BinaryDataRow> intPrimaryKeyIndex;
        private readonly Dictionary<string, BinaryDataRow> stringPrimaryKeyIndex;

        public BinaryTableSchema Schema { get; }
        public IReadOnlyList<BinaryDataRow> Rows => rows;
        public int RowCount => rows.Length;

        public BinaryDataTable(BinaryTableSchema schema, BinaryDataRow[] rows)
        {
            Schema = schema ?? throw new ArgumentNullException(nameof(schema));
            this.rows = rows ?? throw new ArgumentNullException(nameof(rows));

            TableColumnDefinition primaryKeyColumn = schema.Columns[0];
            if (primaryKeyColumn.ColumnType == TableColumnType.Int32)
            {
                intPrimaryKeyIndex = new Dictionary<int, BinaryDataRow>(rows.Length);
                for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
                {
                    int primaryKey = (int)rows[rowIndex].GetRawValueByColumnIndex(0);
                    if (intPrimaryKeyIndex.ContainsKey(primaryKey))
                    {
                        throw new FormatException($"数据表主键列存在重复整数 ID：{primaryKey}。");
                    }

                    intPrimaryKeyIndex.Add(primaryKey, rows[rowIndex]);
                }
            }
            else if (primaryKeyColumn.ColumnType == TableColumnType.String)
            {
                stringPrimaryKeyIndex = new Dictionary<string, BinaryDataRow>(rows.Length, StringComparer.Ordinal);
                for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
                {
                    string primaryKey = (string)rows[rowIndex].GetRawValueByColumnIndex(0);
                    if (stringPrimaryKeyIndex.ContainsKey(primaryKey))
                    {
                        throw new FormatException($"数据表主键列存在重复字符串键：\"{primaryKey}\"。");
                    }

                    stringPrimaryKeyIndex.Add(primaryKey, rows[rowIndex]);
                }
            }
        }

        public bool TryGetRowById(int primaryKeyId, out BinaryDataRow row)
        {
            if (intPrimaryKeyIndex == null)
            {
                row = null;
                return false;
            }

            return intPrimaryKeyIndex.TryGetValue(primaryKeyId, out row);
        }

        public bool TryGetRowByKey(string primaryKey, out BinaryDataRow row)
        {
            if (stringPrimaryKeyIndex == null || primaryKey == null)
            {
                row = null;
                return false;
            }

            return stringPrimaryKeyIndex.TryGetValue(primaryKey, out row);
        }
    }
}
