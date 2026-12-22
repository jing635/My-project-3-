// ============ 消息号 ============

using System.Collections.Generic;

public static class MsgId
{
    public const int LoginReq = 101;   // 客户端 → 服务端：登录
    public const int LoginRes = 102;   // 服务端 → 客户端：登录结果
    public const int RegisterReq = 103;   // 客户端 → 服务端：注册
    public const int RegisterRes = 104;   // 服务端 → 客户端：注册结果
    public const int KickNotify = 105;   // 服务端 → 客户端：你被顶号了
    public const int SaveSettingReq = 201;   // 客户端 → 服务端：保存设置
    public const int SaveSettingRes = 202;   // 服务端 → 客户端：保存结果
    public const int MatchReq = 210;              // 客户端 → 大厅：开始匹配
    public const int MatchRes = 211;              // 大厅 → 客户端：匹配状态
    public const int MatchCancelReq = 212;        // 客户端 → 大厅：取消匹配
    public const int JoinBattleReq = 301;         // 客户端 → 战斗服：进房间
    public const int JoinBattleRes = 302;         // 战斗服 → 客户端：进房结果
    public const int BattleStartNotify = 303;     // 战斗服 → 客户端：开局
    public const int EnemyLeftNotify = 304;       // 战斗服 → 客户端：对手跑了
    public const int ChooseCharacterReq = 305;    // 客户端 → 战斗服：选择角色
    public const int ChooseCharacterRes = 306;    // 战斗服 → 客户端：选择角色结果
    public const int BattleResultReq = 307;       // 客户端 → 大厅：上报战斗结果
    public const int BattleResultRes = 308;       // 大厅 → 客户端：记录结果
    public const int FrameInputReq = 311;      // 客户端 → 战斗服：我第 N 帧的输入
    public const int FrameDataNotify = 312;    // 战斗服 → 客户端：第 N 帧所有人的输入
    public const int LoadingProgressReq = 313;   // 客户端 → 战斗服：我加载到几了
    public const int LoadingProgressRes = 314;   // 战斗服 → 双方：两边各到几了
    public const int RoundStartReq = 315;      // 客户端 → 战斗服：我这边加载完了
    public const int RoundStartNotify = 316;   // 战斗服 → 双方：本轮统一从第 N 帧开始

}
public static class MatchCode
{
    public const int Queued = 0;       // 正在匹配
    public const int Succeed = 1;      //匹配成功
    public const int Cancelled = 2;    // 已取消
    public const int Fail = 3;         // 失败
}

// ============ 结果码 ============
public static class Code
{
    public const int Ok = 0;   // 成功
    public const int UserNotFound = 1;   // 用户不存在
    public const int WrongPassword = 2;   // 密码错误
    public const int UserExists = 3;   // 用户名已被占用
}

// ============ 消息基类 ============
public abstract class BaseMsg
{
    public abstract int Id();
    public abstract byte[] Write();
    public abstract void Read(byte[] body);
}

// ============ 登录 ============
public class LoginReq : BaseMsg
{
    public string username = "";
    public string password = "";

    public override int Id() { return MsgId.LoginReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteString(username);
        w.WriteString(password);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        username = r.ReadString();
        password = r.ReadString();
    }
}

public class LoginRes : BaseMsg
{
    public int code;
    public int userId;
    public string message = "";
    public bool isPlayMusic;
    public bool isPlaySound;
    public float music;
    public float sound;
    public List<User_CharacterData> user_CharacterData = new List<User_CharacterData>();
    public List<BattleRecord> records = new List<BattleRecord>();

    public override int Id() { return MsgId.LoginRes; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(code);
        w.WriteInt(userId);
        w.WriteString(message);
        w.WriteInt(isPlayMusic ? 1 : 0);
        w.WriteInt(isPlaySound ? 1 : 0);
        w.WriteFloat(music);
        w.WriteFloat(sound);
        w.WriteUser_Characters(user_CharacterData);
        w.WriteBattleRecords(records);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        code = r.ReadInt();
        userId = r.ReadInt();
        message = r.ReadString();
        isPlayMusic = r.ReadInt() == 1;
        isPlaySound = r.ReadInt() == 1;
        music = r.ReadFloat();
        sound = r.ReadFloat();
        user_CharacterData = r.ReadUser_Characters();
        records = r.Remaining >= 4 ? r.ReadBattleRecords() : new List<BattleRecord>();
    }
}

// ============ 注册 ============
public class RegisterReq : BaseMsg
{
    public string username = "";
    public string password = "";

    public override int Id() { return MsgId.RegisterReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteString(username);
        w.WriteString(password);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        username = r.ReadString();
        password = r.ReadString();
    }
}

public class RegisterRes : BaseMsg
{
    public int code;
    public string message = "";

    public override int Id() { return MsgId.RegisterRes; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(code);
        w.WriteString(message);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        code = r.ReadInt();
        message = r.ReadString();
    }
}

// ============ 顶号通知 ============
public class KickNotify : BaseMsg
{
    public string reason = "";

    public override int Id() { return MsgId.KickNotify; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteString(reason);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        reason = r.ReadString();
    }
}

// ============ 保存设置 ============
public class SaveSettingReq : BaseMsg
{
    public bool isPlayMusic;
    public bool isPlaySound;
    public float music;
    public float sound;

    public override int Id() { return MsgId.SaveSettingReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(isPlayMusic ? 1 : 0);
        w.WriteInt(isPlaySound ? 1 : 0);
        w.WriteFloat(music);
        w.WriteFloat(sound);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        isPlayMusic = r.ReadInt() != 0;
        isPlaySound = r.ReadInt() != 0;
        music = r.ReadFloat();
        sound = r.ReadFloat();
    }
}

public class SaveSettingRes : BaseMsg
{
    public int code;

    public override int Id() { return MsgId.SaveSettingRes; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(code);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        code = new ByteReader(body).ReadInt();
    }
}

// ============ 角色数据（协议层，客户端和服务端共用） ============
[System.Serializable]
public class CharacterData
{
    public int CharacterId;
    public string CharacterName = "";
    public string CharacterImage = "";
    public int CharacterLevel = 0;
    public int CharacterShards = 0;
    public int CharacterShardsCount;
    public string Skill1 = "";
    public string Skill2 = "";
    public string Skill3 = "";
}

public class User_CharacterData
{
    public string CharacterName = "";
    public int CharacterLevel = 0;
    public int CharacterShards = 0;
}

// ============ 匹配 ============
public class MatchReq : BaseMsg
{
    public override int Id() { return MsgId.MatchReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
       
    }
}

public class MatchRes : BaseMsg
{
    public int code;
    public string message = "";
    public string ip = "";
    public int port;
    public int roomId;
    /// <summary>我在哪一边：0 = 左（先进入匹配的那个），1 = 右。整局都不会变。</summary>
    public int playerIndex;
    public string enemyName = "";

    public override int Id() { return MsgId.MatchRes; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(code);
        w.WriteString(message);
        w.WriteString(ip);
        w.WriteInt(port);
        w.WriteInt(roomId);
        w.WriteInt(playerIndex);
        w.WriteString(enemyName);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        code = r.ReadInt();
        message = r.ReadString();
        ip = r.ReadString();
        port = r.ReadInt();
        roomId = r.ReadInt();
        playerIndex = r.ReadInt();
        enemyName = r.ReadString();
    }
}

public class MatchCancelReq : BaseMsg
{
    public override int Id() { return MsgId.MatchCancelReq; }
    public override byte[] Write() { return new ByteWriter().ToArray(); }
    public override void Read(byte[] body) { }
}


// ============ 战斗服 ============
public class ChooseCharacterReq : BaseMsg
{
    public int userId;
    public int roomId;
    /// <summary>大厅匹配时下发的边：0 = 左，1 = 右。战斗服按它决定谁是左边。</summary>
    public int playerIndex;
    public string CharacterName1 = "";
    public string CharacterName2 = "";

    public override int Id() { return MsgId.ChooseCharacterReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(userId);
        w.WriteInt(roomId);
        w.WriteInt(playerIndex);
        w.WriteString(CharacterName1);
        w.WriteString(CharacterName2);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        userId = r.ReadInt();
        roomId = r.ReadInt();
        playerIndex = r.ReadInt();
        CharacterName1 = r.ReadString();
        CharacterName2 = r.ReadString();
    }
}

public class ChooseCharacterRes : BaseMsg
{
    public int roomId;
    public int randomSeed;
    public string CharacterName1 = "";
    public string CharacterName2 = "";
    public string CharacterName3 = "";
    public string CharacterName4 = "";

    public override int Id() { return MsgId.ChooseCharacterRes; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(roomId);
        w.WriteInt(randomSeed);
        w.WriteString(CharacterName1);
        w.WriteString(CharacterName2);
        w.WriteString(CharacterName3);
        w.WriteString(CharacterName4);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        roomId = r.ReadInt();
        randomSeed = r.ReadInt();
        CharacterName1 = r.ReadString();
        CharacterName2 = r.ReadString();
        CharacterName3 = r.ReadString();
        CharacterName4 = r.ReadString();
    }
}

public class JoinBattleReq : BaseMsg
{
    public int userId;
    public int roomId;
    public int characterId;

    public override int Id() { return MsgId.JoinBattleReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(userId);
        w.WriteInt(roomId);
        w.WriteInt(characterId);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        userId = r.ReadInt();
        roomId = r.ReadInt();
        characterId = r.ReadInt();
    }
}

public class JoinBattleRes : BaseMsg
{
    public int code;
    public string message = "";

    public override int Id() { return MsgId.JoinBattleRes; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(code);
        w.WriteString(message);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        code = r.ReadInt();
        message = r.ReadString();
    }
}

public class EnemyLeftNotify : BaseMsg
{
    public string reason = "";

    public override int Id() { return MsgId.EnemyLeftNotify; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteString(reason);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        reason = new ByteReader(body).ReadString();
    }
}

// ============ 战绩 ============
/// <summary>一条战绩，登录时随 LoginRes 下发，战绩面板直接摆</summary>
public class BattleRecord
{
    public string time = "";              // "2026-12-12 21:30"
    public string myCharacters = "";      // "shouju1,shouju2"
    public string enemyName = "";
    public string enemyCharacters = "";
    public int win;                       // 1 赢 0 输
}

// ============ 战斗结果 ============
public class BattleResultReq : BaseMsg
{
    public string battleId = "";          // roomId_seed，服务器用它去重
    public string myName = "";
    public string myCharacter1 = "";
    public string myCharacter2 = "";
    public string enemyName = "";
    public string enemyCharacter1 = "";
    public string enemyCharacter2 = "";
    public int win;                       // 1 赢 0 输

    public override int Id() { return MsgId.BattleResultReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteString(battleId);
        w.WriteString(myName);
        w.WriteString(myCharacter1);
        w.WriteString(myCharacter2);
        w.WriteString(enemyName);
        w.WriteString(enemyCharacter1);
        w.WriteString(enemyCharacter2);
        w.WriteInt(win);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        battleId = r.ReadString();
        myName = r.ReadString();
        myCharacter1 = r.ReadString();
        myCharacter2 = r.ReadString();
        enemyName = r.ReadString();
        enemyCharacter1 = r.ReadString();
        enemyCharacter2 = r.ReadString();
        win = r.ReadInt();
    }
}

public class BattleResultRes : BaseMsg
{
    public int code;
    public string message = "";
     public List<BattleRecord> records = new List<BattleRecord>();

    public override int Id() { return MsgId.BattleResultRes; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(code);
        w.WriteString(message);
        w.WriteBattleRecords(records);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        code = r.ReadInt();
        message = r.ReadString();
        records = r.Remaining >= 4 ? r.ReadBattleRecords() : new List<BattleRecord>();
    }
}

// ============ 帧同步 ============
/// <summary>一个玩家在一帧里的输入（只发"按了什么"，不发位置）</summary>
public class FrameInput
{
    public const int BtnAttack     = 1;
    public const int BtnSkill1     = 2;
    public const int BtnSkill2     = 4;
    public const int BtnSkill3     = 8;
    public const int BtnSubstitute = 16;

    public int playerIndex;   // 0 左，1 右
    public int horizontal;    // -1 / 0 / 1
    public int vertical;
    public int buttons;       // 上面那几个位
}

public class FrameInputReq : BaseMsg
{
    public int frame;
    public FrameInput input = new FrameInput();

    public override int Id() { return MsgId.FrameInputReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(frame);
        w.WriteInt(input.playerIndex);
        w.WriteInt(input.horizontal);
        w.WriteInt(input.vertical);
        w.WriteInt(input.buttons);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        frame = r.ReadInt();
        input.playerIndex = r.ReadInt();
        input.horizontal = r.ReadInt();
        input.vertical = r.ReadInt();
        input.buttons = r.ReadInt();
    }
}

public class FrameDataNotify : BaseMsg
{
    public int frame;
    public List<FrameInput> inputs = new List<FrameInput>();

    public override int Id() { return MsgId.FrameDataNotify; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(frame);
        w.WriteInt(inputs.Count);
        for (int i = 0; i < inputs.Count; i++)
        {
            w.WriteInt(inputs[i].playerIndex);
            w.WriteInt(inputs[i].horizontal);
            w.WriteInt(inputs[i].vertical);
            w.WriteInt(inputs[i].buttons);
        }
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        frame = r.ReadInt();
        int count = r.ReadInt();
        inputs.Clear();
        for (int i = 0; i < count; i++)
        {
            FrameInput f = new FrameInput();
            f.playerIndex = r.ReadInt();
            f.horizontal = r.ReadInt();
            f.vertical = r.ReadInt();
            f.buttons = r.ReadInt();
            inputs.Add(f);
        }
    }
}

public class LoadingProgressReq : BaseMsg
{
    public int progress;                     // 0 ~ 100

    public override int Id() { return MsgId.LoadingProgressReq; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(progress);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        progress = r.ReadInt();
    }
}

public class LoadingProgressRes : BaseMsg
{
    public int leftProgress;                 // playerIndex 0 的进度
    public int rightProgress;                // playerIndex 1 的进度

    public override int Id() { return MsgId.LoadingProgressRes; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(leftProgress);
        w.WriteInt(rightProgress);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        ByteReader r = new ByteReader(body);
        leftProgress = r.ReadInt();
        rightProgress = r.ReadInt();
    }
}

// ============ 回合开始（服务端裁决） ============
public class RoundStartReq : BaseMsg
{
    public override int Id() { return MsgId.RoundStartReq; }
    public override byte[] Write() { return new ByteWriter().ToArray(); }
    public override void Read(byte[] body) { }
}

public class RoundStartNotify : BaseMsg
{
    public int frame;            // 本轮第一帧的帧号

    public override int Id() { return MsgId.RoundStartNotify; }

    public override byte[] Write()
    {
        ByteWriter w = new ByteWriter();
        w.WriteInt(frame);
        return w.ToArray();
    }

    public override void Read(byte[] body)
    {
        frame = new ByteReader(body).ReadInt();
    }
}