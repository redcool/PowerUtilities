using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PowerUtilities.AICode.CsvBinaryTable.Editor
{
    /// <summary>
    /// CSV → 二进制数据表批量转换编辑器窗口。
    /// 支持一键把目录内全部 .csv 编译为 Unity 可作为 TextAsset 读取的 .bytes 文件，
    /// 并提供生成 UTF-8 with BOM 示例表按钮（避免 Windows Excel 打开中文乱码）。
    /// </summary>
    public sealed class CsvBinaryTableConverterWindow : EditorWindow
    {
        private const string MenuPath = "PowerUtilities/AICode/CSV Binary Table Converter";

        private string sourceCsvFolder = "Assets/FeiTuGameWorld/DataTables/Csv";
        private string outputBinaryFolder = "Assets/FeiTuGameWorld/DataTables/Binary";

        [MenuItem(MenuPath)]
        public static void OpenWindow()
        {
            CsvBinaryTableConverterWindow window = GetWindow<CsvBinaryTableConverterWindow>("CSV 二进制转表器");
            window.minSize = new Vector2(460f, 230f);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("CSV（Excel）→ 二进制数据表转换器", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "CSV 三行表头约定：第1行中文注释，第2行英文字段名（第1列为主键），第3行类型（int / float / string / bool / int[] / float[] / string[]）。",
                MessageType.Info);

            EditorGUILayout.Space(8f);
            sourceCsvFolder = EditorGUILayout.TextField("源 CSV 目录", sourceCsvFolder);
            outputBinaryFolder = EditorGUILayout.TextField("输出 .bytes 目录", outputBinaryFolder);

            EditorGUILayout.Space(12f);

            if (GUILayout.Button("一键转换目录内全部 CSV → .bytes", GUILayout.Height(34f)))
            {
                ConvertDirectoryBatch(sourceCsvFolder, outputBinaryFolder);
            }

            if (GUILayout.Button("生成 UTF-8 BOM 示例 CSV 模板", GUILayout.Height(28f)))
            {
                WriteSampleCsvTemplate(sourceCsvFolder);
            }
        }

        public static int ConvertDirectoryBatch(string csvDirectoryPath, string binaryDirectoryPath)
        {
            if (string.IsNullOrWhiteSpace(csvDirectoryPath) || !Directory.Exists(csvDirectoryPath))
            {
                Debug.LogWarning($"[CsvBinaryTable] 源 CSV 目录不存在：{csvDirectoryPath}");
                return 0;
            }

            string[] csvFilePaths = Directory.GetFiles(csvDirectoryPath, "*.csv", SearchOption.AllDirectories);
            int convertedCount = 0;

            for (int index = 0; index < csvFilePaths.Length; index++)
            {
                string sourceFilePath = csvFilePaths[index];
                string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(sourceFilePath);
                string outputFilePath = Path.Combine(binaryDirectoryPath, $"{fileNameWithoutExtension}.bytes");

                try
                {
                    CsvConversionSummary summary = CsvToBinaryConversionOrchestrator.ConvertCsvFileToBinaryFile(
                        sourceFilePath,
                        outputFilePath,
                        verifyRoundTrip: true);

                    convertedCount++;
                    Debug.Log(
                        $"[CsvBinaryTable] 转换成功：{summary.SourceCsvPath} -> {summary.OutputBinaryPath} " +
                        $"（{summary.ColumnCount} 列，{summary.RowCount} 行，{summary.BinaryByteLength} 字节）");
                }
                catch (Exception exception)
                {
                    Debug.LogError($"[CsvBinaryTable] 转换失败：{sourceFilePath}\n{exception.Message}");
                }
            }

            AssetDatabase.Refresh();
            return convertedCount;
        }

        private static void WriteSampleCsvTemplate(string targetCsvDirectory)
        {
            if (!Directory.Exists(targetCsvDirectory))
            {
                Directory.CreateDirectory(targetCsvDirectory);
            }

            string samplePath = Path.Combine(targetCsvDirectory, "SampleTable_Template.csv");
            string sampleContent =
                "编号,名称,最大生命,攻击前摇(秒),是否Boss,掉落物ID\r\n" +
                "id,displayName,maxHealth,attackWindupSeconds,isBoss,dropItemIds\r\n" +
                "int,string,int,float,bool,int[]\r\n" +
                "1001,天启初级抹杀者,60,0.65,false,101|102\r\n";

            // 使用 UTF-8 with BOM 写入，确保 Windows Excel 双击打开中文零乱码。
            File.WriteAllText(samplePath, sampleContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            AssetDatabase.Refresh();
            Debug.Log($"[CsvBinaryTable] 已生成 Excel 友好示例表：{samplePath}");
        }
    }
}
