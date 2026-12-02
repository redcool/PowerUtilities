using System;
using System.Collections.Generic;

namespace PowerUtilities.AICode.CsvBinaryTable.Schema
{
    /// <summary>
    /// 单个数据列的元数据定义。
    /// </summary>
    public sealed class TableColumnDefinition
    {
        public int ColumnIndex { get; }
        public string FieldName { get; }
        public string DisplayComment { get; }
        public TableColumnType ColumnType { get; }

        public TableColumnDefinition(
            int columnIndex,
            string fieldName,
            string displayComment,
            TableColumnType columnType)
        {
            if (string.IsNullOrWhiteSpace(fieldName))
            {
                throw new ArgumentException($"第 {columnIndex + 1} 列字段名不能为空。", nameof(fieldName));
            }

            ColumnIndex = columnIndex;
            FieldName = fieldName.Trim();
            DisplayComment = displayComment ?? string.Empty;
            ColumnType = columnType;
        }
    }

    /// <summary>
    /// 数据表结构定义（Schema），提供 O(1) 字段名到列索引的快速映射。
    /// </summary>
    public sealed class BinaryTableSchema
    {
        private readonly TableColumnDefinition[] columns;
        private readonly Dictionary<string, TableColumnDefinition> fieldNameLookup;

        public IReadOnlyList<TableColumnDefinition> Columns => columns;
        public int ColumnCount => columns.Length;

        public BinaryTableSchema(TableColumnDefinition[] columnDefinitions)
        {
            if (columnDefinitions == null || columnDefinitions.Length == 0)
            {
                throw new ArgumentException("数据表至少需要包含 1 列定义。", nameof(columnDefinitions));
            }

            columns = columnDefinitions;
            fieldNameLookup = new Dictionary<string, TableColumnDefinition>(
                columnDefinitions.Length,
                StringComparer.Ordinal);

            for (int index = 0; index < columnDefinitions.Length; index++)
            {
                TableColumnDefinition column = columnDefinitions[index];
                if (fieldNameLookup.ContainsKey(column.FieldName))
                {
                    throw new FormatException($"数据表存在重复字段名：\"{column.FieldName}\"。");
                }

                fieldNameLookup.Add(column.FieldName, column);
            }
        }

        public bool TryGetColumn(string fieldName, out TableColumnDefinition columnDefinition)
        {
            return fieldNameLookup.TryGetValue(fieldName, out columnDefinition);
        }

        public TableColumnDefinition GetRequiredColumn(string fieldName)
        {
            if (!fieldNameLookup.TryGetValue(fieldName, out TableColumnDefinition columnDefinition))
            {
                throw new KeyNotFoundException($"数据表中不存在字段：\"{fieldName}\"。");
            }

            return columnDefinition;
        }
    }
}
