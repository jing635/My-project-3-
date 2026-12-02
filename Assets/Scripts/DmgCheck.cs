using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class DmgCheck : MonoBehaviour
{
    public event UnityAction<int> CheckCallBack;

    public void CheckDmg(int id)
    {
        CheckCallBack?.Invoke(id);
    }
}
