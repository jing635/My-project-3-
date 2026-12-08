using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using Excel;
using UnityEditor;
using UnityEngine;

public class ExcelTool
{
    public static string EXCEL_PATH = Application.dataPath + "/ArtRes/Excel/";
    public static string DATA_CLASS_PATH = Application.dataPath + "/Scripts/ExcelData/DataClass/";
    public static string DATA_CONTAINER_PATH = Application.dataPath + "/Scripts/ExcelData/ContainerClass/";

    // 每次编译成功都会打印一次。
    // 保存这个文件后 Console 里看不到这句 = Unity 根本没编译你这份文件（不是同一份工程 / Auto Refresh 关了 / 有编译错误）
    [InitializeOnLoadMethod]
    private static void Version()
    {
        Debug.Log("[ExcelTool] 已编译 v3，工程路径：" + Application.dataPath);
    }

    [MenuItem("GameTool/GenerateExcel_v3")]
    private static void GenerateExcelInfo()
    {
        Debug.Log("[ExcelTool] 开始生成，读表目录：" + EXCEL_PATH);

        DirectoryInfo dInfo = Directory.CreateDirectory(EXCEL_PATH);
        FileInfo[] files = dInfo.GetFiles();
        Debug.Log("[ExcelTool] 目录下共 " + files.Length + " 个文件");

        int ok = 0;

        for (int i = 0; i < files.Length; i++)
        {
            if (files[i].Extension != ".xlsx" && files[i].Extension != ".xls")
                continue;

            try
            {
                DataTableCollection tables;

                using (FileStream fs = files[i].Open(FileMode.Open, FileAccess.Read))
                {
                    IExcelDataReader excelReader = ExcelReaderFactory.CreateOpenXmlReader(fs);
                    tables = excelReader.AsDataSet().Tables;
                }

                foreach (DataTable table in tables)
                {
                    GenerateExcelDataClass(table);
                    GenerateExcelContainer(table);
                    GenerateExcelBinary(table);

                    Debug.Log("[ExcelTool] 生成成功：" + table.TableName
                        + "，数据行 " + (table.Rows.Count - 4)
                        + "，列数 " + table.Columns.Count);
                    ok++;
                }
            }
            catch (Exception e)
            {
                // 最常见：xlsx 还被 Excel 打开着，文件被占用
                Debug.LogError("[ExcelTool] 处理失败：" + files[i].Name + "\n" + e);
            }
        }

        AssetDatabase.Refresh();
        Debug.Log("[ExcelTool] 全部完成，共生成 " + ok + " 张表");
    }

    private static void GenerateExcelDataClass(DataTable table)
    {
        DataRow rowName = GetVariableNameRow(table);
        DataRow rowType = GetVariableTypeRow(table);

        if (!Directory.Exists(DATA_CLASS_PATH))
            Directory.CreateDirectory(DATA_CLASS_PATH);

        string str = "public class " + table.TableName + "\n{\n";

        for (int i = 0; i < table.Columns.Count; i++)
        {
            str += "    public " + rowType[i].ToString() + " " + rowName[i].ToString() + ";\n";
        }

        str += "}";

        File.WriteAllText(DATA_CLASS_PATH + table.TableName + ".cs", str);
    }

    private static void GenerateExcelContainer(DataTable table)
    {
        int keyIndex = GetKeyIndex(table);
        DataRow rowType = GetVariableTypeRow(table);

        if (!Directory.Exists(DATA_CONTAINER_PATH))
            Directory.CreateDirectory(DATA_CONTAINER_PATH);

        string str = "using System.Collections.Generic;\n";
        str += "public class " + table.TableName + "Container" + "\n{\n";
        str += "    public Dictionary<" + rowType[keyIndex].ToString() + "," + table.TableName +
                "> dataDic = new Dictionary<" + rowType[keyIndex].ToString() + "," + table.TableName + ">();\n";
        str += "}";

        File.WriteAllText(DATA_CONTAINER_PATH + table.TableName + "Container.cs", str);

        Debug.Log("[ExcelTool] 容器：" + table.TableName + "Container.cs（主键类型 " + rowType[keyIndex] + "）");
    }

    private static void GenerateExcelBinary(DataTable table)
    {
        if (!Directory.Exists(BinaryDataMgr.DATA_BINARY_PATH))
            Directory.CreateDirectory(BinaryDataMgr.DATA_BINARY_PATH);

        string path = BinaryDataMgr.DATA_BINARY_PATH + table.TableName + ".t";

        // FileMode.Create：存在就清空重写，避免新内容比旧内容短时尾部残留旧字节
        using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        {
            fs.Write(BitConverter.GetBytes(table.Rows.Count - 4), 0, 4);

            string keyName = GetVariableNameRow(table)[GetKeyIndex(table)].ToString();
            byte[] bytes = Encoding.UTF8.GetBytes(keyName);
            fs.Write(BitConverter.GetBytes(bytes.Length), 0, 4);
            fs.Write(bytes, 0, bytes.Length);

            DataRow row;
            DataRow rowType = GetVariableTypeRow(table);

            for (int i = 4; i < table.Rows.Count; i++)
            {
                row = table.Rows[i];
                for (int j = 0; j < table.Columns.Count; j++)
                {
                    switch (rowType[j].ToString())
                    {
                        case "int":
                            fs.Write(BitConverter.GetBytes(int.Parse(row[j].ToString())), 0, 4);
                            break;
                        case "bool":
                            fs.Write(BitConverter.GetBytes(bool.Parse(row[j].ToString())), 0, 1);
                            break;
                        case "float":
                            fs.Write(BitConverter.GetBytes(float.Parse(row[j].ToString())), 0, 4);
                            break;
                        case "string":
                            bytes = Encoding.UTF8.GetBytes(row[j].ToString());
                            fs.Write(BitConverter.GetBytes(bytes.Length), 0, 4);
                            fs.Write(bytes, 0, bytes.Length);
                            break;
                    }
                }
            }
        }

        Debug.Log("[ExcelTool] 二进制：" + table.TableName + ".t = " + new FileInfo(path).Length + " 字节");
    }

    private static DataRow GetVariableNameRow(DataTable table) { return table.Rows[0]; }
    private static DataRow GetVariableTypeRow(DataTable table) { return table.Rows[1]; }

    private static int GetKeyIndex(DataTable table)
    {
        DataRow row = table.Rows[3];
        for (int i = 0; i < table.Columns.Count; i++)
        {
            if (row[i].ToString() == "key") return i;
        }
        return 0;
    }
}