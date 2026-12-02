using System;
using System.IO;
using System.Text;
using PowerUtilities.AICode.CsvBinaryTable.Schema;
using PowerUtilities.AICode.CsvBinaryTable.Table;
using UnityEngine;

namespace PowerUtilities.AICode.CsvBinaryTable.Serialization
{
    /// <summary>
    /// 将二进制字节流（或 Unity TextAsset）反序列化为运行时只读 BinaryDataTable。
    /// 校验魔数与格式版本号，遇到损坏文件立即抛出明确异常，绝不静默返回脏数据。
    /// </summary>
    public static class BinaryTableDeserializer
    {
        public static BinaryDataTable DeserializeFromTextAsset(TextAsset binaryTextAsset)
        {
            if (binaryTextAsset == null)
            {
                throw new ArgumentNullException(nameof(binaryTextAsset));
            }

            return Deserialize(binaryTextAsset.bytes);
        }

        public static BinaryDataTable Deserialize(byte[] binaryBytes)
        {
            if (binaryBytes == null || binaryBytes.Length < 10)
            {
                throw new InvalidDataException("二进制数据表内容为空或长度不足有效文件头。");
            }

            using (MemoryStream memoryStream = new MemoryStream(binaryBytes, writable: false))
            using (BinaryReader reader = new BinaryReader(memoryStream, Encoding.UTF8, leaveOpen: false))
            {
                uint magicHeader = reader.ReadUInt32();
                if (magicHeader != BinaryTableFormatConstants.MagicHeader)
                {
                    throw new InvalidDataException(
                        $"二进制数据表魔数校验失败：期望 0x{BinaryTableFormatConstants.MagicHeader:X8}，实际 0x{magicHeader:X8}。");
                }

                ushort formatVersion = reader.ReadUInt16();
                if (formatVersion != BinaryTableFormatConstants.FormatVersion)
                {
                    throw new NotSupportedException(
                        $"不支持的二进制数据表格式版本：{formatVersion}（当前支持版本：{BinaryTableFormatConstants.FormatVersion}）。");
                }

                int columnCount = reader.ReadInt32();
                if (columnCount <= 0)
                {
                    throw new InvalidDataException($"二进制数据表列数非法：{columnCount}。");
                }

                TableColumnDefinition[] columns = new TableColumnDefinition[columnCount];
                for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
                {
                    string fieldName = reader.ReadString();
                    TableColumnType columnType = (TableColumnType)reader.ReadByte();
                    columns[columnIndex] = new TableColumnDefinition(columnIndex, fieldName, string.Empty, columnType);
                }

                BinaryTableSchema schema = new BinaryTableSchema(columns);
                int rowCount = reader.ReadInt32();
                if (rowCount < 0)
                {
                    throw new InvalidDataException($"二进制数据表行数非法：{rowCount}。");
                }

                BinaryDataRow[] rows = new BinaryDataRow[rowCount];
                for (int rowIndex = 0; rowIndex < rowCount; rowIndex++)
                {
                    object[] typedValues = new object[columnCount];
                    for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
                    {
                        typedValues[columnIndex] = ReadTypedCell(reader, columns[columnIndex].ColumnType);
                    }

                    rows[rowIndex] = new BinaryDataRow(rowIndex, schema, typedValues);
                }

                return new BinaryDataTable(schema, rows);
            }
        }

        private static object ReadTypedCell(BinaryReader reader, TableColumnType columnType)
        {
            switch (columnType)
            {
                case TableColumnType.Int32:
                    return reader.ReadInt32();

                case TableColumnType.Float32:
                    return reader.ReadSingle();

                case TableColumnType.String:
                    return reader.ReadString();

                case TableColumnType.Boolean:
                    return reader.ReadBoolean();

                case TableColumnType.Int32Array:
                    int intLength = reader.ReadInt32();
                    int[] intArray = new int[intLength];
                    for (int index = 0; index < intLength; index++)
                    {
                        intArray[index] = reader.ReadInt32();
                    }

                    return intArray;

                case TableColumnType.Float32Array:
                    int floatLength = reader.ReadInt32();
                    float[] floatArray = new float[floatLength];
                    for (int index = 0; index < floatLength; index++)
                    {
                        floatArray[index] = reader.ReadSingle();
                    }

                    return floatArray;

                case TableColumnType.StringArray:
                    int stringLength = reader.ReadInt32();
                    string[] stringArray = new string[stringLength];
                    for (int index = 0; index < stringLength; index++)
                    {
                        stringArray[index] = reader.ReadString();
                    }

                    return stringArray;

                default:
                    throw new InvalidDataException($"未知的二进制列类型标记：{(byte)columnType}");
            }
        }
    }
}
