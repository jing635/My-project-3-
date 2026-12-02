using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

public class BinaryDataMgr 
{
    private static BinaryDataMgr instance = new BinaryDataMgr();
    public static BinaryDataMgr Instance => instance;

    public Dictionary<string,object> tableDic = new Dictionary<string, object>();

    public static string DATA_BINARY_PATH = Application.streamingAssetsPath + "/Binary/";


    private BinaryDataMgr()
    {
        
    }

    public void InitData()
    {
        
    }
    /// <summary>
    /// 加载Excel表的2进制数据到内存
    /// </summary>
    /// <typeparam name="T">容器类名</typeparam>
    /// <typeparam name="K">数据结构类名</typeparam>
    public void LoadTable<T,K>()
    {
        //读取 excel表对应的2进制文件来进行解析
        using (FileStream fs = File.Open(DATA_BINARY_PATH + typeof(K).Name + "t",FileMode.Open,FileAccess.Read))
        {
            byte[] bytes = new byte[fs.Length];
            fs.Read(bytes,0,bytes.Length);
            fs.Close();

            int index = 0;
            //读取多少行数据
            int count = BitConverter.ToInt32(bytes, index);
            index += 4;

            //读取主键的名字
            int keyNameLength = BitConverter.ToInt32(bytes, index);
            index += 4;
            string keyName = Encoding.UTF8.GetString(bytes, index, keyNameLength);
            index += keyNameLength;

            //创建容器类对象
            Type containerType = typeof(T);
            object containerobj = Activator.CreateInstance(containerType);
            //数据结构类
            Type classType = typeof(K);
            FieldInfo[] infos = classType.GetFields();

            //读取每一行的信息
            for(int i = 0; i < count; i++)
            {
                object dataObj = Activator.CreateInstance(classType);
                
                foreach(FieldInfo info in infos)
                {
                    if (info.FieldType == typeof(int))
                    {
                        info.SetValue(dataObj,BitConverter.ToInt32(bytes,index));
                        index += 4;
                    }
                    else if (info.FieldType == typeof(float))
                    {
                        info.SetValue(dataObj,BitConverter.ToSingle(bytes,index));
                        index += 4;
                    }
                    else if (info.FieldType == typeof(float))
                    {
                        info.SetValue(dataObj,BitConverter.ToBoolean(bytes,index));
                        index += 1;
                    }
                    else if (info.FieldType == typeof(string))
                    {
                        int len = BitConverter.ToInt32(bytes, index);
                        index += 4;
                        info.SetValue(dataObj,Encoding.UTF8.GetString(bytes, index,len));
                        index += len;
                    }
                }

                object dicObject = containerType.GetField("dataDic").GetValue(containerobj);
                MethodInfo mInfo = dicObject.GetType().GetMethod("Add");
                object keyValue = classType.GetField(keyName).GetValue(dataObj);
                mInfo.Invoke(dicObject, new object[] { keyName,dataObj });

            }

            tableDic.Add(typeof(T).Name,containerobj);

            fs.Close();
        }
    }

    /// <summary>
    /// 得到一张表地信息
    /// </summary>
    /// <typeparam name="T">容器类名</typeparam>
    public T GetTable<T>() where T:class
    {
        string tableName = typeof(T).Name;
        if(tableDic.ContainsKey(tableName))
            return tableDic[tableName] as T;
        return null;

    }
}
