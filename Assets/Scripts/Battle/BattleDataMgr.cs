using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;


public  class BattleDataMgr
{
    private static BattleDataMgr instance = new BattleDataMgr();
    public static BattleDataMgr Instance => instance;
    private BattleDataMgr()
    {
        
    }


    NetMgr.Instance.Battle.On<ChooseCharacterRes>(OnChooseCharacterRes);
}