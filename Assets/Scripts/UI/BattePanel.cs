using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattePanel : BasePanel
{
    public Image character1Image;
    public Image character2Image;
    public TextMeshProUGUI character1Name;
    public TextMeshProUGUI character2Name;
    public Slider character1HpSlider;
    public Slider character2HpSlider;
    public PlayerObject player1;
    public PlayerObject player2;
    public override void Init()
    {
        
    }
}
