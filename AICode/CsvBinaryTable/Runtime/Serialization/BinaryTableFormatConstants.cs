namespace PowerUtilities.AICode.CsvBinaryTable.Serialization
{
    /// <summary>
    /// 二进制数据表文件头与分隔符常量。
    /// </summary>
    public static class BinaryTableFormatConstants
    {
        // ASCII "FTDB"（FeiTu Data Binary），用于在反序列化时第一时间拦截损坏或非本格式文件。
        public const uint MagicHeader = 0x42445446;
        public const ushort FormatVersion = 1;
        public const char ArrayElementDelimiter = '|';
        public const string CommentLinePrefix = "#";
        public const int RequiredHeaderRowCount = 3;
    }
}
