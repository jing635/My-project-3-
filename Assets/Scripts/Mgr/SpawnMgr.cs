using UnityEngine;

/// <summary>
/// 召唤物（龙卷风之类）的创建入口。
/// 只从场景里预置的模板 Instantiate，运行中不加载资源 —— 否则两边创建时机不同步。
/// </summary>
public static class SpawnMgr
{
    public static void Spawn(CharacterAction action, RoleObject caster)
    {
        if (FrameSyncMgr.Instance == null) return;

        SpawnObject template = FrameSyncMgr.Instance.GetSpawnTemplate(action.f_spawn);
        if (template == null)
        {
            Debug.LogError("[SpawnMgr] 场景里没有预置召唤物模板：" + action.f_spawn);
            return;
        }

        SpawnObject obj = Object.Instantiate(template, template.transform.parent);
        obj.gameObject.SetActive(true);

        // 出生位置：角色位置 + 朝向偏移
        Vector3 pos = caster.transform.position;
        pos.x += caster.Facing * action.f_spawnOffsetX;
        pos.y += action.f_spawnOffsetY;

        // 逻辑高度先记下来：命中判定算高度差用的是它（模板上的 spawnYOffset 只抬画面，不改判定）
        obj.logicY = pos.y;
        pos.y += template.spawnYOffset;
        obj.transform.position = pos;

        obj.Launch(caster, action.f_spawnSpeed, action.f_spawnLife);

        FrameSyncMgr.Instance.Register(obj);
    }
}