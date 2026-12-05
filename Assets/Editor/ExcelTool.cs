using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using Excel;
using GluonGui.Dialog;
using UnityEditor;
using UnityEngine;

public class ExcelTool 
{
    public static string EXCEL_PATH = Application.dataPath + "/ArtRes/Excel/";
    public static string DATA_CLASS_PATH = Application.dataPath + "/Scripts/ExcelData/DataClass/";
    public static string DATA_CONTAINER_PATH = Application.dataPath + "/Scripts/ExcelData/ContainerClass/";
    



    [MenuItem("GameTool/GenerateExcel")]
    private static void GenerateExcelInfo()
    {
        DirectoryInfo dInfo = Directory.CreateDirectory(EXCEL_PATH);
        FileInfo[] files = dInfo.GetFiles();

        DataTableCollection tableConllection;
        for(int i = 0; i < files.Length; i++)
        {
            if (files[i].Extension != ".xlsx" && files[i].Extension != ".xls")
                continue;


            using (FileStream fs = files[i].Open(FileMode.Open, FileAccess.Read))
            {
                IExcelDataReader excelReader = ExcelReaderFactory.CreateOpenXmlReader(fs);
                tableConllection = excelReader.AsDataSet().Tables;
                fs.Close();
            }

            foreach(DataTable table in tableConllection)
            {
                //生成数据结构类
                GenerateExcelDataClass(table);
                //生成容器类
                GenerateExcelContainer(table);
                //生成2进制数据
                GenerateExcelBinary(table);
            }
        }
        AssetDatabase.Refresh();

    }

    private static void GenerateExcelDataClass(DataTable table)
    {
        DataRow rowName = GetVariableNameRow(table);
        DataRow rowType = GetVariableTypeRow(table);

        if( !Directory.Exists(DATA_CLASS_PATH))
            Directory.CreateDirectory(DATA_CLASS_PATH);

        string str = "public class " + table.TableName + "\n{\n";

        for( int i = 0; i < table.Columns.Count; i++)
        {
            str += "    public " + rowType[i].ToString() + " " + rowName[i].ToString() + ";\n";
        }
        
        str += "}";

        File.WriteAllText(DATA_CLASS_PATH + table.TableName + ".cs" ,str);
    }

    private static void GenerateExcelContainer(DataTable table)
    {
        int keyIndex = GetKeyIndex(table);

        DataRow rowType = GetVariableTypeRow(table);
        if (!Directory.Exists(DATA_CONTAINER_PATH))
            Directory.CreateDirectory(DATA_CONTAINER_PATH);

        string str = "using System.Collections.Generic;\n";

        str += "public class " + table.TableName + "Container ； Container" + "\n{\n";
        str += "    public Dictionary<" + rowType[keyIndex].ToString() +"," + table.TableName + 
                "> dataDic = new Dictionary<" + rowType[keyIndex].ToString() +"," + table.TableName + ">();\n";
        str += "}";
        
        File.WriteAllText(DATA_CONTAINER_PATH + table.TableName + "Container.cs",str);
    }

    private static void GenerateExcelBinary(DataTable table)
    {
        if(!Directory.Exists(BinaryDataMgr.DATA_BINARY_PATH))
            Directory.CreateDirectory(BinaryDataMgr.DATA_BINARY_PATH);

        using (FileStream fs = new FileStream(BinaryDataMgr.DATA_BINARY_PATH + table.TableName + ".t",FileMode.OpenOrCreate,FileAccess.Write))
        {
            //先要存储我们需要写多少行，方便读取
            fs.Write(BitConverter.GetBytes(table.Rows.Count - 4),0,4);
            //存储主键的变量名
            string keyName = GetVariableNameRow(table)[GetKeyIndex(table)].ToString();
            byte[] bytes = Encoding.UTF8.GetBytes(keyName);
            //存储字符串字节数组的长度
            fs.Write(BitConverter.GetBytes(bytes.Length),0,4);
            //存储字符串数组
            fs.Write(bytes,0,bytes.Length);

            DataRow row;
            DataRow rowType = GetVariableTypeRow(table);
            for(int i = 4; i < table.Rows.Count; i++)
            {
                row = table.Rows[i];
                for(int j = 0; j < table.Columns.Count; j++)
                {
                    switch(rowType[j].ToString())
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
                            fs.Write(BitConverter.GetBytes(bytes.Length), 0 , 4);
                            fs.Write(bytes, 0 ,bytes.Length);
                            break;
                    }

                }
            }
            fs.Close();
        }
    }

    private static DataRow GetVariableNameRow(DataTable table)
    {
        return table.Rows[0];
    }

    private static DataRow GetVariableTypeRow(DataTable table)
    {
        return table.Rows[1];
    }

    private static int GetKeyIndex(DataTable table)
    {
        DataRow row = table.Rows[3];
        for(int i = 0; i < table.Columns.Count; i++)
        {
            if(row[i].ToString() == "key")
            {
                return i;
            }
        }
        return 0;
    }
}
 