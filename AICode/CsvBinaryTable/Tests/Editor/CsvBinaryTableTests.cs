using System;
using System.IO;
using NUnit.Framework;
using PowerUtilities.AICode.CsvBinaryTable.Serialization;
using PowerUtilities.AICode.CsvBinaryTable.Table;

namespace PowerUtilities.AICode.CsvBinaryTable.Tests
{
    public sealed class CsvBinaryTableTests
    {
        [Test]
        public void RoundTrip_SupportsUtf8BomChineseQuotedCommasAndAllSevenTypes()
        {
            string excelStyleCsv =
                "\uFEFF编号,名称,生命,前摇秒数,是否Boss,掉落列表,倍率数组,标签列表\r\n" +
                "id,enemyName,maxHealth,windupSeconds,isBoss,dropIds,damageMultipliers,tags\r\n" +
                "int,string,int,float,bool,int[],float[],string[]\r\n" +
                "# 这是一行策划注释，转换时自动跳过\r\n" +
                "1001,\"天启抹杀者, MK-1 \"\"猎手\"\"\",60,0.65,false,101|102,1.0|1.5,机械|近战\r\n" +
                "2001,白河精英巡逻机,180,0.8,true,201|202|203,1.25|2.0,机械|精英|Boss\r\n";

            byte[] binaryBytes = CsvToBinaryConversionOrchestrator.ConvertCsvTextToBinaryBytes(
                excelStyleCsv,
                verifyRoundTrip: true);

            BinaryDataTable table = BinaryTableDeserializer.Deserialize(binaryBytes);

            Assert.AreEqual(2, table.RowCount);
            Assert.AreEqual(8, table.Schema.ColumnCount);

            Assert.IsTrue(table.TryGetRowById(1001, out BinaryDataRow hunterRow));
            Assert.AreEqual("天启抹杀者, MK-1 \"猎手\"", hunterRow.GetString("enemyName"));
            Assert.AreEqual(60, hunterRow.GetInt32("maxHealth"));
            Assert.AreEqual(0.65f, hunterRow.GetFloat32("windupSeconds"), 1e-4f);
            Assert.IsFalse(hunterRow.GetBoolean("isBoss"));
            CollectionAssert.AreEqual(new[] { 101, 102 }, hunterRow.GetInt32Array("dropIds"));
            CollectionAssert.AreEqual(new[] { 1.0f, 1.5f }, hunterRow.GetFloat32Array("damageMultipliers"));
            CollectionAssert.AreEqual(new[] { "机械", "近战" }, hunterRow.GetStringArray("tags"));

            Assert.IsTrue(table.TryGetRowById(2001, out BinaryDataRow bossRow));
            Assert.IsTrue(bossRow.GetBoolean("isBoss"));
            Assert.AreEqual(180, bossRow.GetInt32("maxHealth"));
        }

        [Test]
        public void Serialize_ThrowsFormatExceptionOnDuplicatePrimaryKey()
        {
            string duplicateKeyCsv =
                "编号,名称\n" +
                "id,name\n" +
                "int,string\n" +
                "1001,甲\n" +
                "1001,乙\n";

            Assert.Throws<FormatException>(() =>
                CsvToBinaryConversionOrchestrator.ConvertCsvTextToBinaryBytes(duplicateKeyCsv, verifyRoundTrip: true));
        }

        [Test]
        public void Serialize_ThrowsFormatExceptionOnInvalidNumericCell()
        {
            string badNumberCsv =
                "编号,生命\n" +
                "id,maxHealth\n" +
                "int,int\n" +
                "1001,不是数字\n";

            Assert.Throws<FormatException>(() =>
                CsvToBinaryConversionOrchestrator.ConvertCsvTextToBinaryBytes(badNumberCsv, verifyRoundTrip: true));
        }

        [Test]
        public void Deserialize_ThrowsInvalidDataExceptionOnCorruptMagicHeader()
        {
            byte[] corruptBytes = new byte[16];
            Assert.Throws<InvalidDataException>(() => BinaryTableDeserializer.Deserialize(corruptBytes));
        }

        [Test]
        public void FileConversion_WritesBinaryFileAndDeserializesCleanly()
        {
            string tempDirectory = Path.Combine(Path.GetTempPath(), $"CsvBinaryTableTest_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDirectory);

            try
            {
                string csvPath = Path.Combine(tempDirectory, "DeathRules.csv");
                string bytesPath = Path.Combine(tempDirectory, "DeathRules.bytes");

                File.WriteAllText(
                    csvPath,
                    "规则键,说明,消耗高熵合金,需要机甲\n" +
                    "ruleKey,description,alloyCost,requiresMech\n" +
                    "string,string,int,bool\n" +
                    "field_revive,野外机甲应急复活,50,true\n" +
                    "return_base,野外昏迷运回基地,0,false\n");

                CsvConversionSummary summary = CsvToBinaryConversionOrchestrator.ConvertCsvFileToBinaryFile(
                    csvPath,
                    bytesPath,
                    verifyRoundTrip: true);

                Assert.AreEqual(2, summary.RowCount);
                Assert.IsTrue(File.Exists(bytesPath));

                BinaryDataTable loadedTable = BinaryTableDeserializer.Deserialize(File.ReadAllBytes(bytesPath));
                Assert.IsTrue(loadedTable.TryGetRowByKey("field_revive", out BinaryDataRow reviveRow));
                Assert.AreEqual(50, reviveRow.GetInt32("alloyCost"));
                Assert.IsTrue(reviveRow.GetBoolean("requiresMech"));
            }
            finally
            {
                if (Directory.Exists(tempDirectory))
                {
                    Directory.Delete(tempDirectory, recursive: true);
                }
            }
        }
    }
}
