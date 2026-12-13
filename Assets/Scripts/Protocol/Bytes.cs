using System;
using System.Collections.Generic;
using System.Text;

// 往 byte[] 里写数据
public class ByteWriter
{
    private readonly List<byte> list = new List<byte>();

    public void WriteInt(int v)
    {
        list.AddRange(BitConverter.GetBytes(v));
    }

    public void WriteFloat(float v)
    {
        list.AddRange(BitConverter.GetBytes(v));
    }

    public void WriteString(string s)
    {
        if (s == null) s = "";
        byte[] b = Encoding.UTF8.GetBytes(s);
        WriteInt(b.Length);         
        list.AddRange(b);
    }
    public void WriteUser_Characters(List<User_CharacterData> user_characters)
    {
        WriteInt(user_characters.Count);
        for (int i = 0; i < user_characters.Count; i++)
        {
            WriteUser_Character(user_characters[i]);
        }
    }

    private void WriteUser_Character(User_CharacterData data)
    {
        WriteString(data.CharacterName);
        WriteInt(data.CharacterLevel);
        WriteInt(data.CharacterShards);
    }

    public void WriteBattleRecords(List<BattleRecord> records)
    {
        if (records == null) records = new List<BattleRecord>();
        WriteInt(records.Count);
        for (int i = 0; i < records.Count; i++)
        {
            WriteString(records[i].time);
            WriteString(records[i].myCharacters);
            WriteString(records[i].enemyName);
            WriteString(records[i].enemyCharacters);
            WriteInt(records[i].win);
        }
    }

    public byte[] ToArray()
    {
        return list.ToArray();
    }
}

// 从 byte[] 里读数据
public class ByteReader
{
    private readonly byte[] data;
    private int pos;

    public ByteReader(byte[] data)
    {
        this.data = data;
        pos = 0;
    }

    public int ReadInt()
    {
        int v = BitConverter.ToInt32(data, pos);
        pos += 4;
        return v;
    }

    public float ReadFloat()
    {
        float v = BitConverter.ToSingle(data, pos);
        pos += 4;
        return v;
    }

    public string ReadString()
    {
        int len = ReadInt();
        string s = Encoding.UTF8.GetString(data, pos, len);
        pos += len;
        return s;
    }

    public List<User_CharacterData> ReadUser_Characters()
    {
        int count = ReadInt();
        List<User_CharacterData> user_characterdatas = new List<User_CharacterData>();
        for (int i = 0; i < count; i++)
        {
            user_characterdatas.Add(ReadUser_Character());
        }
        return user_characterdatas;

    }
    private User_CharacterData ReadUser_Character()
    {
        User_CharacterData data = new User_CharacterData();
        
        data.CharacterName = ReadString();
        data.CharacterLevel = ReadInt();
        data.CharacterShards = ReadInt();
        return data;
    }

        /// <summary>还剩几个字节（老服务端少发字段时用来兜底）</summary>
    public int Remaining { get { return data.Length - pos; } }

    public List<BattleRecord> ReadBattleRecords()
    {
        int count = ReadInt();
        List<BattleRecord> list = new List<BattleRecord>();
        for (int i = 0; i < count; i++)
        {
            BattleRecord d = new BattleRecord();
            d.time = ReadString();
            d.myCharacters = ReadString();
            d.enemyName = ReadString();
            d.enemyCharacters = ReadString();
            d.win = ReadInt();
            list.Add(d);
        }
        return list;
    }
}